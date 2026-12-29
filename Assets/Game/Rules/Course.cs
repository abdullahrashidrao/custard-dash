using System.Collections.Generic;

namespace WobbleRun.Rules
{
    /// <summary>
    /// Builds a course from a seed, one obstacle at a time.
    /// Every new obstacle is checked by the robot. If the robot cannot pass it,
    /// the obstacle is chosen again (still from the same seed), so every course can be finished.
    /// </summary>
    public sealed class Course
    {
        public const float Dt = 1f / 60f;

        public readonly int seed;
        public readonly TuningData t;
        public readonly CharacterStats robotCharacter;
        public readonly List<Obstacle> obstacles = new List<Obstacle>(512);
        public readonly List<Cherry> cherries = new List<Cherry>(2048);
        public readonly List<PowerUp> powerUps = new List<PowerUp>(64);
        public readonly List<Wave> waves = new List<Wave>(16);
        public readonly List<Jelly> jellies = new List<Jelly>(16);
        public readonly List<AirBubble> bubbles = new List<AirBubble>(256);
        public readonly List<LetterToken> letters = new List<LetterToken>(128);

        // Stats for tests.
        public int rerolls;
        public int skips;
        public readonly int[] failsByKind = new int[Obstacle.KindCount];
        public readonly int[] failsByReason = new int[6];
        public int waveFails;
        public Robot.Fail lastWaveFail;
        public float lastWaveFailX;
        public int jellyFails;

        Rng rng;
        Rng powerRng; // its own stream, so power-ups never change which obstacles come
        Rng bubbleRng; // the same for air bubbles
        float nextJellyAt;
        int powerCountdown;
        int letterCountdown;
        float nextWaveAt;
        Robot.State snap;
        float lastRight;
        ObstacleKind lastKind;
        bool hasLast;
        readonly List<float> pathX = new List<float>(1024);
        readonly List<float> pathY = new List<float>(1024);
        readonly List<float> arcX = new List<float>(512);
        readonly List<float> arcY = new List<float>(512);
        readonly List<Cherry> sky = new List<Cherry>(64);

        public float BuiltUntil => lastRight;

        public Course(int seed, TuningData tuning) : this(seed, tuning, CharacterStats.Get(CharacterId.Chicken)) { }

        public Course(int seed, TuningData tuning, CharacterStats robotCharacter)
        {
            this.seed = seed;
            t = tuning;
            this.robotCharacter = robotCharacter;
            rng = new Rng(seed);
            powerRng = new Rng(seed ^ 0x5EED);
            bubbleRng = new Rng(seed ^ 0xB0BB1E);
            nextJellyAt = t.jellyFirst > 0f ? t.jellyFirst : float.MaxValue;
            letterCountdown = t.letterEvery;
            powerCountdown = powerRng.Range(t.powerEveryMin, t.powerEveryMax + 1);
            snap = Robot.State.Begin(t, robotCharacter);
            lastRight = 0f;
            nextWaveAt = t.waveFirst > 0f ? t.waveFirst : float.MaxValue;
        }

        public void EnsureUntil(float x)
        {
            int guard = 0;
            while (lastRight < x && guard++ < 64) AddNext();
        }

        void AddNext()
        {
            if (lastRight >= nextWaveAt)
            {
                nextWaveAt = t.waveEvery > 0f ? nextWaveAt + t.waveEvery : float.MaxValue;
                if (AddWave()) return;
            }
            if (lastRight >= nextJellyAt)
            {
                nextJellyAt = t.jellyEvery > 0f ? nextJellyAt + t.jellyEvery : float.MaxValue;
                if (AddJelly()) return;
            }
            float extraGap = 0f;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                ObstacleKind kind = PickKind(attempt);
                float left = PlaceLeft(kind, extraGap);
                var o = Obstacle.Make(kind, left, t);
                if (kind == ObstacleKind.Whisk) o.phase = rng.Range(0f, t.whiskPeriod);
                if (kind == ObstacleKind.Fish) o.phase = rng.Range(0f, t.fishJump + t.fishRest);
                if (kind == ObstacleKind.Biscuit && left > 100f && rng.NextFloat() < t.thinBiscuitChance) o.thin = true;

                var s = snap;
                pathX.Clear(); pathY.Clear();
                if (Robot.Pass(ref s, o, t, robotCharacter, pathX, pathY))
                {
                    obstacles.Add(o);
                    PlaceCherries(o);
                    PlacePowerUp(o);
                    PlaceLetter(o);
                    if (hasLast) PlaceBubble(lastRight, o);
                    snap = s;
                    lastRight = o.Right;
                    lastKind = kind;
                    hasLast = true;
                    return;
                }
                failsByKind[(int)kind]++;
                failsByReason[(int)s.fail]++;
                rerolls++;
                extraGap += 0.4f;
            }

