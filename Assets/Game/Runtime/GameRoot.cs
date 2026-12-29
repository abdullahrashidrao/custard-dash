using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using WobbleRun.Rules;

namespace WobbleRun
{
    /// <summary>Starts the game, runs the rules 60 times a second, and moves between screens.</summary>
    public class GameRoot : MonoBehaviour
    {
        public Tuning tuning;
        public Material unlit;

        enum State { Home, Countdown, Running, Paused, Dying, Over }
        State state;

        Camera cam;
        Sfx sfx;
        WorldView world;
        CustardView custard;
        Background bg;
        readonly InputReader input = new InputReader();

        RunSim run;
        bool daily;
        float acc, freeze, dieT, kick, countdown, overT, heartT, ambientT, zoneBannerT, playTime;
        bool breakShown, newBest;
        float dieY;
        int titleTaps; float titleTapT;
        int runCherriesShown = -1, metresShown = -1, scoreShown = -1;

        // C-U-S-T-A-R-D: the word on the HUD and the letter badges in the world
        readonly Text[] letterSlots = new Text[7];
        readonly float[] letterPulse = new float[7];
        readonly Image[] badges = new Image[3];
        readonly Text[] badgeLetters = new Text[3];
        static readonly string[] LetterText = { "C", "U", "S", "T", "A", "R", "D" };
        int lettersShown = -1;
        // Cherry chime: cherries close together climb a major scale.
        static readonly float[] Chime = { 1f, 1.122f, 1.26f, 1.335f, 1.498f, 1.682f, 1.888f, 2f };
        float lastCherryT = -9f;
        int chimeStep;
        int previewSeed = 1;
        public bool autopilot;
        bool autoDown, autoBreathing;

        // UI
        RectTransform canvasRect, safe;
        GameObject home, hud, pausePanel, overPanel, charsPanel, settingsPanel, aboutPanel, adultPanel, breakPanel, tuningPanel, missionsPanel, stickersPanel;
        GameObject rushBar;
        Image rushFill, rushIcon;
        readonly Image[] stickerCells = new Image[16], stickerPics = new Image[16];
        readonly Text[] stickerTexts = new Text[16];
        Text stickerCountLabel;
        readonly int[] newStickers = new int[16];
        int newStickerCount;
        string stickerBannerText, goldenText;
        readonly string[] bannerQ = new string[6];
        readonly Color[] bannerQC = new Color[6];
        int bannerQn;
        Text hudMetres, hudBest, hudScore, hudCherries, zoneBanner, countdownText;
        Text overTitle, overScore, overBest, overStats, overTap, homeCherries, homeBest;
        Text hudCombo, missionBanner, overMissions, overLevel, homeLevel;
        Image overLevelFill, homeLevelFill;
        readonly Image[] powerIcons = new Image[3], powerRings = new Image[3];
        readonly Text[] missionRows = new Text[3], missionRewards = new Text[3];
        readonly Image[] missionChecks = new Image[3];
        readonly Mission[] missions = new Mission[3];
        readonly bool[] missionHit = new bool[3];
        readonly string[] missionDoneText = new string[3];
        readonly string[] plusText = new string[401];
        readonly string[] comboText = new string[10];
        float missionBannerT, levelAnimT, levelFrom, levelTo;
        int levelStart, levelEnd, levelReward;
        bool passedBest;
        int comboShown = -1;
        Button pauseBtn, overHome, overShare, playBtn;
        Text[] popups = new Text[6]; float[] popupT = new float[6]; Vector3[] popupWorld = new Vector3[6]; int nextPopup;
        Image hand, handFill;
        int charIndex;
        Image charImage; Text charName, charLine, charCost; Button charButton;
        Button[] settingButtons = new Button[4];
        Text adultTitle, adultQuestion; Image adultDotA, adultDotB, adultRing; GameObject adultStage1, adultStage2; Button[] adultAnswers = new Button[3];
        float adultHold; int adultAnswer; Action adultPass;
        float swipeStartX; bool swiping;

        TuningData active; // the level's numbers (Medium is the tuning as it is)
        TuningData R => active ?? tuning.rules;
        Button levelBtn;

        // ---------------- start-up ----------------

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            if (tuning == null) tuning = ScriptableObject.CreateInstance<Tuning>();
            Save.Load();
            Art.Load(unlit);
            Ui.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = tuning.cameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Art.Teal;

            sfx = new GameObject("Sound").AddComponent<Sfx>();
            sfx.transform.SetParent(transform, false);
            sfx.Init();
            bg = new GameObject("Background").AddComponent<Background>();
            bg.Init(R.bowlBottomY);
            custard = new GameObject("Custard").AddComponent<CustardView>();
            custard.Init(tuning, R.bowlBottomY);
            world = new GameObject("World").AddComponent<WorldView>();
            world.Init(tuning);

            BuildUi();
            ApplySettings();
            ShowHome();
        }

        void ApplySettings()
        {
            var d = Save.data;
            sfx.SetMusic(d.music);
            sfx.soundsOn = d.sounds;
            Haptics.enabled = d.buzz;
        }

        // ---------------- runs ----------------

        void SetLevel(Difficulty d)
        {
            active = d == Difficulty.Medium ? null : Difficulties.Apply(tuning.rules, d);
            world.active = active;
        }

        // Each level keeps its own best. The Daily Bowl is played on Medium, so it counts for Medium.
        int PlayedLevel => daily ? (int)Difficulty.Medium : Mathf.Clamp(Save.data.difficulty, 0, Difficulties.Count - 1);
        int BestScore => Save.data.levelBestScore[PlayedLevel];
        int BestMetres => Save.data.levelBestMetres[PlayedLevel];

        void ShowHomeBest()
        {
            int b = Save.data.levelBestScore[Mathf.Clamp(Save.data.difficulty, 0, Difficulties.Count - 1)];
            homeBest.text = b > 0 ? string.Format(Words.ScoreLine, b).Replace("Score", "Best") : "";
        }

        static Color LevelColor(int d) => d == 0 ? Art.Hex(0x5DB84A) : (d == 1 ? Art.Hex(0xF29B2E) : Art.Hex(0x9B3FB5));

        void ShowLevel()
        {
            int d = Mathf.Clamp(Save.data.difficulty, 0, Difficulties.Count - 1);
            Ui.SetText(levelBtn, Words.DifficultyNames[d]);
            levelBtn.GetComponent<Image>().color = LevelColor(d);
        }

        void NextLevel()
        {
            sfx.Play(Snd.Click);
            Save.data.difficulty = (Save.data.difficulty + 1) % Difficulties.Count;
            Save.Write();
            ShowLevel();
            SetLevel((Difficulty)Save.data.difficulty);
            ShowHomeBest();
        }

        void NewRun(bool isDaily)
        {
            daily = isDaily;
            SetLevel(isDaily ? Difficulty.Medium : (Difficulty)Save.data.difficulty); // the Daily Bowl is the same for everyone
            int seed = isDaily ? Save.Today() : (Environment.TickCount & 0x7FFFFFFF);
            var ch = CharacterStats.Get(isDaily ? CharacterId.Chicken : (CharacterId)Save.data.chosen);
            run = new RunSim(seed, R, ch);
            world.ResetView();
            world.chickenTint = Tint(ch.id);
            world.bestX = BestMetres;
            custard.SetLook(Flavour.Custard, Zone.Warm, true);
            bg.SetFlavour(Flavour.Custard, true);
            passedBest = false;
            comboShown = -1;
            missionBannerT = 0f;
            bannerQn = 0;
            newStickerCount = 0;
            stickerBannerText = string.Format(Words.StickerNew, R.stickerReward);
            goldenText = string.Format(Words.Golden, R.goldenCherries);
            rushBar.SetActive(true);
            sfx.SetPitch(1f);
            missionBanner.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++)
            {
                missions[i] = Missions.Make(Save.data.missionSlots[i], R);
                missionHit[i] = false;
                missionDoneText[i] = string.Format(Words.MissionDone, missions[i].reward);
            }
            acc = 0f; freeze = 0f; kick = 0f; heartT = 0f; zoneBannerT = 0f; autoDown = false; autoBreathing = false;
            runCherriesShown = metresShown = scoreShown = lettersShown = -1;
            chimeStep = 0; lastCherryT = -9f;
            input.Reset();
            for (int i = 0; i < popups.Length; i++) { popups[i].gameObject.SetActive(false); popupT[i] = 9f; }
            ShowOnly(hud);
            state = State.Running;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            input.Update();
            playTime += state == State.Running ? dt : 0f;

            switch (state)
            {
                case State.Home: TickHome(dt); break;
                case State.Running: TickRun(dt); break;
                case State.Countdown: TickCountdown(dt); break;
                case State.Dying: TickDying(dt); break;
                case State.Over: TickOver(dt); break;
            }

            if (run != null && state != State.Dying && state != State.Over)
                world.Draw(run, state == State.Running || state == State.Home ? dt : 0f, CamLeft(), CamRight(), custard);

