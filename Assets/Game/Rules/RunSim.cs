namespace WobbleRun.Rules
{
    public enum EndReason { None, Air, Hit, Spoon }

    [System.Flags]
    public enum RunEvents
    {
        None = 0,
        Cherry = 1 << 0,
        NearMiss = 1 << 1,
        BrokeBiscuit = 1 << 2,
        Bonus = 1 << 3,
        ZoneWarning = 1 << 4,
        ZoneChanged = 1 << 5,
        PowerUp = 1 << 6,
        ShieldPop = 1 << 7,
        Combo = 1 << 8,
        FlavourChanged = 1 << 9,
        PowerEnded = 1 << 10,
        Rush = 1 << 11,
        RushEnded = 1 << 12,
        Smash = 1 << 13,
        Wave = 1 << 14,
        Golden = 1 << 15,
        Bounce = 1 << 16,
        Bubble = 1 << 17,
        Letter = 1 << 18,
        Word = 1 << 19,
    }

    /// <summary>One run: movement, course, spoon, score and how it ends. Step at 60 per second.</summary>
    public sealed class RunSim
    {
        public readonly TuningData t;
        public readonly CharacterStats character;
        public readonly Course course;

        public Runner runner;
        public Spoon spoon;
        public float x, time;
        public Zone zone;
        public MoveParams p;

        public int bonusPoints;
        public int cherriesTaken;
        public int lastBonus;      // points of the latest bonus, for the "+25" popup
        public float lastBonusX, lastBonusY;
        public bool over;
        public EndReason reason;
        public int hitIndex = -1;
        public float lastBrokenX;

        // Power-ups
        public bool shield;
        public float shieldGraceT, airBottleT, magnetT;
        public PowerKind lastPower;
        public float lastPowerX, lastPowerY;

        // Combo and counts (for missions)
        public int combo, bestCombo;
        public int nearMisses, bottoms, powerUpsTaken;
        public Flavour flavour;

        // Golden Rush
        public int rushMeter;
        public float rushT;
        public int rushes, smashed;
        public float lastSmashX, lastSmashY;
        public ObstacleKind lastSmashKind;

        // Cherry Wave and sticker counts
        public int goldenTaken, shieldSaves, lowAirSurfaces;
        public float lastGoldX, lastGoldY;
        int nextWave;

        // Jelly Bounce and air bubbles
        public int bounces, flaps, bubblesTaken;
        public float lastBubbleX, lastBubbleY;
        int firstJelly, firstBubble;

        // C-U-S-T-A-R-D
        public int letters;       // letters of the current word (0 to 6)
        public int lettersTotal;  // every letter taken this run
        public int words;         // times the whole word was spelled
        public float lastLetterX, lastLetterY;
        int firstLetter;

        public RunnerEvents runnerEvents; // collected since ClearEvents
        public RunEvents runEvents;

        int firstObstacle;
        int firstCherry;
        int firstPower;
        float minClear = 999f;
        int minClearIndex = -1;
        Zone warnedFor;
        float warnedAt = -1f;

        public int Metres => (int)x;
        public int Score => Metres + bonusPoints;

        public RunSim(int seed, TuningData tuning, CharacterStats ch)
        {
            t = tuning;
            character = ch;
            course = new Course(seed, tuning, ch);
            zone = Zone.Warm;
            p = MoveParams.From(t, ch, zone);
            runner = Runner.Start(p);
            spoon = Spoon.Start(t);
            course.EnsureUntil(120f);
        }

        public void ClearEvents()
        {
            runnerEvents = RunnerEvents.None;
            runEvents = RunEvents.None;
        }

        public void Step(bool down)
        {
            if (over) return;
            float dt = Course.Dt;

            var z = Zones.At(x, t);
            if (z != zone) { zone = z; runEvents |= RunEvents.ZoneChanged; }
            float next = Zones.NextChange(x, t);
            if (next - x <= t.zoneWarnAhead && warnedAt != next)
            {
                warnedAt = next;
                warnedFor = Zones.At(next + 0.01f, t);
                runEvents |= RunEvents.ZoneWarning;
            }
            p = MoveParams.From(t, character, zone);
            if (runner.air > p.airMax) runner.air = p.airMax;

            if (airBottleT > 0f)
            {
                runner.air = p.airMax;
                airBottleT -= dt;
                if (airBottleT <= 0f) { airBottleT = 0f; runEvents |= RunEvents.PowerEnded; }
            }
            if (magnetT > 0f) { magnetT -= dt; if (magnetT <= 0f) { magnetT = 0f; runEvents |= RunEvents.PowerEnded; } }
            if (shieldGraceT > 0f) shieldGraceT -= dt;
            if (rushT > 0f)
            {
                runner.air = p.airMax;
                rushT -= dt;
                if (rushT <= 0f)
                {
                    rushT = 0f;
                    if (shieldGraceT < t.rushGrace) shieldGraceT = t.rushGrace;
                    runEvents |= RunEvents.RushEnded;
                }
            }

            var ev = runner.Step(down, dt, p);
            runnerEvents |= ev;
            if ((ev & RunnerEvents.Flap) != 0) flaps++;

            if ((ev & RunnerEvents.Stuck) != 0) spoon.OnStuck(t);
            if ((ev & RunnerEvents.BackFromBottom) != 0) { bottoms++; AddBonus(t.pointsBottom, x, p.surfaceY); }
            if ((ev & RunnerEvents.LowAirSurface) != 0) { lowAirSurfaces++; AddBonus(t.pointsLowAir, x, p.surfaceY + 0.5f); }

            x += t.SpeedAt(x) * dt;
            time += dt;
            var f = Flavours.At(x, t);
            if (f != flavour) { flavour = f; runEvents |= RunEvents.FlavourChanged; }
            course.EnsureUntil(x + 80f);
            var waves = course.waves;
            if (nextWave < waves.Count && x >= waves[nextWave].from - t.waveWarn) { nextWave++; runEvents |= RunEvents.Wave; }

            if (spoon.Step(dt, t)) { End(EndReason.Spoon); return; }
            if ((ev & RunnerEvents.AirOut) != 0) { End(EndReason.Air); return; }

            CheckJellies();
            CheckObstacles();
            if (over) return;
            CheckCherries();
            CheckPowerUps();
            CheckBubbles();
            CheckLetters();
        }

        void CheckLetters()
        {
            var list = course.letters;
            float reach = magnetT > 0f ? t.magnetReach : t.hitRadius + t.pickReach;
            for (int i = firstLetter; i < list.Count; i++)
            {
                var l = list[i];
                if (l.x > x + reach) break;
                if (l.x < x - reach) { if (i == firstLetter) firstLetter++; continue; }
                if (l.taken) continue;
                float dx = l.x - x, dy = l.y - runner.y;
                if (dx * dx + dy * dy > reach * reach) continue;
                l.taken = true;
                l.takenAt = time;
                list[i] = l;
                TakeLetter(l.x, l.y);
            }
        }

        /// <summary>The next letter of the word. The last one spells it: big bonus, cherries and a Golden Rush. Public for tests.</summary>
        public void TakeLetter(float lx, float ly)
        {
            lettersTotal++;
            letters++;
            lastLetterX = lx; lastLetterY = ly;
            runEvents |= RunEvents.Letter;
            if (letters >= Word.Length)
            {
                letters = 0;
                words++;
                cherriesTaken += t.wordCherries;
                AddBonus(t.pointsWord, lx, ly + 1f);
                runEvents |= RunEvents.Word;
                StartRush();
                return;
            }
            AddBonus(t.pointsLetter, lx, ly + 0.8f);
        }

        void CheckJellies()
        {
            var list = course.jellies;
            float half = t.jellyWidth * 0.5f;
            for (int i = firstJelly; i < list.Count; i++)
            {
                var j = list[i];
                if (j.x - half > x) break;
                if (j.x + half < x) { if (i == firstJelly) firstJelly++; continue; }
                if (j.used || runner.mode != RunnerMode.Top) continue;
                j.used = true;
                list[i] = j;
                runner.Bounce(p);
                bounces++;
                runnerEvents |= RunnerEvents.Bounce;
                runEvents |= RunEvents.Bounce;
                AddBonus(t.pointsBounce, j.x, t.topY + 1.2f);
            }
        }

        void CheckBubbles()
        {
            var list = course.bubbles;
            float reach = t.hitRadius + t.pickReach;
            for (int i = firstBubble; i < list.Count; i++)
            {
                var b = list[i];
                if (b.x > x + reach) break;
                if (b.x < x - reach) { if (i == firstBubble) firstBubble++; continue; }
                if (b.taken) continue;
                float dx = b.x - x, dy = b.y - runner.y;
                if (dx * dx + dy * dy > reach * reach) continue;
                b.taken = true;
                b.takenAt = time;
                list[i] = b;
                bubblesTaken++;
                runner.air += t.bubbleAir;
                if (runner.air > p.airMax) runner.air = p.airMax;
                lastBubbleX = b.x; lastBubbleY = b.y;
                runEvents |= RunEvents.Bubble;
                AddBonus(t.pointsBubble, b.x, b.y + 0.8f);
                AddRush(t.rushPerBubble);
            }
        }

        public Zone UpcomingZone => warnedFor;
        public float UpcomingZoneAt => warnedAt;

        void CheckObstacles()
        {
            float r = t.hitRadius;
            var list = course.obstacles;
            for (int i = firstObstacle; i < list.Count; i++)
            {
                var o = list[i];
                if (o.Left - r > x) break;
                if (o.Right + r < x)
                {
                    if (i == firstObstacle)
                    {
                        bool near = minClearIndex == i && minClear >= 0f && minClear < t.nearMissDistance;
                        OnPassed(near, o.broken || o.shielded);
                        firstObstacle++;
                        minClear = 999f;
                        minClearIndex = -1;
                    }
                    continue;
                }
                if (o.broken || o.shielded) continue;
                float c = o.Clearance(x, runner.y, r, time, t, t.hitKindness);
                if (c < 0f && shieldGraceT > 0f) { o.shielded = true; list[i] = o; continue; }
                if (c < 0f)
                {
                    if (rushT > 0f)
                    {
                        o.broken = true;
                        list[i] = o;
                        smashed++;
                        lastSmashX = o.x; lastSmashY = runner.y; lastSmashKind = o.kind;
                        AddBonus(t.pointsSmash, o.x, runner.y + 1f);
                        runEvents |= RunEvents.Smash;
                        continue;
                    }
                    if (o.kind == ObstacleKind.Biscuit && o.thin && character.breaksThinBiscuits)
                    {
                        o.broken = true;
                        list[i] = o;
                        smashed++;
                        lastBrokenX = o.x;
                        runEvents |= RunEvents.BrokeBiscuit;
                        continue;
                    }
                    if (shield)
                    {
                        shieldSaves++;
                        shield = false;
                        shieldGraceT = t.shieldGrace;
                        o.shielded = true;
                        list[i] = o;
                        runEvents |= RunEvents.ShieldPop;
                        continue;
                    }
                    hitIndex = i;
                    End(EndReason.Hit);
                    return;
                }
                if (i == firstObstacle)
                {
                    if (minClearIndex != i) { minClearIndex = i; minClear = c; }
                    else if (c < minClear) minClear = c;
                }
            }
        }

        void CheckCherries()
        {
            var list = course.cherries;
            float reach = magnetT > 0f ? t.magnetReach : t.hitRadius + t.pickReach;
            float behind = t.hitRadius + t.pickReach;
            for (int i = firstCherry; i < list.Count; i++)
            {
                var c = list[i];
                if (c.x > x + reach) break;
                if (c.x < x - behind)
                {
                    if (i == firstCherry) firstCherry++;
                    continue;
                }
                if (c.taken) continue;
                float dx = c.x - x, dy = c.y - runner.y;
                if (dx * dx + dy * dy <= reach * reach)
                {
                    c.taken = true;
                    c.takenAt = time;
                    list[i] = c;
                    if (c.golden)
                    {
                        cherriesTaken += t.goldenCherries;
                        goldenTaken++;
                        lastGoldX = c.x; lastGoldY = c.y;
                        AddBonus(t.pointsGolden, c.x, c.y + 0.5f);
                        runEvents |= RunEvents.Golden;
                        AddRush(t.rushPerGolden);
                        continue;
                    }
                    cherriesTaken++;
                    bonusPoints += t.pointsCherry;
                    runEvents |= RunEvents.Cherry;
                    AddRush(t.rushPerCherry);
                }
            }
        }

        void CheckPowerUps()
        {
            var list = course.powerUps;
            float reach = t.hitRadius + t.pickReach;
            for (int i = firstPower; i < list.Count; i++)
            {
                var u = list[i];
                if (u.x > x + reach) break;
                if (u.x < x - reach)
                {
                    if (i == firstPower) firstPower++;
                    continue;
                }
                if (u.taken) continue;
                float dx = u.x - x, dy = u.y - runner.y;
                if (dx * dx + dy * dy > reach * reach) continue;
                u.taken = true;
                list[i] = u;
                Take(u.kind);
                lastPowerX = u.x; lastPowerY = u.y;
            }
        }

        /// <summary>Gives her a power-up. Public for tests.</summary>
        public void Take(PowerKind k)
        {
            powerUpsTaken++;
            lastPower = k;
            runEvents |= RunEvents.PowerUp;
            switch (k)
            {
                case PowerKind.Shield: shield = true; break;
                case PowerKind.AirBottle: airBottleT = t.airBottleTime; runner.air = p.airMax; break;
                default: magnetT = t.magnetTime; break;
            }
        }

        /// <summary>An obstacle is behind her. Near misses in a row build the combo. Public for tests.</summary>
        public void OnPassed(bool nearMiss, bool skipped)
        {
            if (skipped) return; // smashed or shielded obstacles neither count nor break the combo
            if (!nearMiss) { combo = 0; return; }
            nearMisses++;
            combo++;
            if (combo > bestCombo) bestCombo = combo;
            int mul = combo < t.comboMax ? combo : t.comboMax;
            AddBonus(t.pointsNearMiss * mul, x, runner.y + 1f);
            runEvents |= RunEvents.NearMiss;
            if (combo >= 2) runEvents |= RunEvents.Combo;
            AddRush(t.rushPerNearMiss);
        }

        /// <summary>Fills the gold bar. When it is full, the Golden Rush starts. Public for tests.</summary>
        public void AddRush(int n)
        {
            if (rushT > 0f || n <= 0 || t.rushNeed <= 0) return;
            rushMeter += n;
            if (rushMeter >= t.rushNeed) StartRush();
        }

        /// <summary>Golden Rush: for a while she smashes everything she touches, air stays full, the spoon goes back.</summary>
        public void StartRush()
        {
            rushMeter = 0;
            rushT = t.rushTime;
            rushes++;
            spoon.distance = t.spoonStart;
            spoon.sinceStuck = 0f;
            runner.air = p.airMax;
            runEvents |= RunEvents.Rush;
        }

        /// <summary>The gold bar: fills up before the rush, empties during it.</summary>
        public float RushFill => rushT > 0f ? rushT / t.rushTime : (t.rushNeed > 0 ? rushMeter / (float)t.rushNeed : 0f);

        public int ComboMul => combo < 1 ? 1 : (combo < t.comboMax ? combo : t.comboMax);

        void AddBonus(int points, float bx, float by)
        {
            bonusPoints += points;
            lastBonus = points;
            lastBonusX = bx;
            lastBonusY = by;
            runEvents |= RunEvents.Bonus;
        }

        void End(EndReason why)
        {
            over = true;
            reason = why;
        }
    }
}