            // Nothing fitted: leave an empty stretch of three seconds.
            skips++;
            // The robot state stays where it was: the next obstacle is played from there, as in a replay.
            lastRight += 3f * t.SpeedAt(lastRight);
            hasLast = false;
        }

        // Which obstacles can come, in the order they are introduced.
        static readonly ObstacleKind[] Introduced =
        {
            ObstacleKind.Biscuit, ObstacleKind.Strawberry, ObstacleKind.Ladle, ObstacleKind.Raisins,
            ObstacleKind.Fish, ObstacleKind.Whisk,
        };

        ObstacleKind PickKind(int attempt)
        {
            if (obstacles.Count == 0 && attempt == 0) return ObstacleKind.Biscuit; // the lesson: go under
            float d = lastRight;
            int n = d < t.ladleFrom ? 2 : (d < t.fishFrom ? 4 : (d < t.whiskFrom ? 5 : 6));
            var k = Introduced[rng.Range(0, n)];
            if (attempt >= 5) k = ObstacleKind.Strawberry; // easiest choice after many tries
            return k;
        }

        float PlaceLeft(ObstacleKind kind, float extraGap)
        {
            if (obstacles.Count == 0 && !hasLast && lastRight <= 0f) return t.firstObstacleAt + extraGap * t.startSpeed;
            float d = lastRight;
            float k = d / t.gapEndAt;
            if (k > 1f) k = 1f;
            float gap = t.gapStart + (t.gapEnd - t.gapStart) * k;
            if (hasLast)
            {
                bool lastUnder = lastKind == ObstacleKind.Biscuit || lastKind == ObstacleKind.Ladle;
                bool thisUnder = kind == ObstacleKind.Biscuit || kind == ObstacleKind.Ladle;
                if (lastUnder && thisUnder && gap < t.gapBothUnder) gap = t.gapBothUnder;
                bool lastMoves = lastKind == ObstacleKind.Whisk || lastKind == ObstacleKind.Fish;
                bool thisMoves = kind == ObstacleKind.Whisk || kind == ObstacleKind.Fish;
                if ((lastMoves || thisMoves) && gap < t.gapWhisk) gap = t.gapWhisk;
            }
            if (Zones.At(d, t) == Zone.Cold) gap /= t.coldGap;
            gap += extraGap;
            return lastRight + gap * t.SpeedAt(d);
        }

        /// <summary>
        /// A Cherry Wave: a stretch with no obstacles. The robot dives three times (the middle dive deeper)
        /// and cherries mark its path, with a golden cherry at the bottom of the deep dive.
        /// It uses no random numbers, so the obstacles after it are the same as without it, just later.
        /// </summary>
        bool AddWave()
        {
            var s = snap;
            float from = lastRight + t.waveLead * t.SpeedAt(lastRight);
            Robot.Cruise(ref s, from, t, robotCharacter);
            for (int k = 0; k < 160 && s.r.mode != RunnerMode.Top; k++) Robot.Cruise(ref s, s.x + 0.5f, t, robotCharacter);
            if (s.r.mode != RunnerMode.Top) { waveFails++; lastWaveFail = Robot.Fail.TooLong; lastWaveFailX = s.x; return false; }
            from = s.x;
            pathX.Clear(); pathY.Clear();
            if (!Robot.Dive(ref s, t, robotCharacter, pathX, pathY, out float goldX, out float goldY))
            {
                waveFails++; lastWaveFail = s.fail; lastWaveFailX = s.x;
                return false;
            }
            float to = s.x + 0.5f * t.SpeedAt(s.x);

            float step = t.waveCherryStep;
            float nextX = from;
            bool goldPlaced = false;
            for (int j = 0; j < pathX.Count; j++)
            {
                float px = pathX[j];
                if (!goldPlaced && px >= goldX)
                {
                    cherries.Add(new Cherry { x = goldX, y = goldY, golden = true });
                    goldPlaced = true;
                    nextX = goldX + step;
                }
                if (px < nextX) continue;
                if (!goldPlaced && goldX - px < step * 0.75f) continue;
                cherries.Add(new Cherry { x = px, y = pathY[j] });
                nextX = px + step;
            }
            waves.Add(new Wave { from = from, to = to, goldX = goldX, goldY = goldY });
            // The robot that checks the next obstacle starts from where it was, the same as a replay of the course.
            lastRight = to;
            hasLast = false;
            return true;
        }

