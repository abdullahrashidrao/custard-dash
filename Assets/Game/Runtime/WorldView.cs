using System.Collections.Generic;
using UnityEngine;
using WobbleRun.Rules;

namespace WobbleRun
{
    /// <summary>Draws the run: chicken, obstacles, cherries, plates, spoon and effects. Everything is pooled.</summary>
    public class WorldView : MonoBehaviour
    {
        class Pool
        {
            readonly List<Transform> items = new List<Transform>();
            readonly System.Func<Transform> make;
            int used;
            public Pool(System.Func<Transform> make) { this.make = make; }
            public void Begin() { used = 0; }
            public Transform Next()
            {
                if (used == items.Count) items.Add(make());
                var t = items[used++];
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                return t;
            }
            public void End() { for (int i = used; i < items.Count; i++) if (items[i].gameObject.activeSelf) items[i].gameObject.SetActive(false); }
        }

        struct Particle { public Vector2 p, v; public float life, max, size; public Color c; public bool gravity; }

        Tuning tuning;
        public TuningData active; // the numbers of the level being played
        TuningData T => active ?? tuning.rules;

        public SpriteRenderer chicken;
        SpriteRenderer stuckBlock, spoon, spoonShadow;
        readonly SpriteRenderer[] bubbles = new SpriteRenderer[3];
        Pool biscuits, ladles, raisins, berries, whisks, cherries, powers, goldens, jellies, airBubbles, fishes;
        readonly SpriteRenderer[] flapDots = new SpriteRenderer[3];
        SpriteRenderer airOutline, airBack, airFill, airIcon; // the air bar over her head
        const float AirBarW = 1.8f, AirBarH = 0.26f;
        float boingT = 9f; // time since the last bounce, for the jelly's wobble
        SpriteRenderer shieldBubble, magnetRing, flagPole, flagCloth, rushGlow;
        float rushK, sparkT;
        public float bestX; // where the best run ended; 0 hides the flag
        SpriteRenderer[] plates = new SpriteRenderer[6];
        float[] plateX = new float[6], plateT = new float[6];
        int nextPlate;
        Particle[] parts = new Particle[96];
        SpriteRenderer[] partViews = new SpriteRenderer[96];
        int nextPart;
        LineRenderer[] debugLines = new LineRenderer[6];
        public bool showHitAreas;
        public Color chickenTint = Color.white;

        float squash; // 1 = just stomped
        float visualY;
        float bob;
        public float hitFlash;

        public void Init(Tuning t)
        {
            tuning = t;
            chicken = Art.NewSprite("Chicken", transform, Art.ChickenStomp, 10);
            stuckBlock = Art.NewSprite("StuckBlock", transform, Art.HardCustard, 12, new Color(1, 1, 1, 0.92f));
            stuckBlock.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++)
            {
                bubbles[i] = Art.NewSprite("Air" + i, transform, Art.Bubble, 18);
                bubbles[i].transform.localScale = Vector3.one * 0.9f;
            }
            for (int i = 0; i < plates.Length; i++)
            {
                plates[i] = Art.NewSprite("Plate" + i, transform, Art.HardCustard, 8);
                plates[i].transform.localScale = new Vector3(1f, 0.55f, 1f);
                plates[i].gameObject.SetActive(false);
                plateT[i] = 99f;
            }
            spoonShadow = Art.NewSprite("SpoonShadow", transform, Art.SoftCircle, 9, new Color(0.29f, 0.14f, 0.07f, 0.35f));
            spoon = Art.NewSprite("Spoon", transform, Art.Spoon, 20);
            spoon.transform.rotation = Quaternion.Euler(0, 0, -35f);

