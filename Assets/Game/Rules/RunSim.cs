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

        public RunnerEvents runnerEvents; // collected since ClearEvents
        public RunEvents runEvents;

        int firstObstacle;
        int firstCherry;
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

            var ev = runner.Step(down, dt, p);
            runnerEvents |= ev;

            if ((ev & RunnerEvents.Stuck) != 0) spoon.OnStuck(t);
            if ((ev & RunnerEvents.BackFromBottom) != 0) AddBonus(t.pointsBottom, x, p.surfaceY);
            if ((ev & RunnerEvents.LowAirSurface) != 0) AddBonus(t.pointsLowAir, x, p.surfaceY + 0.5f);

            x += t.SpeedAt(x) * dt;
            time += dt;
            course.EnsureUntil(x + 80f);

            if (spoon.Step(dt, t)) { End(EndReason.Spoon); return; }
            if ((ev & RunnerEvents.AirOut) != 0) { End(EndReason.Air); return; }

            CheckObstacles();
            if (over) return;
            CheckCherries();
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
                        if (minClearIndex == i && minClear >= 0f && minClear < t.nearMissDistance && !o.broken)
                        {
                            AddBonus(t.pointsNearMiss, x, runner.y + 1f);
                            runEvents |= RunEvents.NearMiss;
                        }
                        firstObstacle++;
                        minClear = 999f;
                        minClearIndex = -1;
                    }
                    continue;
                }
                if (o.broken) continue;
                float c = o.Clearance(x, runner.y, r, time, t, t.hitKindness);
                if (c < 0f)
                {
                    if (o.kind == ObstacleKind.Biscuit && o.thin && character.breaksThinBiscuits)
                    {
                        o.broken = true;
                        list[i] = o;
                        lastBrokenX = o.x;
                        runEvents |= RunEvents.BrokeBiscuit;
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
            float reach = t.hitRadius + 0.35f;
            for (int i = firstCherry; i < list.Count; i++)
            {
                var c = list[i];
                if (c.x > x + reach) break;
                if (c.x < x - reach)
                {
                    if (i == firstCherry) firstCherry++;
                    continue;
                }
                if (c.taken) continue;
                float dx = c.x - x, dy = c.y - runner.y;
                if (dx * dx + dy * dy <= reach * reach)
                {
                    c.taken = true;
                    list[i] = c;
                    cherriesTaken++;
                    bonusPoints += t.pointsCherry;
                    runEvents |= RunEvents.Cherry;
                }
            }
        }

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
