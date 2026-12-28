using System.Text;
using NUnit.Framework;
using WobbleRun.Rules;

namespace WobbleRun.Tests
{
    public class MovementTests
    {
        const float Dt = Course.Dt;
        TuningData t;
        MoveParams p;

        [SetUp]
        public void Setup()
        {
            t = new TuningData();
            p = MoveParams.From(t, CharacterStats.Get(CharacterId.Chicken), Zone.Warm);
        }

        Runner SunkTo(float y)
        {
            var r = Runner.Start(p);
            for (int i = 0; i < 600 && !(r.mode == RunnerMode.Under && r.y <= y); i++) r.Step(false, Dt, p);
            return r;
        }

        static RunnerEvents Run(ref Runner r, bool down, int steps, in MoveParams p)
        {
            var ev = RunnerEvents.None;
            for (int i = 0; i < steps; i++) ev |= r.Step(down, Dt, p);
            return ev;
        }

        [Test]
        public void StompKeepsHerOnTop()
        {
            var r = Runner.Start(p);
            Run(ref r, false, 30, p);
            Run(ref r, true, 1, p);
            Run(ref r, false, 30, p); // 0.5 s after a 0.6 s stomp
            Assert.AreEqual(RunnerMode.Top, r.mode);
            Assert.AreEqual(t.topY, r.y, 1e-4);
        }

        [Test]
        public void SheSinksAfterTheStompEnds_TopToBottomIn1_2s()
        {
            var r = Runner.Start(p);
            int steps = 0;
            while (r.mode == RunnerMode.Top) { r.Step(false, Dt, p); steps++; }
            Assert.AreEqual(0.6f, steps * Dt, 0.02f);
            steps = 0;
            while (r.y > t.deepY) { r.Step(false, Dt, p); steps++; }
            Assert.AreEqual(t.sinkTime, steps * Dt, 0.03f);
        }

        [Test]
        public void ShortTouchUnderIsATap_SheGetsStuck()
        {
            var r = SunkTo(-1.5f);
            Run(ref r, true, 8, p);   // 0.133 s
            var ev = Run(ref r, false, 1, p);
            Assert.IsTrue((ev & RunnerEvents.Stuck) != 0);
            Assert.AreEqual(RunnerMode.Stuck, r.mode);
        }

        [Test]
        public void TouchOf0_15sIsAHold_SheRises()
        {
            var r = SunkTo(-1.5f);
            float y0 = r.y;
            var ev = Run(ref r, true, 9, p);  // 0.15 s
            Assert.IsTrue((ev & RunnerEvents.StartRise) != 0);
            Run(ref r, true, 10, p);
            Run(ref r, false, 1, p);
            Assert.AreNotEqual(RunnerMode.Stuck, r.mode);
            Assert.Greater(r.y, y0 - 0.6f);
            Assert.IsFalse(r.rising);
        }

        [Test]
        public void RiseBottomToTopIn1_5s()
        {
            var r = SunkTo(t.deepY);
            Run(ref r, true, 9, p);
            int steps = 0;
            while (r.mode == RunnerMode.Under) { r.Step(true, Dt, p); steps++; }
            Assert.AreEqual(t.riseTime, steps * Dt, 0.03f);
        }

        [Test]
        public void TapNearSurfaceIsAStomp()
        {
            var r = SunkTo(t.topY - 0.2f);
            var ev = Run(ref r, true, 1, p);
            Assert.IsTrue((ev & RunnerEvents.Stomp) != 0);
            Run(ref r, false, 1, p);
            Assert.AreEqual(RunnerMode.Top, r.mode);
        }