        /// <summary>
        /// A Jelly Bounce: a jelly on the custard, then a stretch of sky with no obstacles, long enough
        /// for the longest flight (every flap used at the ceiling). Cherries mark the plain arc,
        /// more cherries and a golden one sit higher up for players who flap.
        /// Like a wave, it uses no random numbers and leaves the robot where it was.
        /// </summary>
        bool AddJelly()
        {
            var s = snap;
            Robot.Cruise(ref s, lastRight + t.jellyLead * t.SpeedAt(lastRight), t, robotCharacter);
            for (int k = 0; k < 160 && s.r.mode != RunnerMode.Top; k++) Robot.Cruise(ref s, s.x + 0.5f, t, robotCharacter);
            if (s.r.mode != RunnerMode.Top) { jellyFails++; return false; }
            float jx = s.x + t.jellyWidth;
            float speedMax = t.SpeedAt(jx + 60f);
            float to = jx + (t.MaxFlightTime + t.jellyAfter) * speedMax;

            // The plain arc, with no flaps.
            sky.Clear();
            arcX.Clear(); arcY.Clear();
            Fly(jx, 0, arcX, arcY, out float apexX, out float apexY);
            // A letter at the top of the plain arc: every bounce gets it.
            letters.Add(new LetterToken { x = apexX, y = apexY });
            float step = t.skyCherryStep;
            float nextX = jx + step;
            for (int j = 0; j < arcX.Count; j++)
            {
                if (arcX[j] < nextX || arcY[j] < t.topY + 0.5f) continue;
                if (System.Math.Abs(arcX[j] - apexX) < 1.2f) continue; // room for the letter
                sky.Add(new Cherry { x = arcX[j], y = arcY[j] });
                nextX = arcX[j] + step;
            }
            // The flapping path: a flap at the top of each arc. Cherries only where it is well above the plain arc.
            pathX.Clear(); pathY.Clear();
            Fly(jx, t.flapsMax, pathX, pathY, out float topX, out float topY);
            nextX = jx;
            for (int j = 0; j < pathX.Count; j++)
            {
                float px = pathX[j], py = pathY[j];
                if (px < nextX || System.Math.Abs(px - topX) < step) continue;
                if (py - ArcY(arcX, arcY, px) < 1.1f) continue;
                sky.Add(new Cherry { x = px, y = py });
                nextX = px + step;
            }
            sky.Add(new Cherry { x = topX, y = topY, golden = true });
            // Cherries are kept in order of x (the run looks at them from left to right). Small list, no garbage.
            for (int a = 1; a < sky.Count; a++)
            {
                var c = sky[a]; int b = a - 1;
                while (b >= 0 && sky[b].x > c.x) { sky[b + 1] = sky[b]; b--; }
                sky[b + 1] = c;
            }
            for (int a = 0; a < sky.Count; a++) cherries.Add(sky[a]);

            jellies.Add(new Jelly { from = jx - t.jellyWidth * 0.5f, to = to, x = jx });
            lastRight = to;
            hasLast = false;
            return true;
        }

        float ArcY(List<float> xs, List<float> ys, float x)
        {
            for (int j = 0; j < xs.Count; j++) if (xs[j] >= x) return ys[j];
            return t.topY;
        }