            biscuits = new Pool(() =>
            {
                var root = new GameObject("Biscuit").transform; root.SetParent(transform, false);
                var a = Art.NewSprite("A", root, Art.Biscuit, 0); a.transform.localPosition = new Vector3(0, 2f, 0);
                var b = Art.NewSprite("B", root, Art.Biscuit, 0); b.transform.localPosition = new Vector3(0, 5.9f, 0);
                var c = Art.NewSprite("Crack", root, Art.Crack, 1); c.transform.localPosition = new Vector3(0, 1.6f, 0); c.transform.localScale = new Vector3(1.2f, 0.85f, 1f);
                return root;
            });
            ladles = new Pool(() => Art.NewSprite("Ladle", transform, Art.Ladle, 0).transform);
            raisins = new Pool(() => Art.NewSprite("Raisins", transform, Art.Raisins, 0).transform);
            berries = new Pool(() => Art.NewSprite("Strawberry", transform, Art.Strawberry, 0).transform);
            whisks = new Pool(() =>
            {
                var root = new GameObject("Whisk").transform; root.SetParent(transform, false);
                var rod = Art.NewSprite("Rod", root, Art.White, -1, Art.Hex(0x9AA7AE)); rod.transform.localPosition = new Vector3(0, 4.5f, 0); rod.transform.localScale = new Vector3(0.14f, 8f, 1f);
                Art.NewSprite("Head", root, Art.Whisk, 0).transform.localPosition = new Vector3(0, 0.25f, 0);
                return root;
            });
            fishes = new Pool(() => Art.NewSprite("Fish", transform, Art.Fish, 0).transform);
            cherries = new Pool(() => Art.NewSprite("Cherry", transform, Art.Cherry, 5).transform);
            goldens = new Pool(() =>
            {
                var root = new GameObject("GoldenCherry").transform; root.SetParent(transform, false);
                var halo = Art.NewSprite("Halo", root, Art.SoftCircle, 5, new Color(1f, 0.85f, 0.3f, 0.85f));
                halo.transform.localScale = Vector3.one * 2.8f;
                var c = Art.NewSprite("Cherry", root, Art.GoldenCherry, 6);
                c.transform.localScale = Vector3.one * 1.5f;
                var shine = Art.NewSprite("Shine", root, Art.Circle, 7, new Color(1f, 1f, 1f, 0.9f));
                shine.transform.localPosition = new Vector3(-0.5f, 0.45f, 0f);
                shine.transform.localScale = Vector3.one * 0.1f;
                return root;
            });
            jellies = new Pool(() => Art.NewSprite("Jelly", transform, Art.Jelly, 6).transform);
            airBubbles = new Pool(() =>
            {
                var root = new GameObject("AirBubble").transform; root.SetParent(transform, false);
                // Bright blue-white, so it stands out from the custard (and never looks like hard custard).
                var halo = Art.NewSprite("Halo", root, Art.SoftCircle, 4, new Color(0.45f, 0.85f, 1f, 0.9f));
                halo.transform.localScale = Vector3.one * 2.8f;
                var b = Art.NewSprite("Bubble", root, Art.Bubble, 5);
                b.transform.localScale = Vector3.one * 2.1f;
                var ring = Art.NewSprite("Ring", root, Art.Ring, 6, new Color(1f, 1f, 1f, 0.95f));
                ring.transform.localScale = Vector3.one * 1.25f;
                return root;
            });
            airOutline = Art.NewSprite("AirOutline", transform, Art.White, 19, Art.Brown);
            airOutline.transform.localScale = new Vector3(AirBarW + 0.12f, AirBarH + 0.12f, 1f);
            airBack = Art.NewSprite("AirBack", transform, Art.White, 20, new Color(0.16f, 0.33f, 0.32f));
            airBack.transform.localScale = new Vector3(AirBarW, AirBarH, 1f);
            airFill = Art.NewSprite("AirFill", transform, Art.White, 21, Art.Hex(0x7FD8FF));
            airIcon = Art.NewSprite("AirIcon", transform, Art.Bubble, 22);
            airIcon.transform.localScale = Vector3.one * 1.1f;
            ShowAirBar(false);
            for (int i = 0; i < flapDots.Length; i++)
            {
                flapDots[i] = Art.NewSprite("Flap" + i, transform, Art.Circle, 18, Color.white);
                flapDots[i].transform.localScale = Vector3.one * 0.28f;
                flapDots[i].gameObject.SetActive(false);
            }
            rushGlow = Art.NewSprite("RushGlow", transform, Art.SoftCircle, 9, new Color(1f, 0.82f, 0.2f, 0.6f));
            rushGlow.gameObject.SetActive(false);
            powers = new Pool(() =>
            {
                var root = new GameObject("PowerUp").transform; root.SetParent(transform, false);
                var halo = Art.NewSprite("Halo", root, Art.SoftCircle, 5, new Color(1f, 1f, 0.85f, 0.85f));
                halo.transform.localScale = Vector3.one * 2.4f;
                Art.NewSprite("Icon", root, Art.Shield, 6);
                return root;
            });
            shieldBubble = Art.NewSprite("ShieldBubble", transform, Art.Circle, 11, new Color(0.55f, 0.85f, 1f, 0.3f));
            var rim = Art.NewSprite("Rim", shieldBubble.transform, Art.Ring, 12, new Color(0.8f, 0.96f, 1f, 0.95f));
            var shine = Art.NewSprite("Shine", shieldBubble.transform, Art.Circle, 12, new Color(1f, 1f, 1f, 0.7f));
            shine.transform.localPosition = new Vector3(-0.22f, 0.24f, 0f);
            shine.transform.localScale = Vector3.one * 0.14f;
            shieldBubble.gameObject.SetActive(false);
            magnetRing = Art.NewSprite("MagnetRing", transform, Art.Ring, 9, new Color(0.89f, 0.2f, 0.23f, 0.5f));
            magnetRing.gameObject.SetActive(false);
            flagPole = Art.NewSprite("FlagPole", transform, Art.White, 3, Art.Brown);
            flagPole.transform.localScale = new Vector3(0.12f, 3.4f, 1f);
            flagCloth = Art.NewSprite("FlagCloth", transform, Art.Pennant, 4);
            flagCloth.transform.localScale = Vector3.one * 1.1f;