        [Test]
        public void TouchWhileStuckDoesNothing()
        {
            var r = SunkTo(-1.5f);
            Run(ref r, true, 3, p);
            Run(ref r, false, 1, p);
            Assert.AreEqual(RunnerMode.Stuck, r.mode);
            float y = r.y;
            var ev = RunnerEvents.None;
            for (int i = 0; i < 9; i++) { ev |= Run(ref r, true, 2, p); ev |= Run(ref r, false, 2, p); } // 0.6 s of taps
            Assert.AreEqual(y, r.y, 1e-5);
            Assert.AreEqual(RunnerMode.Stuck, r.mode);
            Assert.IsTrue((ev & RunnerEvents.Stuck) == 0, "a touch while stuck must not make her stuck again");
            ev = Run(ref r, false, 10, p);
            Assert.IsTrue((ev & RunnerEvents.Unstuck) != 0);
            Assert.IsTrue((ev & RunnerEvents.Stuck) == 0);
        }

        [Test]
        public void StuckLasts0_7s()
        {
            var r = SunkTo(-1.5f);
            Run(ref r, true, 2, p);
            Run(ref r, false, 1, p);
            int steps = 0;
            while (r.mode == RunnerMode.Stuck) { r.Step(false, Dt, p); steps++; }
            Assert.AreEqual(t.stuckTime, steps * Dt, 0.02f);
        }

        [Test]
        public void HoldingToTheTopPopsOut_ThenSinksWithoutNewTap()
        {
            var r = SunkTo(-1f);
            var ev = Run(ref r, true, 120, p);
            Assert.IsTrue((ev & RunnerEvents.PopOut) != 0);
            // Keep holding: after the hop she sinks, and the old press does not make her rise.
            Run(ref r, true, 60, p);
            Assert.AreEqual(RunnerMode.Under, r.mode);
            Assert.Less(r.y, t.topY - 0.5f);
        }

        [Test]
        public void AirGoesDownUnderAndFillsAtSurface()
        {
            var r = SunkTo(-2f);
            Run(ref r, false, 60, p);
            Assert.Less(r.air, t.air - 0.9f);
            Run(ref r, true, 120, p);
            Assert.AreEqual(t.air, r.air, 1e-5);
        }

        [Test]
        public void AirRunsOut()
        {
            var r = SunkTo(-2f);
            var ev = Run(ref r, false, 60 * 4, p);
            Assert.IsTrue((ev & RunnerEvents.AirOut) != 0);
        }

        [Test]
        public void ColdCustardGivesMoreAir()
        {
            var c = MoveParams.From(t, CharacterStats.Get(CharacterId.Chicken), Zone.Cold);
            Assert.AreEqual(t.coldAir, c.airMax, 1e-4);
            Assert.Less(c.sinkSpeed, p.sinkSpeed);
            Assert.Less(c.riseSpeed, p.riseSpeed);
            var h = MoveParams.From(t, CharacterStats.Get(CharacterId.Chicken), Zone.Hot);
            Assert.AreEqual(p.sinkSpeed * t.hotSink, h.sinkSpeed, 1e-4);
        }

        [Test]
        public void SameTouchesGiveSameResult()
        {
            string a = Replay(12345), b = Replay(12345);
            Assert.AreEqual(a, b);
        }

        string Replay(int seed)
        {
            var rng = new Rng(seed);
            var r = Runner.Start(p);
            var sb = new StringBuilder();
            bool down = false;
            for (int i = 0; i < 2000; i++)
            {
                if (rng.NextFloat() < 0.08f) down = !down;
                var ev = r.Step(down, Dt, p);
                sb.Append((int)r.mode).Append(':').Append(r.y.ToString("R")).Append(':').Append((int)ev).Append(';');
            }
            return sb.ToString();
        }
    }

    public class ObstacleTests
    {
        TuningData t = new TuningData();
        const float R = 0.6f;

        float C(ObstacleKind k, float y, float time = 0f, float phase = 0f)
        {
            var o = Obstacle.Make(k, 10f, t);
            o.phase = phase;
            return o.Clearance(o.x, y, R, time, t, 0f);
        }

