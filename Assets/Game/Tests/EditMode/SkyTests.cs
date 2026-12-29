using NUnit.Framework;
using WobbleRun.Rules;

namespace WobbleRun.Tests
{
    public class JellyTests
    {
        static MoveParams P(TuningData t) => MoveParams.From(t, CharacterStats.Get(CharacterId.Chicken), Zone.Warm);

        [Test]
        public void JellyThrowsHerUpAndSheLandsOnTop()
        {
            var t = new TuningData();
            var p = P(t);
            var r = Runner.Start(p);
            Assert.IsTrue(r.Bounce(p));
            Assert.AreEqual(RunnerMode.Fly, r.mode);
            var all = RunnerEvents.None;
            int steps = 0;
            while (r.mode == RunnerMode.Fly && steps < 600) { all |= r.Step(false, Course.Dt, p); steps++; Assert.AreEqual(p.airMax, r.air, 1e-4f, "air stays full in the sky"); }
            Assert.AreEqual(RunnerMode.Top, r.mode);
            Assert.AreEqual(p.topY, r.y, 1e-4f);
            Assert.IsTrue((all & RunnerEvents.Land) != 0 && (all & RunnerEvents.Stomp) != 0, "landing hardens the custard");
            Assert.AreEqual(2f * t.bounceSpeed / t.skyGravity, steps * Course.Dt, 0.05f);
        }

        [Test]
        public void JellyOnlyWorksOnTop()
        {
            var t = new TuningData();
            var p = P(t);
            var r = Runner.Start(p);
            r.mode = RunnerMode.Under; r.y = -1f;
            Assert.IsFalse(r.Bounce(p));
            Assert.AreEqual(RunnerMode.Under, r.mode);
        }

        [Test]
        public void FlapsAreLimitedAndNeverPassTheCeiling()
        {
            var t = new TuningData();
            var p = P(t);
            var rng = new Rng(7);
            for (int trial = 0; trial < 300; trial++)
            {
                var r = Runner.Start(p);
                r.Bounce(p);
                int flaps = 0, steps = 0;
                while (r.mode == RunnerMode.Fly && steps < 1200)
                {
                    bool down = rng.NextFloat() < 0.3f;
                    var ev = r.Step(down, Course.Dt, p);
                    if ((ev & RunnerEvents.Flap) != 0) flaps++;
                    Assert.LessOrEqual(r.y, t.skyCeiling + 1e-4f);
                    steps++;
                }
                Assert.AreEqual(RunnerMode.Top, r.mode, "she always comes down");
                Assert.LessOrEqual(flaps, t.flapsMax);
                Assert.LessOrEqual(steps * Course.Dt, t.MaxFlightTime + 0.02f, "no flight is longer than the course allows for");
            }
        }

        [Test]
        public void JelliesComeOftenWithNoObstaclesInTheSky()
        {
            var t = new TuningData();
            for (int seed = 1; seed <= 200; seed++)
            {
                var c = new Course(seed * 37, t);
                c.EnsureUntil(1200f);
                Assert.AreEqual(0, c.jellyFails, $"course {c.seed}");
                Assert.GreaterOrEqual(c.jellies.Count, 4, $"course {c.seed}");
                Assert.AreEqual(0, c.waveFails, $"course {c.seed}: a wave went missing");
                Assert.GreaterOrEqual(c.waves.Count, 4, $"course {c.seed}: a wave went missing");
                foreach (var j in c.jellies)
                {
                    foreach (var o in c.obstacles)
                        Assert.IsTrue(o.Right + t.hitRadius < j.from || o.Left - t.hitRadius > j.to, $"course {c.seed}: obstacle at {o.x:F0} inside the jelly at {j.x:F0}");
                    int golden = 0, plain = 0;
                    foreach (var ch in c.cherries)
                    {
                        if (ch.x < j.from || ch.x > j.to) continue;
                        if (ch.golden) { golden++; Assert.AreEqual(t.skyCeiling, ch.y, 0.05f, "the golden cherry is at the top"); }
                        else plain++;
                    }
                    Assert.AreEqual(1, golden, $"course {c.seed} jelly {j.x:F0}");
                    Assert.GreaterOrEqual(plain, 3, $"course {c.seed} jelly {j.x:F0}");
                }
                for (int i = 1; i < c.cherries.Count; i++) Assert.LessOrEqual(c.cherries[i - 1].x, c.cherries[i].x, "cherries must stay in order");
            }
        }

        [Test]
        public void EveryCharacterKeepsAllJellies()
        {
            var t = new TuningData();
            for (int id = 0; id < CharacterStats.Count; id++)
                for (int seed = 1; seed <= 40; seed++)
                {
                    var c = new Course(seed * 61, t, CharacterStats.Get((CharacterId)id));
                    c.EnsureUntil(1200f);
                    Assert.AreEqual(0, c.jellyFails, $"{(CharacterId)id} course {c.seed}");
                    Assert.GreaterOrEqual(c.jellies.Count, 4, $"{(CharacterId)id} course {c.seed}");
                }
        }