            for (int i = 0; i < parts.Length; i++)
            {
                partViews[i] = Art.NewSprite("P" + i, transform, Art.Drop, 17);
                partViews[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < debugLines.Length; i++)
            {
                var go = new GameObject("Hit" + i);
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = Art.Unlit; lr.sortingOrder = 50; lr.widthMultiplier = 0.04f;
                lr.startColor = lr.endColor = Color.magenta; lr.loop = true; lr.positionCount = 24;
                lr.gameObject.SetActive(false);
                debugLines[i] = lr;
            }
        }

        public void ResetView()
        {
            for (int i = 0; i < plates.Length; i++) { plates[i].gameObject.SetActive(false); plateT[i] = 99f; }
            for (int i = 0; i < parts.Length; i++) { parts[i].life = 0f; partViews[i].gameObject.SetActive(false); }
            squash = 0f;
            hitFlash = 0f;
            shieldBubble.gameObject.SetActive(false);
            magnetRing.gameObject.SetActive(false);
            rushGlow.gameObject.SetActive(false);
            rushK = 0f;
            boingT = 9f;
            for (int i = 0; i < flapDots.Length; i++) flapDots[i].gameObject.SetActive(false);
            ShowAirBar(false);
            chicken.transform.rotation = Quaternion.identity;
            chicken.transform.localScale = Vector3.one;
            visualY = T.topY;
        }

        // ---------- effects ----------

        void ShowAirBar(bool on)
        {
            if (airOutline.gameObject.activeSelf == on) return;
            airOutline.gameObject.SetActive(on); airBack.gameObject.SetActive(on);
            airFill.gameObject.SetActive(on); airIcon.gameObject.SetActive(on);
        }

        /// <summary>The jelly she just landed on wobbles.</summary>
        public void Boing() { boingT = 0f; squash = 1f; }

        /// <summary>A flap squashes her for a moment.</summary>
        public void Flap() { squash = 0.7f; }

        public void Plate(float x)
        {
            int i = nextPlate; nextPlate = (nextPlate + 1) % plates.Length;
            plateX[i] = x; plateT[i] = 0f;
            plates[i].gameObject.SetActive(true);
            squash = 1f;
        }

        public void Splash(float x, float y, int count, float power, Color? color = null, bool small = false)
        {
            for (int k = 0; k < count; k++)
            {
                int i = nextPart; nextPart = (nextPart + 1) % parts.Length;
                float ang = Random.Range(25f, 155f) * Mathf.Deg2Rad;
                float sp = Random.Range(0.5f, 1f) * power;
                parts[i] = new Particle
                {
                    p = new Vector2(x + Random.Range(-0.3f, 0.3f), y),
                    v = new Vector2(Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp),
                    life = 0f, max = Random.Range(0.4f, 0.7f), size = small ? Random.Range(0.6f, 0.9f) : Random.Range(0.9f, 1.5f),
                    c = color ?? Color.white, gravity = true,
                };
            }
        }