            FollowCamera(dt);
            custard.Tick(dt, CamLeft(), 1f);
            bg.Tick(cam.transform.position, dt);
            TickPopups(dt);
            PlaceBadges();
            if (charsPanel.activeSelf) TickSwipe();
            if (adultPanel.activeSelf) TickAdult(dt);
        }

        float ViewW => cam.orthographicSize * 2f * cam.aspect;
        float CamLeft() => cam.transform.position.x - ViewW * 0.5f;
        float CamRight() => cam.transform.position.x + ViewW * 0.5f;

        void FollowCamera(float dt)
        {
            float x = run != null ? run.x : 0f;
            kick = Mathf.MoveTowards(kick, 0f, dt * 1.2f);
            float k = Save.data.lessMotion ? 0f : kick;
            cam.transform.position = new Vector3(x + ViewW * (0.5f - tuning.chickenScreenX), tuning.cameraCenterY - k, -10f);
        }

        void TickHome(float dt)
        {
            if (run == null) return;
            // The chicken stomps in place on the home screen.
            if (run.runner.mode == RunnerMode.Top && run.runner.stompT < 0.05f) { run.runner.stompT = R.stompTime; world.Plate(run.x); custard.Poke(run.x, tuning.stompSplash * 0.5f); }
            run.runner.stompT -= dt;
            titleTapT -= dt;
            if (titleTapT <= 0f) titleTaps = 0;
        }

        void TickRun(float dt)
        {
            if (freeze > 0f) { freeze -= dt; return; }
            acc += dt;
            int steps = 0;
            while (acc >= Course.Dt && steps < 6)
            {
                acc -= Course.Dt;
                steps++;
                bool down = input.TakeStepDown();
                if (autopilot) down = Robot.AutoDown(run, ref autoDown, ref autoBreathing);
                run.Step(down);
                HandleEvents();
                if (run.over) { StartDying(); return; }
            }
            CheckMissions();
            CheckStickers();
            if (!passedBest && world.bestX > 20f && run.x > world.bestX)
            {
                passedBest = true;
                sfx.Play(Snd.Bonus, 0f, 0.9f);
                Banner(Words.PassedBest, Art.Custard);
            }
            TickAmbient(dt);
            UpdateHud(dt);
            UpdateHint();
            sfx.SetUnder(run.runner.y < R.surfaceY, tuning.musicUnderCutoff);
            sfx.SetScrape(1f - run.spoon.distance / (R.spoonStart * 0.75f));
        }

        void HandleEvents()
        {
            var e = run.runnerEvents;
            var re = run.runEvents;
            float x = run.x;
            if ((e & RunnerEvents.Stomp) != 0)
            {
                sfx.Play(Snd.Stomp, 0.12f);
                Haptics.Buzz(tuning.shortBuzzMs);
                world.Plate(x);
                custard.Poke(x, tuning.stompSplash);
                world.Splash(x, R.surfaceY, 3, 3f, null, true);
                kick = tuning.stompKick;
            }
            if ((e & RunnerEvents.StartSink) != 0) { sfx.Play(Snd.Gulp, 0.1f, 0.7f); custard.Poke(x, -1.2f, 0.6f); world.Splash(x, R.surfaceY, 4, 3.5f); }
            if ((e & RunnerEvents.Stuck) != 0)
            {
                sfx.Play(Snd.Crack, 0.08f);
                Haptics.Buzz(tuning.longBuzzMs);
                world.Splash(x, run.runner.y, 6, 2.5f, Art.Cream, true);
                kick = tuning.stompKick * 1.5f;
            }
            if ((e & RunnerEvents.PopOut) != 0) { sfx.Play(Snd.Pop); custard.Poke(x, 1.6f, 0.6f); world.Splash(x, R.surfaceY, 7, 5f); }
            if ((e & RunnerEvents.Surfaced) != 0 && (e & RunnerEvents.PopOut) == 0) world.Splash(x, R.surfaceY, 3, 3f, null, true);
            if ((re & RunEvents.Cherry) != 0)
            {
                chimeStep = run.time - lastCherryT < 0.7f ? Mathf.Min(chimeStep + 1, Chime.Length - 1) : 0;
                lastCherryT = run.time;
                sfx.PlayAt(Snd.Cherry, Chime[chimeStep], 0.8f);
            }
            if ((re & RunEvents.Bonus) != 0)
            {
                sfx.Play(Snd.Bonus, 0f, 0.7f);
                Popup(Plus(run.lastBonus), new Vector3(run.lastBonusX, run.lastBonusY + 1.2f, 0f));
            }
            if ((re & RunEvents.Combo) != 0)
            {
                int m = Mathf.Min(run.combo, R.comboMax);
                if (comboText[m] == null) comboText[m] = string.Format(Words.Combo, m);
                Popup(comboText[m], new Vector3(x + 1.5f, run.runner.y + 2.3f, 0f));
                sfx.Play(Snd.Bonus, 0f, 0.9f);
            }
            if ((re & RunEvents.PowerUp) != 0)
            {
                sfx.Play(Snd.Power);
                Haptics.Buzz(tuning.shortBuzzMs);
                Popup(Words.PowerNames[(int)run.lastPower], new Vector3(x, run.runner.y + 1.6f, 0f));
                world.Splash(run.lastPowerX, run.lastPowerY, 10, 4.5f, Art.Custard, true);
            }
            if ((re & RunEvents.ShieldPop) != 0)
            {
                sfx.Play(Snd.ShieldPop);
                Haptics.Buzz(tuning.longBuzzMs);
                Popup(Words.Saved, new Vector3(x, run.runner.y + 1.6f, 0f));
                world.Splash(x, run.runner.y, 12, 5f, new Color(0.8f, 0.95f, 1f), true);
                kick = tuning.stompKick * 1.5f;
            }
            if ((re & RunEvents.FlavourChanged) != 0)
            {
                custard.SetLook(run.flavour, run.zone);
                bg.SetFlavour(run.flavour);
                SetZoneText(Words.FlavourNames[(int)run.flavour]);
                zoneBanner.color = run.flavour == Flavour.Chocolate ? Art.Hex(0xF2C79B) : (run.flavour == Flavour.Jelly ? Art.Hex(0xFFB3C8) : Art.Custard);
                zoneBannerT = 3f;
                sfx.Play(Snd.Mission, 0f, 0.8f);
            }
            if ((re & RunEvents.BrokeBiscuit) != 0)
            {
                sfx.Play(Snd.Crumble);
                world.Splash(run.lastBrokenX, run.runner.y, 14, 6f, Art.Hex(0xD9A35C));
            }
            if ((re & RunEvents.ZoneWarning) != 0)
            {
                var z = run.UpcomingZone;
                if (z != Zone.Warm)
                {
                    SetZoneText(z == Zone.Hot ? Words.Hot : Words.Cold);
                    zoneBanner.color = z == Zone.Hot ? Art.Hex(0xFF7A3D) : Art.Hex(0x9FE3FF);
                    zoneBannerT = 2.5f;
                }
            }
            if ((re & RunEvents.Rush) != 0)
            {
                sfx.Play(Snd.Rush);
                sfx.SetPitch(tuning.rushMusicPitch);
                Haptics.Buzz(tuning.longBuzzMs);
                SetZoneText(Words.Rush);
                zoneBanner.color = Art.Gold;
                zoneBannerT = 2f;
                world.Splash(x, run.runner.y, 16, 6f, Art.Gold, true);
                kick = tuning.stompKick * 2f;
            }
            if ((re & RunEvents.RushEnded) != 0) { sfx.SetPitch(1f); sfx.Play(Snd.Pop, 0f, 0.6f); }
            if ((re & RunEvents.Smash) != 0)
            {
                sfx.Play(Snd.Crumble, 0.1f);
                sfx.Play(Snd.Bonk, 0.15f, 0.5f);
                Haptics.Buzz(tuning.shortBuzzMs * 2f);
                world.Splash(run.lastSmashX, run.lastSmashY, 16, 7f, SmashColor(run.lastSmashKind));
                kick = tuning.stompKick * 2f;
            }
            if ((re & RunEvents.Wave) != 0)
            {
                SetZoneText(Words.Wave);
                zoneBanner.color = Art.Hex(0xFF8FA8);
                zoneBannerT = 2.5f;
                sfx.Play(Snd.Mission, 0f, 0.7f);
            }
            if ((re & RunEvents.Golden) != 0)
            {
                sfx.Play(Snd.Mission);
                Haptics.Buzz(tuning.shortBuzzMs * 2f);
                Popup(goldenText, new Vector3(run.lastGoldX, run.lastGoldY + 2.4f, 0f));
                world.Splash(run.lastGoldX, run.lastGoldY, 14, 5f, Art.Gold, true);
            }
            if ((e & RunnerEvents.Bounce) != 0)
            {
                sfx.Play(Snd.Boing);
                Haptics.Buzz(tuning.shortBuzzMs * 2f);
                world.Boing();
                custard.Poke(x, tuning.stompSplash * 1.5f);
                world.Splash(x, R.surfaceY, 12, 6f, Art.Hex(0xFF8FB0), true);
                kick = tuning.stompKick * 1.5f;
                if (run.bounces == 1) Banner(Words.FlapHint, Art.Hex(0xFF8FB0));
            }
            if ((e & RunnerEvents.Flap) != 0)
            {
                sfx.Play(Snd.Flap, 0.1f);
                world.Flap();
                world.Splash(x - 0.5f, run.runner.y - 0.3f, 4, 2.5f, Color.white, true);
            }
            if ((e & RunnerEvents.Land) != 0) world.Splash(x, R.surfaceY, 8, 5f);
            if ((re & RunEvents.Bubble) != 0)
            {
                sfx.Play(Snd.Pop, 0f, 0.9f);
                sfx.Play(Snd.Gulp, 0.1f, 0.5f);
                Haptics.Buzz(tuning.shortBuzzMs);
                Popup(Words.AirPlus, new Vector3(run.lastBubbleX, run.lastBubbleY + 2.2f, 0f));
                world.Float(run.lastBubbleX, run.lastBubbleY, 8, new Color(0.85f, 0.97f, 1f), 2.5f);
            }
            if ((re & RunEvents.Letter) != 0)
            {
                int got = (re & RunEvents.Word) != 0 ? Word.Length : run.letters;
                sfx.PlayAt(Snd.Power, 0.9f + 0.06f * got, 0.8f);
                Haptics.Buzz(tuning.shortBuzzMs);
                Popup(LetterText[got - 1], new Vector3(run.lastLetterX, run.lastLetterY + 1.6f, 0f));
                world.Splash(run.lastLetterX, run.lastLetterY, 8, 4f, Art.Gold, true);
                letterPulse[got - 1] = 1f;
            }
            if ((re & RunEvents.Word) != 0)
            {
                sfx.Play(Snd.Mission);
                SetZoneText(Words.Spelled);
                zoneBanner.color = Art.Gold;
                zoneBannerT = 2.5f;
                for (int i = 0; i < letterPulse.Length; i++) letterPulse[i] = 1f;
                world.Splash(x, run.runner.y, 20, 7f, Art.Gold, true);
            }
            if ((re & RunEvents.ZoneChanged) != 0) custard.SetZone(run.zone);
            run.ClearEvents();
        }

        /// <summary>Big banner at the top. Long words get a smaller size, so it never covers the cherries or the gold bar.</summary>
        void SetZoneText(string text)
        {
            zoneBanner.text = text;
            zoneBanner.fontSize = Mathf.Clamp(Mathf.RoundToInt(620f / (text.Length * 0.62f)), 64, 110);
        }

        static Color SmashColor(ObstacleKind k)
        {
            switch (k)
            {
                case ObstacleKind.Biscuit: return Art.Hex(0xD9A35C);
                case ObstacleKind.Strawberry: return Art.Boot;
                case ObstacleKind.Raisins: return Art.Hex(0x7A3B22);
                case ObstacleKind.Fish: return Art.Hex(0x7ED957);
                default: return Art.Hex(0xC9D2D6); // ladle and whisk
            }
        }

        void TickAmbient(float dt)
        {
            ambientT -= dt;
            if (ambientT > 0f) return;
            float rx = UnityEngine.Random.Range(CamLeft(), CamRight());
            if (run.zone == Zone.Hot) { world.Float(rx, UnityEngine.Random.Range(-3.5f, -0.5f), 1, Art.Hex(0xFFE3A0), 1.5f); ambientT = 0.07f; }
            else if (run.zone == Zone.Cold) { world.Float(rx, UnityEngine.Random.Range(-3.5f, 0f), 1, Color.white, 0.15f); ambientT = 0.12f; }
            else ambientT = 0.5f;

            // Heartbeat when air is nearly gone.
            if (run.runner.y < R.surfaceY && run.runner.air < R.lowAirWarning)
            {
                heartT -= dt;
                if (heartT <= 0f) { sfx.Play(Snd.Heart); heartT = 0.6f; }
            }
            else heartT = 0f;
        }

        void StartDying()
        {
            state = State.Dying;
            dieT = 0f;
            dieY = run.runner.y;
            freeze = Save.data.lessMotion ? 0f : tuning.loseFreeze;
            Haptics.Buzz(tuning.longBuzzMs);
            switch (run.reason)
            {
                case EndReason.Air: sfx.Play(Snd.Gulp, 0f); world.Float(run.x, run.runner.y, 8, Color.white, 2f); break;
                case EndReason.Hit: sfx.Play(Snd.Bonk); world.hitFlash = 1f; world.Splash(run.x, run.runner.y, 8, 5f, Art.Hex(0xFFE066), true); break;
                case EndReason.Spoon: sfx.Play(Snd.Scoop); break;
            }
            sfx.SetScrape(0f);
            sfx.SetUnder(false, tuning.musicUnderCutoff);
            sfx.SetPitch(1f);
            hand.gameObject.SetActive(false);
            RecordRun();
        }

        void RecordRun()
        {
            var d = Save.data;
            int today = Save.Today();
            if (d.statsDate != today) { d.statsDate = today; d.runsToday = 0; }
            d.runsToday++;
            if (run.Metres > d.longestRun) d.longestRun = run.Metres;
            d.cherries += run.cherriesTaken;
            int playedLv = PlayedLevel;
            newBest = run.Score > d.levelBestScore[playedLv];
            if (newBest) d.levelBestScore[playedLv] = run.Score;
            if (run.Metres > d.levelBestMetres[playedLv]) d.levelBestMetres[playedLv] = run.Metres;
            if (daily)
            {
                if (d.dailyDate != today) { d.dailyDate = today; d.dailyBest = 0; }
                if (run.Score > d.dailyBest) d.dailyBest = run.Score;
            }
            if (run.x >= 100f) d.tutorialDone = true;
            // Missions finished in this run pay out and make room for new ones.
            for (int i = 0; i < 3; i++)
            {
                if (!missionHit[i]) continue;
                d.cherries += missions[i].reward;
                d.missionSlots[i] = d.nextMission++;
                d.missionsDone++;
            }
            // Chef level: the score fills the bar; each new level gives cherries.
            levelFrom = LevelProgress(d.xp, out levelStart);
            d.xp += run.Score;
            levelTo = LevelProgress(d.xp, out levelEnd);
            levelReward = 0;
            for (int lv = levelStart + 1; lv <= levelEnd; lv++) levelReward += Levels.Reward(lv, R);
            d.cherries += levelReward;
            Save.Write();
        }

        void TickDying(float dt)
        {
            if (freeze > 0f) { freeze -= dt; return; }
            dieT += dt;
            float k = Mathf.Clamp01(dieT / tuning.funnyTime);
            world.DrawLoss(run.reason, k, run.x, dieY, run.spoon.distance);
            if (dieT >= tuning.funnyTime) ShowOver();
        }

        void ShowOver()
        {
            state = State.Over;
            overT = 0f;
            overTitle.text = run.reason == EndReason.Air ? Words.LostAir : (run.reason == EndReason.Hit ? Words.LostHit : Words.LostSpoon);
            overScore.text = string.Format(Words.ScoreLine, run.Score) + "    " + string.Format(Words.Metres, run.Metres) + "    " + string.Format(Words.RunCherries, run.cherriesTaken);
            overBest.text = newBest ? Words.NewBest : string.Format(Words.ScoreLine, BestScore).Replace("Score", "Best");
            overStats.text = string.Format(Words.TesterStats, Save.data.runsToday, Save.data.longestRun);
            overMissions.text = OverMissionText();
            hudCombo.text = "";
            for (int i = 0; i < 3; i++) powerIcons[i].gameObject.SetActive(false);
            rushBar.SetActive(false);
            if (!newBest && BestMetres - run.Metres > 0 && BestMetres - run.Metres <= Mathf.Max(60, BestMetres / 4))
                overBest.text = string.Format(Words.ToBest, BestMetres - run.Metres);
            levelAnimT = 0f;
            SetLevelBar(overLevel, overLevelFill, levelStart, levelFrom);
            overShare.gameObject.SetActive(daily);
            ShowOnly(overPanel);
            if (!breakShown && playTime > tuning.breakAfterMinutes * 60f) { breakShown = true; breakPanel.SetActive(true); }
        }

        void TickOver(float dt)
        {
            overT += dt;
            if (levelAnimT < 1f)
            {
                levelAnimT = Mathf.Min(1f, levelAnimT + dt / 1.2f);
                // The bar fills up, wraps on each level up, and stops at the new amount.
                float total = (levelEnd - levelStart) + levelTo - levelFrom;
                float pos = levelFrom + total * Mathf.SmoothStep(0f, 1f, levelAnimT);
                int lv = levelStart + Mathf.FloorToInt(pos);
                float frac = pos - Mathf.Floor(pos);
                if (lv > levelEnd) { lv = levelEnd; frac = levelTo; }
                SetLevelBar(overLevel, overLevelFill, lv, frac);
                if (levelAnimT >= 1f && levelEnd > levelStart)
                {
                    overLevel.text = string.Format(Words.Level, levelEnd) + "   " + string.Format(Words.LevelUp, levelReward);
                    sfx.Play(Snd.Mission);
                }
            }
            overTap.color = new Color(1, 1, 1, 0.6f + 0.4f * Mathf.Sin(overT * 5f));
            if (breakPanel.activeSelf || adultPanel.activeSelf) return;
            if (overT > tuning.restartLock && input.GamePressedThisFrame) NewRun(daily);
        }

        void TickCountdown(float dt)
        {
            countdown -= dt;
            int n = Mathf.CeilToInt(countdown / tuning.countdownStep);
            countdownText.text = n > 0 ? n.ToString() : "";
            if (countdown <= 0f)
            {
                countdownText.gameObject.SetActive(false);
                state = State.Running;
                input.Reset();
            }
        }

        void Pause()
        {
            if (state != State.Running && state != State.Countdown) return;
            state = State.Paused;
            pausePanel.SetActive(true);
            countdownText.gameObject.SetActive(false);
            sfx.SetScrape(0f);
        }

        void Resume()
        {
            pausePanel.SetActive(false);
            state = State.Countdown;
            countdown = tuning.countdownStep * 3f;
            countdownText.gameObject.SetActive(true);
        }

        void OnApplicationPause(bool paused) { if (paused) Pause(); }
        void OnApplicationFocus(bool focus) { if (!focus) Pause(); }

        // ---------------- HUD, hints, popups ----------------

        void UpdateLetters(float dt)
        {
            if (run.letters != lettersShown)
            {
                lettersShown = run.letters;
                for (int i = 0; i < letterSlots.Length; i++)
                    letterSlots[i].color = i < lettersShown ? Art.Gold : new Color(0.2f, 0.36f, 0.36f, 0.85f);
            }
            for (int i = 0; i < letterSlots.Length; i++)
            {
                if (letterPulse[i] <= 0f) continue;
                letterPulse[i] = Mathf.Max(0f, letterPulse[i] - dt * 2f);
                letterSlots[i].rectTransform.localScale = Vector3.one * (1f + 0.6f * letterPulse[i]);
            }
        }

        /// <summary>Letter badges follow the world. Called after the camera moves, so they never lag behind.</summary>
        void PlaceBadges()
        {
            int used = 0;
            if (run == null || (state != State.Running && state != State.Countdown)) { HideBadges(0); return; }
            var list = run.course.letters;
            float left = CamLeft() - 1f, right = CamRight() + 1f;
            for (int i = 0; i < list.Count && used < badges.Length; i++)
            {
                var l = list[i];
                if (l.x < left || l.taken) continue;
                if (l.x > right) break;
                var b = badges[used++];
                if (!b.gameObject.activeSelf) b.gameObject.SetActive(true);
                var sp = cam.WorldToScreenPoint(new Vector3(l.x, l.y + Mathf.Sin(Time.time * 3f + l.x) * 0.1f, 0f));
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)hud.transform, sp, null, out var local);
                b.rectTransform.anchoredPosition = local;
                b.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 6f));
                badgeLetters[used - 1].text = LetterText[run.letters];
            }
            HideBadges(used);
        }

        void HideBadges(int from)
        {
            for (int i = from; i < badges.Length; i++) if (badges[i].gameObject.activeSelf) badges[i].gameObject.SetActive(false);
        }

        void UpdateHud(float dt)
        {
            if (run.Metres != metresShown) { metresShown = run.Metres; hudMetres.text = string.Format(Words.Metres, metresShown); }
            if (run.Score != scoreShown) { scoreShown = run.Score; hudScore.text = string.Format(Words.ScoreLine, scoreShown); }
            int c = Save.data.cherries + run.cherriesTaken;
            if (c != runCherriesShown) { runCherriesShown = c; hudCherries.text = c.ToString(); }
            if (run.combo != comboShown)
            {
                comboShown = run.combo;
                int m = Mathf.Min(comboShown, R.comboMax);
                if (comboText[m] == null) comboText[m] = string.Format(Words.Combo, m);
                hudCombo.text = comboShown >= 2 ? comboText[m] : "";
            }
            SetPower(0, run.shield, 1f);
            SetPower(1, run.airBottleT > 0f, run.airBottleT / R.airBottleTime);
            SetPower(2, run.magnetT > 0f, run.magnetT / R.magnetTime);
            UpdateLetters(dt);
            rushFill.fillAmount = run.RushFill;
            if (run.rushT > 0f)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 14f);
                rushFill.color = Color.Lerp(Art.Gold, Color.white, 0.5f * k);
                rushIcon.rectTransform.localScale = Vector3.one * (1.1f + 0.15f * k);
            }
            else
            {
                rushFill.color = Art.Gold;
                rushIcon.rectTransform.localScale = Vector3.one;
            }
            if (bannerQn > 0 && missionBannerT < 0.6f)
            {
                ShowBanner(bannerQ[0], bannerQC[0]);
                for (int i = 1; i < bannerQn; i++) { bannerQ[i - 1] = bannerQ[i]; bannerQC[i - 1] = bannerQC[i]; }
                bannerQn--;
            }
            if (missionBannerT > 0f)
            {
                missionBannerT -= dt;
                if (missionBannerT <= 0f) missionBanner.gameObject.SetActive(false);
                else missionBanner.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(missionBannerT * 12f));
            }
            zoneBannerT -= dt;
            bool showZone = zoneBannerT > 0f;
            if (zoneBanner.gameObject.activeSelf != showZone) zoneBanner.gameObject.SetActive(showZone);
            if (showZone) zoneBanner.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(zoneBannerT * 10f));
        }

        void UpdateHint()
        {
            bool show = false, hold = false;
            if (!Save.data.tutorialDone && run.x < 100f && !daily)
            {
                // Next obstacle ahead of her.
                Obstacle next = default; bool has = false;
                var obs = run.course.obstacles;
                for (int i = 0; i < obs.Count; i++) if (obs[i].Right + R.hitRadius > run.x) { next = obs[i]; has = true; break; }
                var r = run.runner;
                if (r.mode == RunnerMode.Top)
                {
                    float tEntry = has ? (next.Left - R.hitRadius - run.x) / R.SpeedAt(run.x) : 99f;
                    bool wantsDeep = has && next.ForcesUnder;
                    show = r.stompT < 0.3f && (!wantsDeep || tEntry > 2.2f);
                }
                else if (r.mode == RunnerMode.Under)
                {
                    bool passed = !has || run.x > next.Left || !next.ForcesUnder || (next.Left - run.x) / R.SpeedAt(run.x) > 2.5f;
                    if (passed || r.air < 1.6f) { show = true; hold = true; }
                }
            }
            if (hand.gameObject.activeSelf != show) hand.gameObject.SetActive(show);
            if (!show) return;
            var sp = cam.WorldToScreenPoint(new Vector3(run.x + 1.4f, run.runner.y + 1.3f, 0f));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out var local);
            hand.rectTransform.anchoredPosition = local;
            float t = Time.time;
            if (hold) { handFill.fillAmount = Mathf.Repeat(t * 0.8f, 1f); hand.rectTransform.localScale = Vector3.one; }
            else { handFill.fillAmount = 0f; hand.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Abs(Mathf.Sin(t * 8f))); }
        }

        void Popup(string text, Vector3 worldPos)
        {
            int i = nextPopup; nextPopup = (nextPopup + 1) % popups.Length;
            popups[i].text = text;
            popups[i].gameObject.SetActive(true);
            popupT[i] = 0f;
            popupWorld[i] = worldPos;
        }

        void SetPower(int i, bool on, float k)
        {
            var go = powerIcons[i].gameObject;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on) return;
            powerRings[i].fillAmount = k;
            // Blink when nearly over.
            float a = (i > 0 && k < 0.25f && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f) ? 0.35f : 1f;
            powerIcons[i].color = new Color(1, 1, 1, a);
        }

        /// <summary>Shows a banner, or waits for the one on screen to finish first.</summary>
        void Banner(string text, Color c)
        {
            if (missionBannerT > 0.6f && bannerQn < bannerQ.Length) { bannerQ[bannerQn] = text; bannerQC[bannerQn] = c; bannerQn++; return; }
            ShowBanner(text, c);
        }

        void ShowBanner(string text, Color c)
        {
            missionBanner.text = text;
            missionBanner.color = c;
            missionBanner.gameObject.SetActive(true);
            missionBannerT = 2.2f;
        }

        string Plus(int n)
        {
            if (n < 0 || n >= plusText.Length) return "+" + n;
            return plusText[n] ?? (plusText[n] = "+" + n);
        }

        void CheckMissions()
        {
            for (int i = 0; i < 3; i++)
            {
                if (missionHit[i] || !Missions.Done(missions[i], run)) continue;
                missionHit[i] = true;
                sfx.Play(Snd.Mission);
                Haptics.Buzz(tuning.shortBuzzMs);
                Banner(missionDoneText[i], Art.Custard);
            }
        }

        void CheckStickers()
        {
            var d = Save.data;
            for (int i = 0; i < Stickers.Count; i++)
            {
                if ((d.stickerMask & (1 << i)) != 0 || !Stickers.Earned(i, run)) continue;
                d.stickerMask |= 1 << i;
                d.cherries += R.stickerReward; // saved with the run
                if (newStickerCount < newStickers.Length) newStickers[newStickerCount++] = i;
                sfx.Play(Snd.Mission);
                Haptics.Buzz(tuning.shortBuzzMs);
                Banner(stickerBannerText, Art.Hex(0xFFB3C8));
            }
        }

        static string StickerLine(int i) => string.Format(Words.StickerLines[i], Stickers.Goals[i].target);

        string MissionLine(in Mission m)
        {
            if (m.target == 1 && m.kind == MissionKind.PowerUps) return Words.MissionOnePower;
            if (m.target == 1 && m.kind == MissionKind.Rush) return Words.MissionOneRush;
            if (m.target == 1 && m.kind == MissionKind.Bounces) return Words.MissionOneBounce;
            return string.Format(Words.MissionLines[(int)m.kind], m.target);
        }

        string OverMissionText()
        {
            var sb = new System.Text.StringBuilder();
            int done = 0, paid = 0;
            for (int i = 0; i < 3; i++) if (missionHit[i]) { done++; paid += missions[i].reward; }
            if (done > 0 && done + (newStickerCount > 0 ? 1 : 0) > 3)
                sb.Append(string.Format(Words.MissionsFinished, done)).Append("   ").Append(string.Format(Words.MissionReward, paid));
            else
                for (int i = 0; i < 3; i++)
                    if (missionHit[i]) sb.Append(sb.Length > 0 ? "\n" : "").Append(MissionLine(missions[i])).Append("   ").Append(string.Format(Words.MissionReward, missions[i].reward));
            if (newStickerCount > 0)
                sb.Append(sb.Length > 0 ? "\n" : "").Append(newStickerCount == 1 ? string.Format(Words.StickerGot, StickerLine(newStickers[0])) : string.Format(Words.StickersGot, newStickerCount));
            if (sb.Length > 0) return sb.ToString();
            // None done: show the one closest to done, to give a reason for one more run.
            int best = 0; float bestK = -1f;
            for (int i = 0; i < 3; i++)
            {
                float k = Missions.Progress(missions[i].kind, run) / (float)missions[i].target;
                if (k > bestK) { bestK = k; best = i; }
            }
            var mm = missions[best];
            return string.Format(Words.MissionNext, MissionLine(mm), Missions.Progress(mm.kind, run), mm.target);
        }

        float LevelProgress(long xp, out int level)
        {
            level = Levels.From(xp, R, out int into, out int need);
            return need > 0 ? into / (float)need : 0f;
        }

        static void SetLevelBar(Text label, Image fill, int level, float k)
        {
            label.text = string.Format(Words.Level, level);
            fill.fillAmount = Mathf.Clamp01(k);
        }

        Image LevelBar(Transform parent, float ax, float ay, float x, float y, float w, out Text label)
        {
            var back = Ui.Image("LevelBar", parent, Art.RoundFill, new Color(0.16f, 0.33f, 0.32f, 0.9f), true);
            Ui.Place(back.rectTransform, ax, ay, x, y, w, 34);
            var fill = Ui.Image("Fill", back.transform, Art.White, Art.Custard);
            Ui.Fill(fill.rectTransform); fill.rectTransform.offsetMin = new Vector2(8, 8); fill.rectTransform.offsetMax = new Vector2(-8, -8);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            label = Ui.Label("Level", parent, "", 36, Color.white);
            Ui.Place(label.rectTransform, ax, ay, x, y + (ay >= 1f ? 50 : 44), w, 50);
            return fill;
        }

        void TickPopups(float dt)
        {
            for (int i = 0; i < popups.Length; i++)
            {
                if (popupT[i] > 0.9f) { if (popups[i].gameObject.activeSelf) popups[i].gameObject.SetActive(false); continue; }
                popupT[i] += dt;
                var sp = cam.WorldToScreenPoint(popupWorld[i] + new Vector3(0f, popupT[i] * 1.2f, 0f));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out var local);
                popups[i].rectTransform.anchoredPosition = local;
                popups[i].color = new Color(1f, 0.95f, 0.5f, Mathf.Clamp01((0.9f - popupT[i]) * 3f));
            }
        }

        // ---------------- screens ----------------

        void ShowOnly(GameObject panel)
        {
            home.SetActive(panel == home);
            hud.SetActive(panel == hud || panel == overPanel);
            pausePanel.SetActive(false);
            overPanel.SetActive(panel == overPanel);
            charsPanel.SetActive(panel == charsPanel);
            settingsPanel.SetActive(panel == settingsPanel);
            missionsPanel.SetActive(panel == missionsPanel);
            stickersPanel.SetActive(panel == stickersPanel);
            aboutPanel.SetActive(false);
            tuningPanel.SetActive(false);
            pauseBtn.gameObject.SetActive(panel == hud);
            countdownText.gameObject.SetActive(false);
            if (panel != hud) { hand.gameObject.SetActive(false); zoneBanner.gameObject.SetActive(false); missionBanner.gameObject.SetActive(false); }
        }

        void ShowHome()
        {
            state = State.Home;
            SetLevel((Difficulty)Save.data.difficulty);
            run = new RunSim(previewSeed, R, CharacterStats.Get((CharacterId)Save.data.chosen));
            world.ResetView();
            world.chickenTint = Tint((CharacterId)Save.data.chosen);
            world.bestX = 0f;
            custard.SetLook(Flavour.Custard, Zone.Warm, true);
            bg.SetFlavour(Flavour.Custard, true);
            float roomW = Mathf.Min(1200f, safe.rect.width - 600f);
            homeTitle.rectTransform.sizeDelta = new Vector2(Mathf.Max(600f, roomW), 200f);
            float lf = LevelProgress(Save.data.xp, out int hl);
            SetLevelBar(homeLevel, homeLevelFill, hl, lf);
            homeCherries.text = Save.data.cherries.ToString();
            ShowHomeBest();
            sfx.SetScrape(0f);
            sfx.SetUnder(false, tuning.musicUnderCutoff);
            sfx.SetPitch(1f);
            ShowOnly(home);
        }

        static Color Tint(CharacterId id)
        {
            switch (id)
            {
                case CharacterId.Duck: return Art.Hex(0xFFE36E);
                case CharacterId.Grandma: return Art.Hex(0xD9CCFF);
                case CharacterId.Sumo: return Art.Hex(0xFFC2B8);
                case CharacterId.Astronaut: return Art.Hex(0xC4E4FF);
                default: return Color.white;
            }
        }

        void BuildUi()
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform, false);

            var cgo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            canvasRect = (RectTransform)cgo.transform;
            safe = Ui.Fill(Ui.Rect("Safe", cgo.transform));
            safe.gameObject.AddComponent<SafeArea>();

            // Popups and tutorial hand sit under the panels.
            for (int i = 0; i < popups.Length; i++)
            {
                popups[i] = Ui.Label("Popup" + i, canvasRect, "+25", 64, Color.white);
                Ui.Place(popups[i].rectTransform, 0.5f, 0.5f, 0, 0, 300, 90);
                popups[i].gameObject.SetActive(false);
                popupT[i] = 9f;
            }
            hand = Ui.Image("Hand", canvasRect, Art.Circle, new Color(1, 1, 1, 0.9f));
            Ui.Place(hand.rectTransform, 0.5f, 0.5f, 0, 0, 110, 110);
            var ring = Ui.Image("Ring", hand.transform, Art.Ring, Art.Brown); Ui.Fill(ring.rectTransform);
            handFill = Ui.Image("Fill", hand.transform, Art.Ring, Art.Boot);
            Ui.Fill(handFill.rectTransform);
            handFill.type = Image.Type.Filled; handFill.fillMethod = Image.FillMethod.Radial360; handFill.fillOrigin = 2;
            var dot = Ui.Image("Finger", hand.transform, Art.Circle, Art.Hex(0xF6C9A0)); Ui.Place(dot.rectTransform, 0.5f, 0.5f, 0, 0, 46, 46);
            hand.gameObject.SetActive(false);

            BuildHud();
            BuildHome();
            BuildOver();
            BuildPause();
            BuildCharacters();
            BuildSettings();
            BuildMissions();
            BuildStickers();
            BuildAdult();
            BuildBreak();
            BuildTuning();
        }

        void BuildHud()
        {
            hud = Ui.Fill(Ui.Rect("HUD", safe)).gameObject;
            hudMetres = Ui.Label("Metres", hud.transform, "0 m", 96, Color.white, TextAnchor.UpperLeft);
            Ui.Place(hudMetres.rectTransform, 0, 1, 50, -24, 600, 110);
            hudScore = Ui.Label("Score", hud.transform, "", 44, Art.Cream, TextAnchor.UpperLeft);
            Ui.Place(hudScore.rectTransform, 0, 1, 56, -132, 600, 60);
            hudBest = Ui.Label("Best", hud.transform, "", 36, Art.Cream, TextAnchor.UpperLeft);
            Ui.Place(hudBest.rectTransform, 0, 1, 56, -190, 600, 50);
            var cherry = Ui.Image("CherryIcon", hud.transform, Art.Cherry, Color.white);
            cherry.preserveAspect = true;
            Ui.Place(cherry.rectTransform, 1, 1, -330, -26, 90, 100);
            hudCherries = Ui.Label("Cherries", hud.transform, "0", 72, Color.white, TextAnchor.UpperLeft);
            Ui.Place(hudCherries.rectTransform, 1, 1, -150, -34, 180, 90);
            pauseBtn = Ui.Button("Pause", hud.transform, "", Color.white, Pause, 60);
            Ui.Place((RectTransform)pauseBtn.transform, 1, 1, -30, -26, 110, 110);
            for (int i = 0; i < 2; i++)
            {
                var bar = Ui.Image("Bar" + i, pauseBtn.transform, Art.RoundFill, Art.Brown, true);
                Ui.Place(bar.rectTransform, 0.5f, 0.5f, i == 0 ? -16 : 16, 0, 20, 54);
            }
            input.blockers.Add((RectTransform)pauseBtn.transform);
            hudCombo = Ui.Label("Combo", hud.transform, "", 52, Art.Custard, TextAnchor.UpperLeft);
            Ui.Place(hudCombo.rectTransform, 0, 1, 56, -186, 400, 66);
            for (int i = 0; i < 3; i++)
            {
                powerIcons[i] = Ui.Image("Power" + i, hud.transform, Art.Powers[i], Color.white);
                powerIcons[i].preserveAspect = true;
                Ui.Place(powerIcons[i].rectTransform, 0, 1, 56 + i * 110, -262, 90, 90);
                powerRings[i] = Ui.Image("Ring", powerIcons[i].transform, Art.Ring, Art.Custard);
                Ui.Fill(powerRings[i].rectTransform);
                powerRings[i].rectTransform.offsetMin = new Vector2(-14, -14); powerRings[i].rectTransform.offsetMax = new Vector2(14, 14);
                powerRings[i].type = Image.Type.Filled; powerRings[i].fillMethod = Image.FillMethod.Radial360; powerRings[i].fillOrigin = 2;
                powerIcons[i].gameObject.SetActive(false);
            }
            // Golden Rush bar: fills with cherries and near misses, empties during the rush.
            rushBar = Ui.Rect("RushBar", hud.transform).gameObject;
            Ui.Place((RectTransform)rushBar.transform, 1, 1, -30, -150, 380, 76);
            var rushBack = Ui.Image("Back", rushBar.transform, Art.RoundFill, new Color(0.16f, 0.33f, 0.32f, 0.9f), true);
            Ui.Place(rushBack.rectTransform, 1, 0.5f, 0, 0, 296, 40);
            rushFill = Ui.Image("Fill", rushBack.transform, Art.White, Art.Gold);
            Ui.Fill(rushFill.rectTransform); rushFill.rectTransform.offsetMin = new Vector2(8, 8); rushFill.rectTransform.offsetMax = new Vector2(-8, -8);
            rushFill.type = Image.Type.Filled; rushFill.fillMethod = Image.FillMethod.Horizontal;
            rushIcon = Ui.Image("Star", rushBar.transform, Art.Star, Color.white);
            rushIcon.preserveAspect = true;
            Ui.Place(rushIcon.rectTransform, 0, 0.5f, 0, 0, 76, 76);
            // The word, under the gold bar: grey letters light up gold as she takes them.
            for (int i = 0; i < letterSlots.Length; i++)
            {
                letterSlots[i] = Ui.Label("Letter" + i, hud.transform, LetterText[i], 50, Color.white);
                Ui.Place(letterSlots[i].rectTransform, 1, 1, -30 - (letterSlots.Length - 1 - i) * 50, -200, 50, 60);
            }
            // Letter badges that follow the world (only a few are ever on screen).
            for (int i = 0; i < badges.Length; i++)
            {
                badges[i] = Ui.Image("Badge" + i, hud.transform, Art.Badge, Color.white);
                Ui.Place(badges[i].rectTransform, 0.5f, 0.5f, 0, 0, 120, 120);
                badgeLetters[i] = Ui.Label("L", badges[i].transform, "C", 72, Art.Brown, TextAnchor.MiddleCenter, false);
                Ui.Fill(badgeLetters[i].rectTransform);
                badges[i].raycastTarget = false; badgeLetters[i].raycastTarget = false;
                badges[i].gameObject.SetActive(false);
            }
            missionBanner = Ui.Label("MissionBanner", hud.transform, "", 64, Art.Custard);
            Ui.Place(missionBanner.rectTransform, 0.5f, 1, 0, -200, 1100, 90);
            missionBanner.gameObject.SetActive(false);
            zoneBanner = Ui.Label("Zone", hud.transform, "", 110, Color.white);
            Ui.Place(zoneBanner.rectTransform, 0.5f, 1, 0, -60, 620, 140);

            zoneBanner.gameObject.SetActive(false);
            countdownText = Ui.Label("Countdown", safe, "3", 240, Color.white);
            Ui.Place(countdownText.rectTransform, 0.5f, 0.5f, 0, 0, 400, 300);
            countdownText.gameObject.SetActive(false);
        }

        void BuildHome()
        {
            home = Ui.Fill(Ui.Rect("Home", safe)).gameObject;
            var title = Ui.Label("Title", home.transform, Words.Title, 170, Color.white);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, -50, 1200, 200);
            // On square screens the title shrinks, so it never covers the best score or the cherries.
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            title.verticalOverflow = VerticalWrapMode.Truncate; // one line only: shrink rather than wrap
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 90;
            title.resizeTextMaxSize = 170;
            homeTitle = title;
            // Five quick taps on the title open the tuning sliders.
            var titleBtn = title.gameObject.AddComponent<Button>();
            title.raycastTarget = true;
            titleBtn.transition = Selectable.Transition.None;
            titleBtn.onClick.AddListener(() =>
            {
                titleTaps++; titleTapT = 1.2f;
                if (titleTaps >= 5) { titleTaps = 0; OpenTuning(); }
            });

            playBtn = Ui.Button("Play", home.transform, Words.Play, Art.Boot, () => { sfx.Play(Snd.Click); NewRun(false); }, 70, Art.Triangle);
            Ui.Place((RectTransform)playBtn.transform, 0.5f, 0.5f, 380, -10, 380, 260);
            // Level: tap to change Easy, Medium, Hard.
            levelBtn = Ui.Button("Level", home.transform, Words.DifficultyNames[0], LevelColor(0), NextLevel, 48);
            Ui.Place((RectTransform)levelBtn.transform, 0.5f, 0.5f, 380, -205, 340, 96);
            ShowLevel();

            var dailyBtn = Ui.Button("Daily", home.transform, Words.Daily, Art.DarkTeal, () => { sfx.Play(Snd.Click); NewRun(true); }, 40, Art.Cherry);
            Ui.Place((RectTransform)dailyBtn.transform, 0.5f, 0, -540, 40, 240, 220);
            var charBtn = Ui.Button("Chars", home.transform, Words.Characters, Art.DarkTeal, () => { sfx.Play(Snd.Click); OpenCharacters(); }, 40, Art.ChickenStomp);
            Ui.Place((RectTransform)charBtn.transform, 0.5f, 0, -270, 40, 240, 220);
            var missBtn = Ui.Button("Missions", home.transform, Words.Missions, Art.DarkTeal, () => { sfx.Play(Snd.Click); OpenMissions(); }, 40, Art.Scroll);
            Ui.Place((RectTransform)missBtn.transform, 0.5f, 0, 0, 40, 240, 220);
            var stickBtn = Ui.Button("Stickers", home.transform, Words.Stickers, Art.DarkTeal, () => { sfx.Play(Snd.Click); OpenStickers(); }, 40, Art.StickerIcon);
            Ui.Place((RectTransform)stickBtn.transform, 0.5f, 0, 270, 40, 240, 220);
            var setBtn = Ui.Button("Settings", home.transform, Words.Settings, Art.DarkTeal, () => { sfx.Play(Snd.Click); ShowOnly(settingsPanel); }, 40, Art.Gear);
            Ui.Place((RectTransform)setBtn.transform, 0.5f, 0, 540, 40, 240, 220);
            homeLevelFill = LevelBar(home.transform, 0.5f, 0.5f, -390, -150, 420, out homeLevel);

            var cherry = Ui.Image("CherryIcon", home.transform, Art.Cherry, Color.white);
            cherry.preserveAspect = true;
            Ui.Place(cherry.rectTransform, 1, 1, -200, -30, 90, 100);
            homeCherries = Ui.Label("Cherries", home.transform, "0", 72, Color.white, TextAnchor.UpperLeft);
            Ui.Place(homeCherries.rectTransform, 1, 1, -20, -38, 180, 90);
            homeBest = Ui.Label("Best", home.transform, "", 44, Art.Cream, TextAnchor.UpperLeft);
            Ui.Place(homeBest.rectTransform, 0, 1, 50, -40, 600, 60);
        }

        void BuildMissions()
        {
            missionsPanel = Ui.Fill(Ui.Rect("Missions", safe)).gameObject;
            var card = Ui.Panel("Card", missionsPanel.transform, new Color(0.18f, 0.55f, 0.53f, 0.95f));
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 0, 1300, 860);
            var t = Ui.Label("Title", card.transform, Words.Missions, 90, Color.white);
            Ui.Place(t.rectTransform, 0.5f, 1, 0, -30, 1000, 110);
            var hint = Ui.Label("Hint", card.transform, Words.MissionsHint, 40, Art.Cream);
            Ui.Place(hint.rectTransform, 0.5f, 1, 0, -140, 1200, 60);
            for (int i = 0; i < 3; i++)
            {
                float y = -250 - i * 170;
                var row = Ui.Panel("Row" + i, card.transform, new Color(0.13f, 0.42f, 0.4f, 1f));
                Ui.Place(row.rectTransform, 0.5f, 1, 0, y, 1120, 140);
                missionChecks[i] = Ui.Image("Icon", row.transform, Art.Star, Color.white);
                missionChecks[i].preserveAspect = true;
                Ui.Place(missionChecks[i].rectTransform, 0, 0.5f, 30, 0, 96, 96);
                missionRows[i] = Ui.Label("Text", row.transform, "", 52, Color.white, TextAnchor.MiddleLeft);
                Ui.Place(missionRows[i].rectTransform, 0, 0.5f, 150, 0, 700, 110);
                var cherry = Ui.Image("Cherry", row.transform, Art.Cherry, Color.white);
                cherry.preserveAspect = true;
                Ui.Place(cherry.rectTransform, 1, 0.5f, -200, 0, 70, 80);
                missionRewards[i] = Ui.Label("Reward", row.transform, "", 56, Art.Custard, TextAnchor.MiddleLeft);
                Ui.Place(missionRewards[i].rectTransform, 1, 0.5f, -20, 0, 170, 100);
            }
            var done = Ui.Label("Done", card.transform, "", 34, new Color(0.9f, 0.9f, 0.9f), TextAnchor.MiddleCenter, false);
            Ui.Place(done.rectTransform, 0.5f, 0, 0, 40, 1000, 50);
            missionsDoneLabel = done;
            var back = Ui.Button("Back", missionsPanel.transform, Words.Back, Art.DarkTeal, () => { sfx.Play(Snd.Click); ShowHome(); }, 44);
            Ui.Place((RectTransform)back.transform, 0, 1, 30, -30, 220, 110);
        }

        Text missionsDoneLabel, homeTitle;

        void OpenMissions()
        {
            for (int i = 0; i < 3; i++)
            {
                var m = Missions.Make(Save.data.missionSlots[i], R);
                missionRows[i].text = MissionLine(m);
                missionRewards[i].text = "+" + m.reward;
            }
            missionsDoneLabel.text = string.Format(Words.MissionsFinished, Save.data.missionsDone);
            ShowOnly(missionsPanel);
        }

        void BuildStickers()
        {
            stickersPanel = Ui.Fill(Ui.Rect("Stickers", safe)).gameObject;
            var card = Ui.Panel("Card", stickersPanel.transform, new Color(0.18f, 0.55f, 0.53f, 0.95f));
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, -10, 1400, 980);
            var t = Ui.Label("Title", card.transform, Words.StickerBook, 80, Color.white);
            Ui.Place(t.rectTransform, 0.5f, 1, 0, -18, 1000, 100);
            stickerCountLabel = Ui.Label("Count", card.transform, "", 36, Art.Cream);
            Ui.Place(stickerCountLabel.rectTransform, 0.5f, 1, 0, -112, 1300, 50);
            for (int i = 0; i < 16; i++)
            {
                int col = i % 4, row = i / 4;
                var cell = Ui.Image("Sticker" + i, card.transform, Art.RoundFill, Art.Cream, true);
                Ui.Place(cell.rectTransform, 0.5f, 1, (col - 1.5f) * 340f, -178 - row * 196, 326, 178);
                stickerCells[i] = cell;
                var pic = Ui.Image("Pic", cell.transform, Art.Cherry, Color.white);
                pic.preserveAspect = true;
                Ui.Place(pic.rectTransform, 0, 0.5f, 10, 0, 120, 120);
                stickerPics[i] = pic;
                var line = Ui.Label("Line", cell.transform, StickerLine(i), 30, Art.Brown, TextAnchor.MiddleLeft, false);
                line.horizontalOverflow = HorizontalWrapMode.Wrap;
                Ui.Place(line.rectTransform, 0, 0.5f, 138, 0, 180, 166);
                stickerTexts[i] = line;
            }
            var back = Ui.Button("Back", stickersPanel.transform, Words.Back, Art.DarkTeal, () => { sfx.Play(Snd.Click); ShowHome(); }, 44);
            Ui.Place((RectTransform)back.transform, 0, 1, 30, -30, 220, 110);
        }

        static Sprite StickerSprite(int i)
        {
            switch (i)
            {
                case 0: return Art.ChickenStomp;
                case 1: return Art.Strawberry;
                case 2: return Art.Pennant;
                case 3: return Art.ChocoBowl;
                case 4: return Art.JellyBowl;
                case 5: return Art.Cherry;
                case 6: return Art.GoldenCherry;
                case 7: return Art.Star;
                case 8: return Art.Biscuit;
                case 9: return Art.Whisk;
                case 10: return Art.Raisins;
                case 11: return Art.Shield;
                case 12: return Art.AirBottle;
                case 13: return Art.Bubble;
                case 14: return Art.Ladle;
                default: return Art.Spoon;
            }
        }

        void OpenStickers()
        {
            int mask = Save.data.stickerMask, got = 0;
            for (int i = 0; i < 16; i++)
            {
                bool have = (mask & (1 << i)) != 0;
                if (have) got++;
                stickerPics[i].sprite = StickerSprite(i);
                // Stickers you have are bright and a little tilted. Missing ones are dark shapes with their goal.
                stickerPics[i].color = have ? Color.white : new Color(0.05f, 0.2f, 0.2f, 0.55f);
                stickerPics[i].rectTransform.localRotation = Quaternion.Euler(0, 0, have ? ((i * 37) % 13 - 6) : 0f);
                stickerCells[i].color = have ? Art.Cream : new Color(0.13f, 0.42f, 0.4f, 1f);
                stickerTexts[i].color = have ? Art.Brown : new Color(0.85f, 0.95f, 0.93f);
            }
            stickerCountLabel.text = string.Format(Words.StickerCount, got, 16, R.stickerReward);
            ShowOnly(stickersPanel);
        }

        void BuildOver()
        {
            overPanel = Ui.Fill(Ui.Rect("Over", safe)).gameObject;
            var card = Ui.Panel("Card", overPanel.transform, new Color(0.18f, 0.55f, 0.53f, 0.92f));
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 20, 1100, 700);
            card.raycastTarget = false;
            overTitle = Ui.Label("Title", card.transform, "", 120, Color.white);
            Ui.Place(overTitle.rectTransform, 0.5f, 1, 0, -30, 1000, 150);
            overScore = Ui.Label("Score", card.transform, "", 56, Color.white);
            Ui.Place(overScore.rectTransform, 0.5f, 1, 0, -185, 1000, 80);
            overBest = Ui.Label("Best", card.transform, "", 48, Art.Custard);
            Ui.Place(overBest.rectTransform, 0.5f, 1, 0, -265, 1000, 70);
            overMissions = Ui.Label("Missions", card.transform, "", 36, Color.white);
            overMissions.verticalOverflow = VerticalWrapMode.Overflow;
            overMissions.alignment = TextAnchor.UpperCenter;
            Ui.Place(overMissions.rectTransform, 0.5f, 1, 0, -338, 1060, 126);
            overLevelFill = LevelBar(card.transform, 0.5f, 0, 0, 140, 600, out overLevel);
            overTap = Ui.Label("Tap", card.transform, Words.TapToRun, 80, Color.white);
            Ui.Place(overTap.rectTransform, 0.5f, 0, 0, 26, 1000, 100);
            overStats = Ui.Label("Stats", overPanel.transform, "", 28, new Color(0.85f, 0.85f, 0.85f, 0.9f), TextAnchor.LowerCenter, false);
            Ui.Place(overStats.rectTransform, 0.5f, 0, 0, 14, 1000, 40);
            overHome = Ui.Button("Home", overPanel.transform, Words.Home, Art.DarkTeal, () => { sfx.Play(Snd.Click); ShowHome(); }, 44);
            Ui.Place((RectTransform)overHome.transform, 0, 0, 40, 40, 240, 120);
            input.blockers.Add((RectTransform)overHome.transform);
            overShare = Ui.Button("Share", overPanel.transform, Words.Share, Art.Boot, () => AdultCheck(ShareDaily), 44);
            Ui.Place((RectTransform)overShare.transform, 1, 0, -40, 40, 240, 120);
            input.blockers.Add((RectTransform)overShare.transform);
        }

        void BuildPause()
        {
            pausePanel = Ui.Fill(Ui.Rect("Pause", canvasRect)).gameObject;
            var dim = pausePanel.AddComponent<Image>(); dim.color = new Color(0, 0, 0, 0.45f);
            var resume = Ui.Button("Resume", pausePanel.transform, Words.Resume, Art.Boot, () => { sfx.Play(Snd.Click); Resume(); }, 70, Art.Triangle);
            Ui.Place((RectTransform)resume.transform, 0.5f, 0.5f, 170, 0, 320, 280);
            var homeB = Ui.Button("Home", pausePanel.transform, Words.Home, Art.DarkTeal, () => { sfx.Play(Snd.Click); pausePanel.SetActive(false); ShowHome(); }, 56);
            Ui.Place((RectTransform)homeB.transform, 0.5f, 0.5f, -230, 0, 320, 200);
        }

        void BuildCharacters()
        {
            charsPanel = Ui.Fill(Ui.Rect("Characters", safe)).gameObject;
            var card = Ui.Panel("Card", charsPanel.transform, new Color(0.18f, 0.55f, 0.53f, 0.95f));
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 0, 1300, 900);
            charImage = Ui.Image("Pic", card.transform, Art.ChickenStomp, Color.white);
            charImage.preserveAspect = true;
            Ui.Place(charImage.rectTransform, 0.5f, 0.5f, 0, 120, 420, 420);
            charName = Ui.Label("Name", card.transform, "", 90, Color.white);
            Ui.Place(charName.rectTransform, 0.5f, 1, 0, -30, 1000, 110);
            charLine = Ui.Label("Line", card.transform, "", 44, Art.Cream);
            Ui.Place(charLine.rectTransform, 0.5f, 0, 0, 230, 1200, 70);
            charCost = Ui.Label("Daily", card.transform, Words.DailyOnlyChicken, 28, new Color(0.9f, 0.9f, 0.9f), TextAnchor.MiddleCenter, false);
            Ui.Place(charCost.rectTransform, 0.5f, 0, 0, 180, 1200, 40);
            charButton = Ui.Button("Choose", card.transform, Words.Choose, Art.Boot, CharacterAction, 56);
            Ui.Place((RectTransform)charButton.transform, 0.5f, 0, 0, 40, 460, 130);
            var left = Ui.Button("Left", card.transform, "<", Art.DarkTeal, () => StepCharacter(-1), 90);
            Ui.Place((RectTransform)left.transform, 0, 0.5f, 40, 80, 160, 220);
            var right = Ui.Button("Right", card.transform, ">", Art.DarkTeal, () => StepCharacter(1), 90);
            Ui.Place((RectTransform)right.transform, 1, 0.5f, -40, 80, 160, 220);
            var back = Ui.Button("Back", charsPanel.transform, Words.Back, Art.DarkTeal, () => { sfx.Play(Snd.Click); ShowHome(); }, 44);
            Ui.Place((RectTransform)back.transform, 0, 1, 30, -30, 220, 110);
        }

        void OpenCharacters() { charIndex = Save.data.chosen; ShowOnly(charsPanel); RefreshCharacter(); }

        void StepCharacter(int d)
        {
            sfx.Play(Snd.Click);
            charIndex = (charIndex + d + CharacterStats.Count) % CharacterStats.Count;
            RefreshCharacter();
        }

        void RefreshCharacter()
        {
            var id = (CharacterId)charIndex;
            var st = CharacterStats.Get(id);
            charImage.color = Tint(id);
            charName.text = Words.CharacterNames[charIndex];
            charLine.text = Words.CharacterLines[charIndex];
            bool owned = Save.data.IsUnlocked(charIndex);
            string label = owned ? (Save.data.chosen == charIndex ? Words.Chosen : Words.Choose)
                : (Save.data.cherries >= st.cost ? string.Format(Words.Unlock, st.cost) : string.Format(Words.NeedMore, st.cost));
            Ui.SetText(charButton, label);
            charButton.interactable = owned ? Save.data.chosen != charIndex : Save.data.cherries >= st.cost;
        }

        void CharacterAction()
        {
            var st = CharacterStats.Get((CharacterId)charIndex);
            if (!Save.data.IsUnlocked(charIndex))
            {
                if (!Save.Spend(st.cost)) return;
                Save.data.unlockedMask |= 1 << charIndex;
                sfx.Play(Snd.Bonus);
            }
            else sfx.Play(Snd.Click);
            Save.data.chosen = charIndex;
            Save.Write();
            RefreshCharacter();
        }

        void TickSwipe()
        {
            if (input.PressedThisFrame) { swipeStartX = input.Position.x; swiping = true; }
            if (swiping && input.ReleasedThisFrame)
            {
                swiping = false;
                float dx = input.Position.x - swipeStartX;
                if (Mathf.Abs(dx) > Screen.width * 0.12f) StepCharacter(dx < 0 ? 1 : -1);
            }
        }

        void BuildSettings()
        {
            settingsPanel = Ui.Fill(Ui.Rect("Settings", safe)).gameObject;
            var card = Ui.Panel("Card", settingsPanel.transform, new Color(0.18f, 0.55f, 0.53f, 0.95f));
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 0, 1200, 860);
            var t = Ui.Label("Title", card.transform, Words.Settings, 90, Color.white);
            Ui.Place(t.rectTransform, 0.5f, 1, 0, -30, 1000, 110);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                settingButtons[i] = Ui.Button("S" + i, card.transform, "", Art.DarkTeal, () => ToggleSetting(k), 52);
                Ui.Place((RectTransform)settingButtons[i].transform, 0.5f, 1, (i % 2 == 0) ? -270 : 270, -190 - (i / 2) * 170, 500, 140);
            }
            var about = Ui.Button("About", card.transform, Words.About, Art.Boot, () => aboutPanel.SetActive(true), 48);
            Ui.Place((RectTransform)about.transform, 0.5f, 0, 0, 60, 420, 130);
            var back = Ui.Button("Back", settingsPanel.transform, Words.Back, Art.DarkTeal, () => { sfx.Play(Snd.Click); ShowHome(); }, 44);
            Ui.Place((RectTransform)back.transform, 0, 1, 30, -30, 220, 110);

            aboutPanel = Ui.Panel("About", safe, new Color(0.18f, 0.55f, 0.53f, 0.98f)).gameObject;
            Ui.Place((RectTransform)aboutPanel.transform, 0.5f, 0.5f, 0, 0, 1300, 900);
            var at = Ui.Label("Text", aboutPanel.transform, Words.AboutText, 40, Color.white, TextAnchor.UpperLeft, false);
            at.horizontalOverflow = HorizontalWrapMode.Wrap;
            Ui.Fill(at.rectTransform); at.rectTransform.offsetMin = new Vector2(60, 180); at.rectTransform.offsetMax = new Vector2(-60, -60);
            var close = Ui.Button("Close", aboutPanel.transform, Words.Close, Art.Boot, () => aboutPanel.SetActive(false), 48);
            Ui.Place((RectTransform)close.transform, 0.5f, 0, 0, 40, 360, 120);
            aboutPanel.SetActive(false);
            RefreshSettings();
        }

        void ToggleSetting(int i)
        {
            var d = Save.data;
            if (i == 0) d.music = !d.music;
            if (i == 1) d.sounds = !d.sounds;
            if (i == 2) d.buzz = !d.buzz;
            if (i == 3) d.lessMotion = !d.lessMotion;
            Save.Write();
            ApplySettings();
            RefreshSettings();
            sfx.Play(Snd.Click);
            if (i == 2 && d.buzz) Haptics.Buzz(tuning.longBuzzMs);
        }

        void RefreshSettings()
        {
            var d = Save.data;
            string[] names = { Words.Music, Words.Sounds, Words.Buzz, Words.LessMotion };
            bool[] vals = { d.music, d.sounds, d.buzz, d.lessMotion };
            for (int i = 0; i < 4; i++)
            {
                Ui.SetText(settingButtons[i], names[i] + ": " + (vals[i] ? Words.On : Words.Off));
                settingButtons[i].GetComponent<Image>().color = vals[i] ? Art.Boot : Art.DarkTeal;
            }
        }

        // ---------------- adult check, break, share ----------------

        void BuildAdult()
        {
            adultPanel = Ui.Fill(Ui.Rect("Adult", canvasRect)).gameObject;
            var dim = adultPanel.AddComponent<Image>(); dim.color = new Color(0, 0, 0, 0.7f);
            adultTitle = Ui.Label("Title", adultPanel.transform, Words.GrownUp, 80, Color.white);
            Ui.Place(adultTitle.rectTransform, 0.5f, 1, 0, -60, 1200, 110);

            adultStage1 = Ui.Fill(Ui.Rect("Stage1", adultPanel.transform)).gameObject;
            var hint = Ui.Label("Hint", adultStage1.transform, Words.HoldDots, 50, Art.Cream);
            Ui.Place(hint.rectTransform, 0.5f, 0.5f, 0, 60, 1400, 80);
            adultDotA = Ui.Image("DotA", adultStage1.transform, Art.Circle, Art.Custard);
            Ui.Place(adultDotA.rectTransform, 0, 0, 60, 60, 200, 200);
            adultDotB = Ui.Image("DotB", adultStage1.transform, Art.Circle, Art.Custard);
            Ui.Place(adultDotB.rectTransform, 1, 0, -60, 60, 200, 200);
            adultRing = Ui.Image("Ring", adultStage1.transform, Art.Ring, Art.Boot);
            Ui.Place(adultRing.rectTransform, 0.5f, 0.5f, 0, -120, 200, 200);
            adultRing.type = Image.Type.Filled; adultRing.fillMethod = Image.FillMethod.Radial360;

            adultStage2 = Ui.Fill(Ui.Rect("Stage2", adultPanel.transform)).gameObject;
            adultQuestion = Ui.Label("Q", adultStage2.transform, "", 100, Color.white);
            Ui.Place(adultQuestion.rectTransform, 0.5f, 0.5f, 0, 120, 1000, 140);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                adultAnswers[i] = Ui.Button("A" + i, adultStage2.transform, "", Art.DarkTeal, () => AdultAnswer(k), 70);
                Ui.Place((RectTransform)adultAnswers[i].transform, 0.5f, 0.5f, (i - 1) * 340, -120, 280, 160);
            }
            var cancel = Ui.Button("Cancel", adultPanel.transform, Words.Back, Art.DarkTeal, () => adultPanel.SetActive(false), 44);
            Ui.Place((RectTransform)cancel.transform, 0, 1, 30, -30, 220, 110);
            adultPanel.SetActive(false);
        }

        void AdultCheck(Action onPass)
        {
            adultPass = onPass;
            adultHold = 0f;
            adultStage1.SetActive(true);
            adultStage2.SetActive(false);
            adultPanel.SetActive(true);
        }

        void TickAdult(float dt)
        {
            if (!adultStage1.activeSelf) return;
            if (InputReader.BothHeld(adultDotA.rectTransform, adultDotB.rectTransform)) adultHold += dt; else adultHold = 0f;
            adultRing.fillAmount = adultHold / 3f;
            if (adultHold >= 3f)
            {
                adultStage1.SetActive(false);
                adultStage2.SetActive(true);
                int a = UnityEngine.Random.Range(6, 10), b = UnityEngine.Random.Range(6, 10);
                adultQuestion.text = string.Format(Words.Question, a, b);
                int right = UnityEngine.Random.Range(0, 3);
                adultAnswer = right;
                for (int i = 0; i < 3; i++)
                {
                    int v = i == right ? a * b : a * b + (i < right ? -(a) : b) + (i == 0 ? -1 : 1);
                    Ui.SetText(adultAnswers[i], v.ToString());
                }
            }
        }

        void AdultAnswer(int i)
        {
            adultPanel.SetActive(false);
            if (i == adultAnswer) adultPass?.Invoke();
        }

        void BuildBreak()
        {
            breakPanel = Ui.Fill(Ui.Rect("Break", canvasRect)).gameObject;
            var dim = breakPanel.AddComponent<Image>(); dim.color = new Color(0, 0, 0, 0.5f);
            var card = Ui.Panel("Card", breakPanel.transform, Art.Custard);
            Ui.Place(card.rectTransform, 0.5f, 0.5f, 0, 0, 1100, 560);
            var t = Ui.Label("T", card.transform, Words.Break, 72, Color.white);
            Ui.Place(t.rectTransform, 0.5f, 1, 0, -60, 1000, 100);
            var b = Ui.Label("B", card.transform, Words.BreakBody, 44, Art.Brown, TextAnchor.MiddleCenter, false);
            Ui.Place(b.rectTransform, 0.5f, 0.5f, 0, 10, 1000, 120);
            b.horizontalOverflow = HorizontalWrapMode.Wrap;
            var ok = Ui.Button("Ok", card.transform, Words.Ok, Art.Boot, () => breakPanel.SetActive(false), 60);
            Ui.Place((RectTransform)ok.transform, 0.5f, 0, 0, 50, 320, 130);
            breakPanel.SetActive(false);
        }

        void ShareDaily()
        {
            string text = string.Format(Words.ShareText, run != null ? run.Score : Save.data.dailyBest, Save.Today());
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var intentClass = new AndroidJavaClass("android.content.Intent"))
                using (var intent = new AndroidJavaObject("android.content.Intent"))
                {
                    intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
                    intent.Call<AndroidJavaObject>("setType", "text/plain");
                    intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text);
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, Words.Share))
                        activity.Call("startActivity", chooser);
                }
                return;
            }
            catch (Exception) { }