        /// <summary>Her flight from the jelly, flapping at the top of each arc "flaps" times. Highest point out.</summary>
        void Fly(float jx, int flaps, List<float> xs, List<float> ys, out float topX, out float topY)
        {
            var p = MoveParams.From(t, robotCharacter, Zones.At(jx, t));
            var r = Runner.Start(p);
            r.Bounce(p);
            float x = jx;
            topX = x; topY = r.y;
            bool down = false;
            int left = flaps;
            for (int i = 0; i < 60 * 10 && r.mode == RunnerMode.Fly; i++)
            {
                bool want = !down && left > 0 && r.vy <= 0f && r.flapsLeft > 0;
                if (want) left--;
                down = want;
                r.Step(want, Dt, p);
                x += t.SpeedAt(x) * Dt;
                if (r.y > topY + 1e-4f) { topY = r.y; topX = x; }
                xs.Add(x); ys.Add(r.y);
            }
        }

        /// <summary>Sometimes an air bubble deep in a long enough gap between two obstacles.</summary>
        void PlaceBubble(float prevRight, in Obstacle o)
        {
            if (prevRight < t.bubbleFrom) return;
            float gap = o.Left - prevRight - 2f * t.hitRadius;
            if (gap < t.bubbleMinGap) return;
            if (bubbleRng.NextFloat() >= t.bubbleChance) return;
            bubbles.Add(new AirBubble { x = (prevRight + o.Left) * 0.5f, y = t.bubbleY });
        }

        /// <summary>Every few obstacles a letter badge, on the robot's path in front of the obstacle.</summary>
        void PlaceLetter(in Obstacle o)
        {
            if (o.Left < t.letterFrom || t.letterEvery <= 0) return;
            if (--letterCountdown > 0) return;
            letterCountdown = t.letterEvery;
            float lx = o.Left - t.hitRadius - t.letterBefore;
            if (!PathY(lx, out float ly)) return;
            letters.Add(new LetterToken { x = lx, y = ly });
        }

        void PlacePowerUp(in Obstacle o)
        {
            if (o.Left < t.powerFrom) return;
            if (--powerCountdown > 0) return;
            powerCountdown = powerRng.Range(t.powerEveryMin, t.powerEveryMax + 1);
            float px = o.Left - t.hitRadius - t.powerBefore;
            if (!PathY(px, out float py)) return;
            var kind = (PowerKind)powerRng.Range(0, 3);
            powerUps.Add(new PowerUp { kind = kind, x = px, y = py });
        }

        /// <summary>Height of the robot's path at x, from the last Pass.</summary>
        bool PathY(float x, out float y)
        {
            y = 0f;
            for (int j = 0; j < pathX.Count; j++)
            {
                if (pathX[j] >= x) { y = pathY[j]; return j > 0 || pathX[j] - x < 0.3f; }
            }
            return false;
        }