        [Test]
        public void FlappingAnyWayStillLandsBeforeTheNextObstacle()
        {
            var t = new TuningData();
            int bounced = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var run = new RunSim(seed * 13, t, CharacterStats.Get(CharacterId.Chicken));
                var rng = new Rng(seed);
                bool down = false, breathing = false;
                int lastBounces = 0;
                float flyingSince = -1f;
                for (int i = 0; i < 60 * 120 && !run.over && run.x < 700f; i++)
                {
                    bool want;
                    if (run.runner.mode == RunnerMode.Fly) { want = rng.NextFloat() < 0.25f; down = want; }
                    else want = Robot.AutoDown(run, ref down, ref breathing);
                    run.Step(want);
                    if (run.bounces != lastBounces) { lastBounces = run.bounces; bounced++; flyingSince = run.x; }
                    if (flyingSince >= 0f && run.runner.mode != RunnerMode.Fly) flyingSince = -1f;
                    if (flyingSince >= 0f)
                    {
                        // Still flying: she must be inside the jelly's stretch.
                        bool inside = false;
                        foreach (var j in run.course.jellies) if (run.x >= j.from && run.x <= j.to) inside = true;
                        Assert.IsTrue(inside, $"course {run.course.seed}: still flying at {run.x:F0} m, past the jelly's stretch");
                    }
                }
            }
            Assert.Greater(bounced, 60, "the robot should bounce on most jellies");
        }

        [Test]
        public void JellyGivesPointsAndCountsForMissions()
        {
            var t = new TuningData();
            var run = new RunSim(5, t, CharacterStats.Get(CharacterId.Chicken));
            run.course.EnsureUntil(300f);
            var j = run.course.jellies[0];
            run.x = j.x - 0.5f;
            run.runner.mode = RunnerMode.Top; run.runner.y = t.topY; run.runner.stompT = 1f;
            int before = run.bonusPoints;
            run.Step(false);
            Assert.AreEqual(RunnerMode.Fly, run.runner.mode);
            Assert.AreEqual(1, run.bounces);
            Assert.AreEqual(t.pointsBounce, run.bonusPoints - before);
            Assert.IsTrue((run.runEvents & RunEvents.Bounce) != 0);
            Assert.AreEqual(1, Missions.Progress(MissionKind.Bounces, run));
            for (int i = 0; i < 30; i++) run.Step(false);
            Assert.AreEqual(1, run.bounces, "each jelly works once");
        }
    }

    public class BubbleTests
    {
        [Test]
        public void BubblesSitDeepInLongGaps()
        {
            var t = new TuningData();
            int total = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                var c = new Course(seed * 29, t);
                c.EnsureUntil(1000f);
                total += c.bubbles.Count;
                foreach (var b in c.bubbles)
                {
                    Assert.AreEqual(t.bubbleY, b.y, 1e-4f);
                    Assert.GreaterOrEqual(b.x, t.bubbleFrom);
                    foreach (var o in c.obstacles)
                        Assert.Greater(System.Math.Abs(b.x - o.x) - o.halfWidth, t.bubbleMinGap * 0.5f - 0.01f, $"course {c.seed}: bubble at {b.x:F0} too near an obstacle");
                }
            }
            Assert.Greater(total, 100 * 3, "a few bubbles in every course");
        }

        [Test]
        public void TouchingABubbleGivesAirAndPoints()
        {
            var t = new TuningData();
            var run = new RunSim(3, t, CharacterStats.Get(CharacterId.Chicken));
            run.course.EnsureUntil(400f);
            Assert.Greater(run.course.bubbles.Count, 0);
            var b = run.course.bubbles[0];
            run.x = b.x - 0.3f;
            run.runner.mode = RunnerMode.Under; run.runner.y = b.y; run.runner.air = 0.8f;
            int before = run.bonusPoints;
            run.Step(false);
            Assert.AreEqual(1, run.bubblesTaken);
            Assert.AreEqual(0.8f - Course.Dt + t.bubbleAir, run.runner.air, 0.02f);
            Assert.AreEqual(t.pointsBubble, run.bonusPoints - before);
            Assert.IsTrue((run.runEvents & RunEvents.Bubble) != 0);
            Assert.AreEqual(1, Missions.Progress(MissionKind.Bubbles, run));
            run.Step(false);
            Assert.AreEqual(1, run.bubblesTaken, "a bubble pops once");
        }

        [Test]
        public void BubbleAirNeverGoesOverFull()
        {
            var t = new TuningData();
            var run = new RunSim(3, t, CharacterStats.Get(CharacterId.Chicken));
            run.course.EnsureUntil(400f);
            var b = run.course.bubbles[0];
            run.x = b.x - 0.3f;
            run.runner.mode = RunnerMode.Under; run.runner.y = b.y; run.runner.air = run.p.airMax - 0.2f;
            run.Step(false);
            Assert.LessOrEqual(run.runner.air, run.p.airMax + 1e-4f);
        }
    }
}