#endif
            GUIUtility.systemCopyBuffer = text;
            Popup(Words.Copied, new Vector3(run != null ? run.x : 0f, 2f, 0f));
        }

        // ---------------- tuning sliders ----------------

        void BuildTuning()
        {
            tuningPanel = Ui.Panel("Tuning", canvasRect, new Color(0.12f, 0.16f, 0.16f, 0.97f)).gameObject;
            Ui.Place((RectTransform)tuningPanel.transform, 0.5f, 0.5f, 0, 0, 1500, 980);
            var title = Ui.Label("T", tuningPanel.transform, Words.Tuning, 60, Color.white);
            Ui.Place(title.rectTransform, 0.5f, 1, 0, -20, 600, 80);
            AddSlider(0, "Stomp time", 0.2f, 1.2f, () => R.stompTime, v => R.stompTime = v);
            AddSlider(1, "Sink time", 0.5f, 2.5f, () => R.sinkTime, v => R.sinkTime = v);
            AddSlider(2, "Rise time", 0.6f, 3f, () => R.riseTime, v => R.riseTime = v);
            AddSlider(3, "Stuck time", 0.2f, 1.5f, () => R.stuckTime, v => R.stuckTime = v);
            AddSlider(4, "Tap limit", 0.05f, 0.3f, () => R.tapLimit, v => R.tapLimit = v);
            AddSlider(5, "Air", 1.5f, 6f, () => R.air, v => R.air = v);
            AddSlider(6, "Speed", 4f, 10f, () => R.startSpeed, v => R.startSpeed = v);
            var copy = Ui.Button("Copy", tuningPanel.transform, Words.CopyValues, Art.Boot, () =>
            {
                GUIUtility.systemCopyBuffer = JsonUtility.ToJson(R, true);
                Popup(Words.Copied, new Vector3(run != null ? run.x : 0f, 2f, 0f));
            }, 40);
            Ui.Place((RectTransform)copy.transform, 0.5f, 0, -540, 30, 300, 110);
            if (Debug.isDebugBuild)
            {
                var robot = Ui.Button("Robot", tuningPanel.transform, "Robot plays", Art.DarkTeal, () => autopilot = !autopilot, 40);
                Ui.Place((RectTransform)robot.transform, 0.5f, 0, -180, 30, 300, 110);
                var hits = Ui.Button("Hits", tuningPanel.transform, Words.HitAreas, Art.DarkTeal, () => world.showHitAreas = !world.showHitAreas, 40);
                Ui.Place((RectTransform)hits.transform, 0.5f, 0, 180, 30, 300, 110);
            }
            var close = Ui.Button("Close", tuningPanel.transform, Words.Close, Art.DarkTeal, () => tuningPanel.SetActive(false), 40);
            Ui.Place((RectTransform)close.transform, 0.5f, 0, 540, 30, 300, 110);
            tuningPanel.SetActive(false);
        }

        void AddSlider(int row, string name, float min, float max, Func<float> get, Action<float> set)
        {
            float y = -110 - row * 95;
            var label = Ui.Label(name, tuningPanel.transform, name, 36, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Place(label.rectTransform, 0, 1, 50, y, 360, 70);
            var value = Ui.Label(name + "V", tuningPanel.transform, "", 36, Art.Custard, TextAnchor.MiddleRight, false);
            Ui.Place(value.rectTransform, 1, 1, -50, y, 200, 70);
            var res = new DefaultControls.Resources { standard = Art.RoundFill, background = Art.RoundFill, knob = Art.Circle };
            var go = DefaultControls.CreateSlider(res);
            go.transform.SetParent(tuningPanel.transform, false);
            var rt = (RectTransform)go.transform;
            Ui.Place(rt, 0, 1, 430, y - 15, 780, 40);
            var s = go.GetComponent<Slider>();
            s.minValue = min; s.maxValue = max; s.value = get();
            value.text = get().ToString("0.00");
            s.onValueChanged.AddListener(v => { set(v); value.text = v.ToString("0.00"); });
            sliderRefresh += () => { s.SetValueWithoutNotify(get()); value.text = get().ToString("0.00"); };
        }

        Action sliderRefresh;

        void OpenTuning()
        {
            sliderRefresh?.Invoke();
            tuningPanel.SetActive(true);
        }
    }
}