        [Test]
        public void BiscuitSafeBelowMinus2_2()
        {
            Assert.Greater(C(ObstacleKind.Biscuit, -2.25f), 0f);
            Assert.Less(C(ObstacleKind.Biscuit, -2.15f), 0f);
            Assert.Less(C(ObstacleKind.Biscuit, t.topY), 0f);
        }

        [Test]
        public void StrawberrySafeOnTopOrDeep()
        {
            Assert.Greater(C(ObstacleKind.Strawberry, t.topY), 0f);
            Assert.Greater(C(ObstacleKind.Strawberry, t.deepY), 0f);
            Assert.Less(C(ObstacleKind.Strawberry, -1.2f), 0f);
        }

        [Test]
        public void LadleSafeBelowMinus0_3()
        {
            Assert.Greater(C(ObstacleKind.Ladle, -0.35f), 0f);
            Assert.Less(C(ObstacleKind.Ladle, -0.25f), 0f);
        }

        [Test]
        public void RaisinsSafeAboveMinus2_3()
        {
            Assert.Greater(C(ObstacleKind.Raisins, -2.25f), 0f);
            Assert.Less(C(ObstacleKind.Raisins, -2.35f), 0f);
            Assert.Less(C(ObstacleKind.Raisins, t.deepY), 0f);
        }

        [Test]
        public void WhiskMovesFrom1ToMinus3In4s()
        {
            var o = Obstacle.Make(ObstacleKind.Whisk, 0f, t);
            Assert.AreEqual(1f, o.WhiskY(0f, t), 1e-4);
            Assert.AreEqual(-3f, o.WhiskY(2f, t), 1e-4);
            Assert.AreEqual(1f, o.WhiskY(4f, t), 1e-4);
        }

        [Test]
        public void KindnessMakesHitAreasSmaller()
        {
            var o = Obstacle.Make(ObstacleKind.Biscuit, 10f, t);
            Assert.Greater(o.Clearance(o.x, -2.18f, R, 0f, t, t.hitKindness), 0f);
        }
    }

    public class SpoonTests
    {
        [Test]
        public void SpoonFollowsTheRules()
        {
            var t = new TuningData();
            var s = Spoon.Start(t);
            Assert.AreEqual(8f, s.distance);
            s.OnStuck(t);
            Assert.AreEqual(5.5f, s.distance, 1e-4);
            for (int i = 0; i < 299; i++) s.Step(Course.Dt, t);
            Assert.AreEqual(5.5f, s.distance, 1e-4);
            for (int i = 0; i < 2; i++) s.Step(Course.Dt, t);
            Assert.AreEqual(6.5f, s.distance, 1e-4);
            for (int i = 0; i < 60 * 30; i++) s.Step(Course.Dt, t);
            Assert.AreEqual(8f, s.distance, 1e-4, "never further than 8 m");
            s.OnStuck(t); s.OnStuck(t); s.OnStuck(t);
            Assert.IsFalse(s.Step(Course.Dt, t));
            s.OnStuck(t);
            Assert.IsTrue(s.Step(Course.Dt, t), "at 0 m it scoops her up");
        }
    }

    public class ZoneTests
    {
        [Test]
        public void ZonesFollowTheTable()
        {
            var t = new TuningData();
            Assert.AreEqual(Zone.Warm, Zones.At(50f, t));
            Assert.AreEqual(Zone.Warm, Zones.At(199f, t));
            Assert.AreEqual(Zone.Hot, Zones.At(250f, t));
            Assert.AreEqual(Zone.Hot, Zones.At(399f, t));
            Assert.AreEqual(Zone.Cold, Zones.At(500f, t));
            Assert.AreEqual(Zone.Hot, Zones.At(610f, t));
            Assert.AreEqual(Zone.Cold, Zones.At(650f, t));
            Assert.AreEqual(Zone.Hot, Zones.At(690f, t));
        }

        [Test]
        public void DailySeedIsTheDate()
        {
            Assert.AreEqual(20261228, DailySeed.ForDate(2026, 12, 28));
        }
    }
}