        void PlaceCherries(in Obstacle o)
        {
            float r = t.hitRadius;
            float from = o.Left - r - 3f;
            float to = o.Right + r + 1.5f;
            const float step = 2.5f;
            int j = 0;
            for (float cx = from; cx <= to; cx += step)
            {
                while (j < pathX.Count - 1 && pathX[j + 1] < cx) j++;
                if (j >= pathX.Count) break;
                if (pathX[j] > cx) continue;
                cherries.Add(new Cherry { x = cx, y = pathY[j] });
            }
        }
    }

    /// <summary>
    /// A robot player. It sees only the next obstacle, uses the same movement rules as the player,
    /// and keeps a little space and time to spare.
    /// </summary>
    public static class Robot
    {
        public struct State
        {
            public Runner r;
            public float x, time;
            public bool down;
            public bool breathing;
            public Fail fail; // why Pass failed, for tests and tuning

            public static State Begin(TuningData t, CharacterStats c)
            {
                var p = MoveParams.From(t, c, Zone.Warm);
                return new State { r = Runner.Start(p) };
            }
        }

        enum Plan { Top, Deep }

        public enum Fail { None, Stuck, Air, Hit, NoAirAfter, TooLong }

        /// <summary>Plays from the state until she is past the obstacle. False if she would lose.</summary>
        public static bool Pass(ref State s, in Obstacle o, TuningData t, CharacterStats c, List<float> pathX, List<float> pathY)
        {
            float r = t.hitRadius + t.robotSpace;
            float exitX = o.Right + r;
            Plan plan = Plan.Top;
            float deepY = t.deepY;
            bool planned = false;
            int maxSteps = 60 * 60;
            float nextSample = s.x;

            for (int i = 0; i < maxSteps && s.x < exitX; i++)
            {
                var p = MoveParams.From(t, c, Zones.At(s.x, t));
                float speed = t.SpeedAt(s.x);
                float entryX = o.Left - r;
                float tEntry = (entryX - s.x) / speed - t.robotTime;

                if (!planned || o.kind == ObstacleKind.Strawberry || o.Moves)
                {
                    // Decide (and for some obstacles keep re-deciding until close) how to pass.
                    if (!planned || tEntry > 0.5f)
                    {
                        ChoosePlan(s, o, t, p, speed, r, tEntry, out plan, out deepY);
                    }
                    planned = true;
                }

                bool want = Decide(ref s, plan, deepY, tEntry, (exitX - entryX) / speed, p);
                var ev = s.r.Step(want, Course.Dt, p);
                s.down = want;
                s.x += speed * Course.Dt;
                s.time += Course.Dt;

                if ((ev & RunnerEvents.Stuck) != 0) { s.fail = Fail.Stuck; return false; }
                if (s.r.air < t.robotTime) { s.fail = Fail.Air; return false; }
                if (o.Clearance(s.x, s.r.y, r, s.time, t, 0f) < 0f) { s.fail = Fail.Hit; return false; }

                if (pathX != null && s.x >= nextSample)
                {
                    pathX.Add(s.x); pathY.Add(s.r.y);
                    nextSample = s.x + 0.25f;
                }
            }
            if (s.x < exitX) { s.fail = Fail.TooLong; return false; }
            // She must still have the air to swim back up after the obstacle.
            var pe = MoveParams.From(t, c, Zones.At(s.x, t));
            // The custard may turn cold on the way up, which makes rising slower.
            for (float ahead = 0f; ahead <= 2.5f; ahead += 0.5f)
            {
                var pn = MoveParams.From(t, c, Zones.At(s.x + ahead * t.SpeedAt(s.x), t));
                if (pn.riseSpeed < pe.riseSpeed) pe.riseSpeed = pn.riseSpeed;
            }
            if (s.r.y < pe.surfaceY)
            {
                // While the press turns into a hold she still sinks a little, and that has to be swum back too.
                float extraSink = s.r.pressActive && s.r.touchT >= pe.tapLimit ? 0f : pe.sinkSpeed * pe.tapLimit;
                float need = pe.tapLimit + (pe.surfaceY - s.r.y + extraSink) / pe.riseSpeed + t.robotTime + 0.15f;
                if (s.r.mode == RunnerMode.Stuck) need += s.r.stuckT;
                if (s.r.air < need) { s.fail = Fail.NoAirAfter; return false; }
            }
            return true;
        }

        /// <summary>
        /// Autopilot for the real game: should the finger be down this step?
        /// "breathing" carries over between calls.
        /// </summary>
        public static bool AutoDown(RunSim run, ref bool down, ref bool breathing)
        {
            var t = run.t;
            float r = t.hitRadius + t.robotSpace;
            Obstacle o = default; bool has = false;
            var obs = run.course.obstacles;
            for (int i = 0; i < obs.Count; i++) if (obs[i].Right + r > run.x) { o = obs[i]; has = true; break; }
            var s = new State { r = run.runner, x = run.x, time = run.time, down = down, breathing = breathing };
            var p = run.p;
            float speed = t.SpeedAt(run.x);
            bool want;
            if (!has) want = Decide(ref s, Plan.Top, t.deepY, 99f, 0f, p);
            else
            {
                float entryX = o.Left - r, exitX = o.Right + r;
                float tEntry = (entryX - run.x) / speed - t.robotTime;
                ChoosePlan(s, o, t, p, speed, r, tEntry, out var plan, out var deepY);
                want = Decide(ref s, plan, deepY, tEntry, (exitX - entryX) / speed, p);
            }
            down = want;
            breathing = s.breathing;
            return want;
        }

        /// <summary>
        /// Plays a Cherry Wave: she sinks, swims up and pops out, waveDips times; the middle dip goes deeper.
        /// lowX, lowY is the deepest point (normally the middle dip). False if she would get stuck or run short of air.
        /// </summary>
        public static bool Dive(ref State s, TuningData t, CharacterStats c, List<float> pathX, List<float> pathY, out float lowX, out float lowY)
        {
            int deepDip = t.waveDips / 2;
            int dip = 0;
            bool rising = false;
            float target = float.NaN;
            lowX = s.x; lowY = 99f;
            float nextSample = s.x;
            for (int i = 0; i < 60 * 60; i++)
            {
                var p = MoveParams.From(t, c, Zones.At(s.x, t));
                float speed = t.SpeedAt(s.x);
                bool want;
                if (s.r.mode == RunnerMode.Top)
                {
                    if (rising) { rising = false; dip++; target = float.NaN; }
                    if (dip >= t.waveDips) return true;
                    want = false; // let her sink once the stomp or hop ends
                }
                else if (s.r.mode == RunnerMode.Under)
                {
                    if (float.IsNaN(target)) target = DipDepth(s, t, c, p, speed, dip == deepDip ? t.waveDeepDepth : t.waveDepth);
                    if (!rising && s.r.y <= target) rising = true;
                    want = rising; // hold all the way up, so it is never a tap
                }
                else want = false;

                var ev = s.r.Step(want, Course.Dt, p);
                s.down = want;
                s.x += speed * Course.Dt;
                s.time += Course.Dt;
                if ((ev & RunnerEvents.Stuck) != 0) { s.fail = Fail.Stuck; return false; }
                if (s.r.air < t.robotTime + 0.3f) { s.fail = Fail.Air; return false; }
                if (s.r.y < lowY) { lowY = s.r.y; lowX = s.x; } // the golden cherry goes at the deepest point
                if (pathX != null && s.x >= nextSample)
                {
                    pathX.Add(s.x); pathY.Add(s.r.y);
                    nextSample = s.x + 0.25f;
                }
            }
            s.fail = Fail.TooLong;
            return false;
        }

        /// <summary>
        /// How deep a wave dip may go. Custard that turns cold on the way makes her slower,
        /// so the dip is made shallower when the air she has now would not be enough.
        /// </summary>
        static float DipDepth(in State s, TuningData t, CharacterStats c, in MoveParams p, float speed, float want)
        {
            float sink = p.sinkSpeed, rise = p.riseSpeed;
            for (float a = 0f; a <= 4f; a += 0.5f)
            {
                var pn = MoveParams.From(t, c, Zones.At(s.x + a * speed, t));
                if (pn.sinkSpeed < sink) sink = pn.sinkSpeed;
                if (pn.riseSpeed < rise) rise = pn.riseSpeed;
            }
            // Time under: sink to the depth, wait for the hold to count (still sinking), swim back up.
            float budget = s.r.air - p.tapLimit - t.robotTime - 0.5f - p.sinkSpeed * p.tapLimit / rise;
            float maxDepth = budget / (1f / sink + 1f / rise);
            float y = want;
            if (p.surfaceY - y > maxDepth) y = p.surfaceY - maxDepth;
            if (y < p.deepY + 0.05f) y = p.deepY + 0.05f;
            return y;
        }

        /// <summary>Stays on top until x.</summary>
        public static void Cruise(ref State s, float untilX, TuningData t, CharacterStats c)
        {
            for (int i = 0; i < 60 * 60 && s.x < untilX; i++)
            {
                var p = MoveParams.From(t, c, Zones.At(s.x, t));
                bool want = Decide(ref s, Plan.Top, t.deepY, 99f, 0f, p);
                s.r.Step(want, Course.Dt, p);
                s.down = want;
                s.x += t.SpeedAt(s.x) * Course.Dt;
                s.time += Course.Dt;
            }
        }

        static void ChoosePlan(in State s, in Obstacle o, TuningData t, in MoveParams p, float speed, float r, float tEntry,
            out Plan plan, out float deepY)
        {
            deepY = t.deepY;
            switch (o.kind)
            {
                case ObstacleKind.Biscuit:
                    plan = Plan.Deep; deepY = t.biscuitBottom - r; return;
                case ObstacleKind.Ladle:
                    plan = Plan.Deep; deepY = t.ladleBottom - r; return;
                case ObstacleKind.Raisins:
                    plan = Plan.Top; return;
                case ObstacleKind.Strawberry:
                    if (TopReachable(s, p, tEntry)) { plan = Plan.Top; return; }
                    plan = Plan.Deep; deepY = t.strawberryY - t.strawberryRadius - r; return;
                case ObstacleKind.Fish:
                {
                    // Fish: stay on top while it is down or hidden, or duck just under the custard while it leaps.
                    if (TopReachable(s, p, tEntry) && WhiskClear(s, o, t, speed, r, p.topY)) { plan = Plan.Top; return; }
                    float duck = p.surfaceY - t.fishDuck;
                    if (WhiskClear(s, o, t, speed, r, duck) && WhiskClear(s, o, t, speed, r, duck - 0.5f)) { plan = Plan.Deep; deepY = duck; return; }
                    plan = Plan.Deep; deepY = t.deepY;
                    return;
                }
                default:
                {
                    // Whisk: try both heights over the time she is next to it.
                    bool topOk = TopReachable(s, p, tEntry) && WhiskClear(s, o, t, speed, r, p.topY);
                    if (topOk) { plan = Plan.Top; return; }
                    plan = Plan.Deep; deepY = t.deepY;
                    return;
                }
            }
        }

        static bool WhiskClear(in State s, in Obstacle o, TuningData t, float speed, float r, float y)
        {
            float x0 = o.Left - r - t.robotTime * speed;
            float x1 = o.Right + r + t.robotTime * speed;
            if (x0 < s.x) x0 = s.x;
            for (float x = x0; x <= x1; x += speed * Course.Dt)
            {
                float time = s.time + (x - s.x) / speed;
                for (float dtm = -t.robotTime; dtm <= t.robotTime; dtm += t.robotTime)
                {
                    if (o.Clearance(x, y, r, time + dtm, t, 0f) < 0f) return false;
                }
            }
            return true;
        }

        static bool TopReachable(in State s, in MoveParams p, float tEntry)
        {
            if (s.r.mode == RunnerMode.Top) return true;
            float wait = s.r.mode == RunnerMode.Stuck ? s.r.stuckT : 0f;
            if (!(s.r.pressActive && s.r.touchT >= p.tapLimit)) wait += p.tapLimit;
            return wait + (p.topY - s.r.y) / p.riseSpeed <= tEntry;
        }

        static bool Decide(ref State s, Plan plan, float deepY, float tEntry, float passTime, in MoveParams p)
        {
            ref Runner r = ref s.r;
            float dt = Course.Dt;
            switch (r.mode)
            {
                case RunnerMode.Stuck:
                case RunnerMode.Fly: // the robot does not flap
                    return false;

                case RunnerMode.Top:
                {
                    s.breathing = false;
                    if (s.down) return false; // let go first, so the next touch is a new stomp
                    bool ending = r.hopT > 0f || r.stompT <= dt * 1.5f;
                    if (!ending) return false;
                    if (plan == Plan.Top) return true;
                    // Deep: only stomp again if there is still time to sink after it.
                    float sinkTime = (p.topY - deepY) / p.sinkSpeed;
                    return tEntry > p.stompTime + sinkTime + dt * 2f;
                }

                default: // Under
                {
                    if (plan == Plan.Top)
                    {
                        if (s.down && !r.pressActive) return false; // old press, let go
                        return true; // hold to swim up
                    }
                    // Deep: never let go of a fresh press, or it would be a tap and she would get stuck.
                    if (s.down && r.pressActive && r.touchT < p.tapLimit + dt) return true;
                    // Not enough air to wait down here until past the obstacle: swim up and breathe first.
                    if (!s.breathing)
                    {
                        float resurface = p.tapLimit + (p.surfaceY - p.deepY) / p.riseSpeed;
                        if (r.air < tEntry + passTime + resurface + 0.2f) s.breathing = true;
                    }
                    if (s.breathing)
                    {
                        // Air fills as soon as her head is out, so stop there and go back down.
                        if (r.y >= p.surfaceY && r.air >= p.airMax - 1e-4f) { s.breathing = false; return false; }
                        if (s.down && !r.pressActive) return false;
                        return true;
                    }
                    // Hover just under the depth she needs, instead of sinking to the bottom.
                    if (s.down && r.pressActive) return r.y < deepY - 0.15f;
                    if (r.y < deepY - 0.5f && deepY - 0.5f > p.deepY) return !s.down;
                    return false;
                }
            }
        }
    }
}