        public void Float(float x, float y, int count, Color c, float rise)
        {
            for (int k = 0; k < count; k++)
            {
                int i = nextPart; nextPart = (nextPart + 1) % parts.Length;
                parts[i] = new Particle
                {
                    p = new Vector2(x + Random.Range(-0.4f, 0.4f), y + Random.Range(-0.3f, 0.3f)),
                    v = new Vector2(Random.Range(-0.2f, 0.2f), rise * Random.Range(0.6f, 1.2f)),
                    life = 0f, max = Random.Range(0.8f, 1.4f), size = Random.Range(0.9f, 1.6f), c = c, gravity = false,
                };
            }
        }

        // ---------- drawing ----------

        public void Draw(RunSim run, float dt, float camLeft, float camRight, CustardView custard)
        {
            float x = run.x;
            var r = run.runner;
            var p = run.p;

            // Chicken
            bob += dt * 14f;
            float y = r.y;
            if (r.mode == RunnerMode.Top)
            {
                if (r.hopT > 0f) y += Mathf.Sin(Mathf.PI * (1f - r.hopT / p.hopTime)) * 0.45f;
                else y += Mathf.Abs(Mathf.Sin(bob)) * 0.06f + custard.HeightAt(x);
            }
            visualY = Mathf.Lerp(visualY, y, 1f - Mathf.Exp(-dt * 30f));
            chicken.transform.position = new Vector3(x, visualY, 0f);
            Sprite s;
            if (r.mode == RunnerMode.Stuck) s = Art.ChickenStuck;
            else if (r.mode == RunnerMode.Fly) s = r.vy > 0f ? Art.ChickenRise : Art.ChickenStomp;
            else if (r.mode == RunnerMode.Top) s = Art.ChickenStomp;
            else if (r.rising) s = Art.ChickenRise;
            else s = Art.ChickenSink;
            chicken.sprite = s;
            squash = Mathf.MoveTowards(squash, 0f, dt * 5f);
            float sq = tuning.stompKick > 0f ? squash : 0f;
            float stretch = (r.mode == RunnerMode.Under && !r.rising && r.y > p.deepY + 0.1f) ? 0.06f : 0f;
            // Golden Rush: she grows a little, shines gold and leaves sparkles. It flickers as it runs out.
            bool rushing = run.rushT > 0f;
            rushK = Mathf.MoveTowards(rushK, rushing ? 1f : 0f, dt * 4f);
            float grow = 1f + 0.25f * rushK;
            chicken.transform.localScale = new Vector3(1f + sq * 0.18f - stretch, 1f - sq * 0.15f + stretch * 1.5f, 1f) * grow;
            float tilt = r.mode == RunnerMode.Under ? (r.rising ? 12f : -10f) : (r.mode == RunnerMode.Fly ? Mathf.Clamp(r.vy * 2.5f, -20f, 22f) : 0f);
            chicken.transform.rotation = Quaternion.Euler(0, 0, tilt);
            // Flaps left: small white dots above her head while she flies.
            for (int i = 0; i < flapDots.Length; i++)
            {
                bool on = r.mode == RunnerMode.Fly && i < r.flapsLeft;
                if (flapDots[i].gameObject.activeSelf != on) flapDots[i].gameObject.SetActive(on);
                if (on) flapDots[i].transform.position = new Vector3(x - 0.35f + i * 0.35f, visualY + 1.35f, 0f);
            }
            hitFlash = Mathf.MoveTowards(hitFlash, 0f, dt * 3f);
            Color tint = chickenTint;
            if (rushK > 0f)
            {
                float shine = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
                tint = Color.Lerp(chickenTint, Color.Lerp(Art.Gold, Color.white, 0.35f * shine), rushK);
                if (rushing && run.rushT < 1f && Mathf.Repeat(Time.time * 8f, 1f) < 0.4f) tint = chickenTint;
            }
            tint = Color.Lerp(tint, Color.red, hitFlash);
            // Short blink after the rush or a shield pop: nothing can hit her yet.
            if (!rushing && run.shieldGraceT > 0f && Mathf.Repeat(Time.time * 12f, 1f) < 0.5f) tint.a = 0.45f;
            chicken.color = tint;
            bool glow = rushK > 0.01f;
            if (rushGlow.gameObject.activeSelf != glow) rushGlow.gameObject.SetActive(glow);
            if (glow)
            {
                rushGlow.transform.position = new Vector3(x, visualY, 0f);
                rushGlow.transform.localScale = Vector3.one * (3.4f + 0.3f * Mathf.Sin(Time.time * 10f)) * rushK;
                sparkT -= dt;
                if (rushing && sparkT <= 0f) { sparkT = 0.04f; Float(x - 0.7f, visualY, 1, Art.Gold, 0.8f); }
            }

            // Stuck block: pale and cracked, the same picture as stomped custard.
            bool stuck = r.mode == RunnerMode.Stuck;
            if (stuckBlock.gameObject.activeSelf != stuck) stuckBlock.gameObject.SetActive(stuck);
            if (stuck)
            {
                stuckBlock.transform.position = new Vector3(x, r.y, 0f);
                float wob = Mathf.Sin(Time.time * 60f) * 0.02f;
                stuckBlock.transform.localScale = new Vector3(1.15f + wob, 2.9f, 1f);
            }

            // Air bubbles
            bool showAir = r.air < p.airMax - 0.01f;
            float per = p.airMax / 3f;
            for (int i = 0; i < 3; i++)
            {
                bool on = showAir && r.air > per * i;
                if (on && i == 0 && r.air < T.lowAirWarning) on = Mathf.Repeat(Time.time * 6f, 1f) < 0.6f;
                if (bubbles[i].gameObject.activeSelf != on) bubbles[i].gameObject.SetActive(on);
                if (on) bubbles[i].transform.position = new Vector3(x - 1.1f, visualY + 0.7f - i * 0.45f, 0f);
            }

            // Air bar over her head: full is blue, it turns orange, then red and blinks when almost empty.
            ShowAirBar(showAir);
            if (showAir)
            {
                float k = Mathf.Clamp01(r.air / p.airMax);
                float by = visualY + 1.5f;
                airOutline.transform.position = new Vector3(x, by, 0f);
                airBack.transform.position = new Vector3(x, by, 0f);
                float w = AirBarW * k;
                airFill.transform.localScale = new Vector3(w, AirBarH, 1f);
                airFill.transform.position = new Vector3(x - AirBarW * 0.5f + w * 0.5f, by, 0f);
                Color c = k > 0.5f ? Art.Hex(0x7FD8FF) : Art.Hex(0xFFA53D);
                if (r.air < T.lowAirWarning)
                {
                    c = Art.Boot;
                    if (Mathf.Repeat(Time.time * 6f, 1f) > 0.6f) c = Color.white;
                }
                airFill.color = c;
                airIcon.transform.position = new Vector3(x - AirBarW * 0.5f - 0.25f, by, 0f);
                float pop = r.air < T.lowAirWarning ? 1f + 0.15f * Mathf.Sin(Time.time * 18f) : 1f;
                airIcon.transform.localScale = Vector3.one * 1.1f * pop;
            }

            // Plates melt away over one stomp.
            for (int i = 0; i < plates.Length; i++)
            {
                if (plateT[i] > T.stompTime) { if (plates[i].gameObject.activeSelf) plates[i].gameObject.SetActive(false); continue; }
                plateT[i] += dt;
                float k = 1f - plateT[i] / T.stompTime;
                plates[i].transform.position = new Vector3(plateX[i], T.surfaceY + custard.HeightAt(plateX[i]) - 0.02f, 0f);
                plates[i].color = new Color(1, 1, 1, Mathf.Clamp01(k * 1.6f));
                plates[i].transform.localScale = new Vector3(0.9f + 0.15f * k, 0.55f, 1f);
            }

            // Obstacles
            biscuits.Begin(); ladles.Begin(); raisins.Begin(); berries.Begin(); whisks.Begin(); fishes.Begin();
            var obs = run.course.obstacles;
            for (int i = 0; i < obs.Count; i++)
            {
                var o = obs[i];
                if (o.Right < camLeft - 2f) continue;
                if (o.Left > camRight + 2f) break;
                if (o.broken) continue; // smashed by the sumo or in the Golden Rush
                switch (o.kind)
                {
                    case ObstacleKind.Biscuit:
                    {
                        var t = biscuits.Next();
                        t.position = new Vector3(o.x, T.biscuitBottom, 0f);
                        var crack = t.GetChild(2).gameObject;
                        if (crack.activeSelf != o.thin) crack.SetActive(o.thin);
                        break;
                    }
                    case ObstacleKind.Ladle:
                        ladles.Next().position = new Vector3(o.x, T.ladleBottom + 2.15f, 0f); break;
                    case ObstacleKind.Raisins:
                        raisins.Next().position = new Vector3(o.x, T.bowlBottomY + 0.6f, 0f); break;
                    case ObstacleKind.Strawberry:
                        var bt = berries.Next();
                        bt.position = new Vector3(o.x, T.strawberryY + 0.1f, 0f);
                        bt.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 2f + o.x) * 6f);
                        break;
                    case ObstacleKind.Fish:
                    {
                        float fy = o.FishY(run.time, T);
                        if (float.IsNaN(fy)) break; // hidden under the bowl
                        var ft = fishes.Next();
                        ft.position = new Vector3(o.x, fy, 0f);
                        float vy = o.FishVy(run.time, T);
                        ft.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vy, 3f) * Mathf.Rad2Deg);
                        // A splash where it leaves and enters the custard.
                        if (dt > 0f)
                        {
                            float before = o.FishY(run.time - dt, T);
                            if (!float.IsNaN(before) && (before - T.surfaceY) * (fy - T.surfaceY) < 0f)
                            {
                                Splash(o.x, T.surfaceY, 7, 4.5f, null, true);
                                custard.Poke(o.x, vy > 0f ? 1.4f : -1.4f, 0.6f);
                            }
                        }
                        break;
                    }
                    case ObstacleKind.Whisk:
                        var wt = whisks.Next();
                        wt.position = new Vector3(o.x, o.WhiskY(run.time, T), 0f);
                        wt.rotation = Quaternion.Euler(0, 0, Mathf.Sin(run.time * 9f + o.x) * 8f);
                        break;
                }
            }
            biscuits.End(); ladles.End(); raisins.End(); berries.End(); whisks.End(); fishes.End();

            // Cherries. Taken ones fly to her for a moment (far ones too, with the magnet).
            cherries.Begin(); goldens.Begin();
            var ch = run.course.cherries;
            for (int i = 0; i < ch.Count; i++)
            {
                var c = ch[i];
                if (c.x < camLeft - 1f) continue;
                if (c.x > camRight + 1f) break;
                var t = c.golden ? goldens.Next() : cherries.Next();
                if (c.golden && !c.taken) t.GetChild(0).localScale = Vector3.one * 2.8f * (1f + 0.15f * Mathf.Sin(Time.time * 7f));
                var home = new Vector3(c.x, c.y + Mathf.Sin(Time.time * 4f + c.x) * 0.07f, 0f);
                if (c.taken)
                {
                    float age = (run.time - c.takenAt) / 0.22f;
                    if (age >= 1f) { t.gameObject.SetActive(false); continue; }
                    t.position = Vector3.Lerp(home, new Vector3(x, visualY, 0f), age * age);
                    t.localScale = Vector3.one * (1f - 0.6f * age);
                }
                else { t.position = home; t.localScale = Vector3.one; }
            }
            cherries.End(); goldens.End();

            // Jellies: they wobble all the time, and a lot just after a bounce.
            boingT += dt;
            jellies.Begin();
            var jl = run.course.jellies;
            for (int i = 0; i < jl.Count; i++)
            {
                var j = jl[i];
                if (j.x < camLeft - 2f) continue;
                if (j.x > camRight + 2f) break;
                var jt = jellies.Next();
                float wob = 0.04f * Mathf.Sin(Time.time * 6f + j.x);
                if (j.used && boingT < 0.8f) wob += 0.3f * Mathf.Sin(boingT * 28f) * (1f - boingT / 0.8f);
                jt.localScale = new Vector3(1f + wob, 1f - wob, 1f);
                jt.position = new Vector3(j.x, T.surfaceY + custard.HeightAt(j.x) + 0.3f, 0f); // the jelly sits on the custard, only its base sunk in
            }
            jellies.End();

            // Air bubbles deep in the custard: they bob and shimmer.
            airBubbles.Begin();
            var ab = run.course.bubbles;
            for (int i = 0; i < ab.Count; i++)
            {
                var b = ab[i];
                if (b.x < camLeft - 2f) continue;
                if (b.x > camRight + 2f) break;
                if (b.taken) continue;
                var bt = airBubbles.Next();
                bt.position = new Vector3(b.x, b.y + Mathf.Sin(Time.time * 2.5f + b.x) * 0.15f, 0f);
                float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 5f + b.x);
                bt.localScale = new Vector3(pulse, 2f - pulse, 1f);
            }
            airBubbles.End();

            // Power-ups: a glowing badge that bobs.
            powers.Begin();
            var pu = run.course.powerUps;
            for (int i = 0; i < pu.Count; i++)
            {
                var u = pu[i];
                if (u.x < camLeft - 2f) continue;
                if (u.x > camRight + 2f) break;
                if (u.taken) continue;
                var t = powers.Next();
                t.position = new Vector3(u.x, u.y + Mathf.Sin(Time.time * 3f + u.x) * 0.12f, 0f);
                float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 6f);
                t.GetChild(0).localScale = Vector3.one * 2.4f * pulse;
                var icon = t.GetChild(1).GetComponent<SpriteRenderer>();
                var want = Art.Powers[(int)u.kind];
                if (icon.sprite != want) icon.sprite = want;
            }
            powers.End();

            // Shield bubble and magnet ring around her.
            bool sh = run.shield;
            if (shieldBubble.gameObject.activeSelf != sh) shieldBubble.gameObject.SetActive(sh);
            if (sh)
            {
                float w = Mathf.Sin(Time.time * 5f) * 0.06f;
                shieldBubble.transform.position = new Vector3(x + 0.05f, visualY, 0f);
                shieldBubble.transform.localScale = new Vector3(2.6f + w, 2.6f - w, 1f);
            }
            bool mg = run.magnetT > 0f;
            if (magnetRing.gameObject.activeSelf != mg) magnetRing.gameObject.SetActive(mg);
            if (mg)
            {
                float k = Mathf.Repeat(Time.time * 1.5f, 1f);
                magnetRing.transform.position = new Vector3(x, visualY, 0f);
                magnetRing.transform.localScale = Vector3.one * (1.5f + k * (T.magnetReach * 2f - 1.5f));
                float fade = run.magnetT < 1f ? (Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? 0.15f : 0.5f) : 0.5f;
                magnetRing.color = new Color(0.89f, 0.2f, 0.23f, fade * (1f - k));
            }

            // Flag where the best run ended.
            bool flag = bestX > 20f && bestX > camLeft - 2f && bestX < camRight + 2f;
            if (flagPole.gameObject.activeSelf != flag) { flagPole.gameObject.SetActive(flag); flagCloth.gameObject.SetActive(flag); }
            if (flag)
            {
                float fy = T.surfaceY + custard.HeightAt(bestX);
                flagPole.transform.position = new Vector3(bestX, fy + 1.5f, 0f);
                flagCloth.transform.position = new Vector3(bestX + 0.55f, fy + 2.75f, 0f);
                flagCloth.transform.localScale = new Vector3(1.1f * (0.92f + 0.08f * Mathf.Sin(Time.time * 7f)), 1.1f, 1f);
            }

            // Spoon: visible at the left edge when close, with a growing shadow.
            DrawSpoon(run.spoon.distance, x, camLeft);

            // Particles
            for (int i = 0; i < parts.Length; i++)
            {
                ref var q = ref parts[i];
                var view = partViews[i];
                if (q.life >= q.max) { if (view.gameObject.activeSelf) view.gameObject.SetActive(false); continue; }
                q.life += dt;
                if (q.gravity) q.v.y -= 14f * dt;
                q.p += q.v * dt;
                if (!view.gameObject.activeSelf) view.gameObject.SetActive(true);
                view.transform.position = q.p;
                float k = 1f - q.life / q.max;
                view.transform.localScale = Vector3.one * q.size * (0.5f + 0.5f * k);
                view.color = new Color(q.c.r, q.c.g, q.c.b, Mathf.Clamp01(k * 2f));
            }

            DrawHitAreas(run);
        }

        public void DrawSpoon(float distance, float x, float camLeft)
        {
            float tipX = x - Mathf.Max(distance, 0f) - 0.6f;
            spoon.transform.position = new Vector3(tipX + 0.5f, 1.6f, 0f); // bowl edge sits at tipX
            float near = Mathf.Clamp01(1f - distance / T.spoonStart);
            spoonShadow.transform.position = new Vector3(tipX + 0.2f, T.surfaceY - 0.1f, 0f);
            spoonShadow.transform.localScale = new Vector3(1.5f + near * 4f, 0.5f + near * 0.6f, 1f);
            spoonShadow.color = new Color(0.29f, 0.14f, 0.07f, 0.15f + near * 0.35f);
        }

        /// <summary>The funny moment after losing. k goes 0 to 1.</summary>
        public void DrawLoss(EndReason why, float k, float x, float y, float spoonDistance)
        {
            var tr = chicken.transform;
            if (shieldBubble.gameObject.activeSelf) shieldBubble.gameObject.SetActive(false);
            if (magnetRing.gameObject.activeSelf) magnetRing.gameObject.SetActive(false);
            if (rushGlow.gameObject.activeSelf) rushGlow.gameObject.SetActive(false);
            ShowAirBar(false);
            chicken.color = chickenTint;
            switch (why)
            {
                case EndReason.Air:
                    chicken.sprite = Art.ChickenRise;
                    tr.rotation = Quaternion.Euler(0, 0, 180f * Mathf.SmoothStep(0, 1, k));
                    tr.position = new Vector3(x, Mathf.Lerp(y, T.surfaceY - 0.3f, k), 0f);
                    break;
                case EndReason.Hit:
                    chicken.sprite = Art.ChickenStuck;
                    tr.rotation = Quaternion.Euler(0, 0, 540f * k);
                    tr.position = new Vector3(x - 2.5f * k, y + Mathf.Sin(k * Mathf.PI) * 2f, 0f);
                    break;
                case EndReason.Spoon:
                    chicken.sprite = Art.ChickenStuck;
                    float lift = Mathf.SmoothStep(0, 1, k) * 4f;
                    tr.position = new Vector3(x, y + lift, 0f);
                    tr.rotation = Quaternion.Euler(0, 0, -20f * k);
                    spoon.transform.position = new Vector3(Mathf.Lerp(x - 1f, x + 1.6f, Mathf.Clamp01(k * 3f)), 1.6f + (y - 0.6f) + lift, 0f);
                    break;
            }
        }

        void DrawHitAreas(RunSim run)
        {
            int used = 0;
            if (showHitAreas)
            {
                Circle(debugLines[used++], run.x, run.runner.y, T.hitRadius, 0f, 0f);
                var obs = run.course.obstacles;
                for (int i = 0; i < obs.Count && used < debugLines.Length; i++)
                {
                    var o = obs[i];
                    if (o.Right < run.x - 4f) continue;
                    if (o.Left > run.x + 14f) break;
                    float k = T.hitKindness;
                    switch (o.kind)
                    {
                        case ObstacleKind.Biscuit: Box(debugLines[used++], o.Left + k, o.Right - k, T.biscuitBottom + k, 6f); break;
                        case ObstacleKind.Ladle: Box(debugLines[used++], o.Left + k, o.Right - k, T.ladleBottom + k, 6f); break;
                        case ObstacleKind.Raisins: Box(debugLines[used++], o.Left + k, o.Right - k, T.bowlBottomY, T.raisinTop - k); break;
                        case ObstacleKind.Strawberry: Circle(debugLines[used++], o.x, T.strawberryY, T.strawberryRadius - k, 0f, 0f); break;
                        case ObstacleKind.Whisk: Circle(debugLines[used++], o.x, o.WhiskY(run.time, T), T.whiskRadius - k, 0f, 0f); break;
                        case ObstacleKind.Fish:
                        {
                            float fy = o.FishY(run.time, T);
                            if (!float.IsNaN(fy)) Circle(debugLines[used++], o.x, fy, T.fishRadius - k, 0f, 0f);
                            break;
                        }
                    }
                }
            }
            for (int i = 0; i < debugLines.Length; i++)
            {
                bool on = i < used;
                if (debugLines[i].gameObject.activeSelf != on) debugLines[i].gameObject.SetActive(on);
            }
        }

        static void Circle(LineRenderer lr, float cx, float cy, float rad, float a, float b)
        {
            lr.positionCount = 24;
            for (int i = 0; i < 24; i++)
            {
                float t = i / 24f * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(cx + Mathf.Cos(t) * rad, cy + Mathf.Sin(t) * rad, 0f));
            }
        }

        static void Box(LineRenderer lr, float x0, float x1, float y0, float y1)
        {
            lr.positionCount = 4;
            lr.SetPosition(0, new Vector3(x0, y0)); lr.SetPosition(1, new Vector3(x1, y0));
            lr.SetPosition(2, new Vector3(x1, y1)); lr.SetPosition(3, new Vector3(x0, y1));
        }
    }
}
