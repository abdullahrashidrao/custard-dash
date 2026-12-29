using NUnit.Framework;
using WobbleRun.Rules;

namespace WobbleRun.Tests
{
    public class PowerUpTests
    {
        static RunSim NewRun(int seed = 1) => new RunSim(seed, new TuningData(), CharacterStats.Get(CharacterId.Chicken));

        /// <summary>Keeps her running on hard custard, so she runs straight into anything tall.</summary>
        static void StepOnTop(RunSim run) { run.runner.stompT = 1f; run.Step(false); }

        [Test]
        public void SameSeedGivesSamePowerUps()
        {
            var t = new TuningData();
            var a = new Course(4242, t); a.EnsureUntil(1500f);
            var b = new Course(4242, t); b.EnsureUntil(1500f);
            Assert.Greater(a.powerUps.Count, 0);
            Assert.AreEqual(a.powerUps.Count, b.powerUps.Count);
            for (int i = 0; i < a.powerUps.Count; i++)
            {
                Assert.AreEqual(a.powerUps[i].kind, b.powerUps[i].kind);
                Assert.AreEqual(a.powerUps[i].x, b.powerUps[i].x);
                Assert.AreEqual(a.powerUps[i].y, b.powerUps[i].y);
            }
        }

        [Test]
        public void PowerUpsDoNotChangeTheObstacles()
        {
            var t = new TuningData();
            var none = t.Clone(); none.powerFrom = 1e9f;
            for (int seed = 0; seed < 20; seed++)
            {
                var a = new Course(seed, t); a.EnsureUntil(1000f);
                var b = new Course(seed, none); b.EnsureUntil(1000f);
                Assert.AreEqual(0, b.powerUps.Count);
                Assert.AreEqual(a.obstacles.Count, b.obstacles.Count);
                for (int i = 0; i < a.obstacles.Count; i++)
                {
                    Assert.AreEqual(a.obstacles[i].kind, b.obstacles[i].kind);
                    Assert.AreEqual(a.obstacles[i].x, b.obstacles[i].x);
                }
            }
        }

        [Test]
        public void PowerUpsAreRareSafeAndOfEveryKind()
        {
            var t = new TuningData();
            int obstacles = 0, powers = 0;
            var kinds = new int[3];
            for (int seed = 0; seed < 100; seed++)
            {
                var c = new Course(seed, t);
                c.EnsureUntil(2000f); // long courses, so the leftover at the end hardly counts
                foreach (var o in c.obstacles) if (o.Left >= t.powerFrom) obstacles++;
                foreach (var u in c.powerUps)
                {
                    powers++;
                    kinds[(int)u.kind]++;
                    Assert.GreaterOrEqual(u.x, t.powerFrom - t.hitRadius - t.powerBefore - 0.01f);
                    Assert.LessOrEqual(u.y, t.topY + 0.5f);
                    Assert.GreaterOrEqual(u.y, t.deepY - 0.01f);
                    // Never inside something that does not move.
                    foreach (var o in c.obstacles)
                        if (o.kind != ObstacleKind.Whisk)
                            Assert.Greater(o.Clearance(u.x, u.y, 0f, 0f, t, 0f), 0f, "power-up inside " + o.kind);
                }
            }
            float per = obstacles / (float)powers;
            Assert.That(per, Is.InRange(5f, 11f), "obstacles per power-up");
            for (int k = 0; k < 3; k++) Assert.Greater(kinds[k], powers / 6, "kind " + k);
        }

        [Test]
        public void ShieldSavesHerFromOneHit()
        {
            var run = NewRun();
            while (!run.over && run.x < 33f) StepOnTop(run);
            Assert.IsTrue(run.over, "without a shield she hits the first biscuit");
            Assert.AreEqual(EndReason.Hit, run.reason);

            run = NewRun();
            run.Take(PowerKind.Shield);
            Assert.IsTrue(run.shield);
            bool popped = false;
            while (!run.over && run.x < 33f)
            {
                StepOnTop(run);
                if ((run.runEvents & RunEvents.ShieldPop) != 0) popped = true;
                run.ClearEvents();
            }
            Assert.IsFalse(run.over);
            Assert.IsTrue(popped);
            Assert.IsFalse(run.shield, "the shield is used up");
            Assert.IsTrue(run.course.obstacles[0].shielded);
            Assert.AreEqual(0, run.nearMisses, "a shielded obstacle is no near miss");
        }

        [Test]
        public void AirBottleKeepsAirFull()
        {
            var run = NewRun();
            while (!run.over && run.time < 4.5f) run.Step(false);
            Assert.IsTrue(run.over, "without the bottle she runs out of air");
            Assert.AreEqual(EndReason.Air, run.reason);

            run = NewRun();
            run.Take(PowerKind.AirBottle);
            while (!run.over && run.time < 3.9f) run.Step(false);
            Assert.IsFalse(run.over);
            Assert.Less(run.runner.y, run.t.surfaceY, "she is under the custard");
            Assert.AreEqual(run.p.airMax, run.runner.air, 0.05f);
            // Afterwards the air goes down again.
            while (!run.over && run.time < 5f) run.Step(false);
            Assert.Less(run.runner.air, run.p.airMax - 0.5f);
        }

        [Test]
        public void MagnetPullsInFarCherries()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                bool magnet = pass == 1;
                var run = NewRun();
                run.course.cherries.Insert(0, new Cherry { x = 3f, y = run.runner.y + 2.5f });
                if (magnet) run.Take(PowerKind.Magnet);
                while (!run.over && run.x < 6f) StepOnTop(run);
                Assert.AreEqual(magnet, run.course.cherries[0].taken, magnet ? "with magnet" : "without magnet");
                Assert.AreEqual(magnet ? 1 : 0, run.cherriesTaken);
            }
        }

        [Test]
        public void MagnetAndBottleRunOut()
        {
            var t = new TuningData { magnetTime = 1f, airBottleTime = 1f };
            var run = new RunSim(1, t, CharacterStats.Get(CharacterId.Chicken));
            run.Take(PowerKind.Magnet);
            run.Take(PowerKind.AirBottle);
            Assert.AreEqual(2, run.powerUpsTaken);
            while (!run.over && run.time < 1.2f) StepOnTop(run);
            Assert.IsFalse(run.over);
            Assert.AreEqual(0f, run.magnetT);
            Assert.AreEqual(0f, run.airBottleT);
        }
    }

    public class ComboTests
    {
        [Test]
        public void NearMissesInARowMultiply()
        {
            var run = new RunSim(1, new TuningData(), CharacterStats.Get(CharacterId.Chicken));
            run.OnPassed(true, false);
            run.OnPassed(true, false);
            run.OnPassed(true, false);
            Assert.AreEqual(3, run.combo);
            Assert.AreEqual(10 + 20 + 30, run.bonusPoints);
            run.OnPassed(true, true); // smashed or shielded: no change
            Assert.AreEqual(3, run.combo);
            run.OnPassed(false, false);
            Assert.AreEqual(0, run.combo);
            Assert.AreEqual(3, run.bestCombo);
            Assert.AreEqual(3, run.nearMisses);
        }

        [Test]
        public void ComboStopsGrowingAtMax()
        {
            var run = new RunSim(1, new TuningData(), CharacterStats.Get(CharacterId.Chicken));
            for (int i = 0; i < 7; i++) run.OnPassed(true, false);
            Assert.AreEqual(10 * (1 + 2 + 3 + 4 + 5 + 5 + 5), run.bonusPoints);
            Assert.AreEqual(5, run.ComboMul);
        }
    }

    public class BowlTests
    {
        [Test]
        public void FlavourChangesEvery1000m()
        {
            var t = new TuningData();
            Assert.AreEqual(Flavour.Custard, Flavours.At(0f, t));
            Assert.AreEqual(Flavour.Custard, Flavours.At(999.9f, t));
            Assert.AreEqual(Flavour.Chocolate, Flavours.At(1000f, t));
            Assert.AreEqual(Flavour.Jelly, Flavours.At(2000f, t));
            Assert.AreEqual(Flavour.Custard, Flavours.At(3000f, t));
        }

        [Test]
        public void RunTellsWhenTheBowlChanges()
        {
            var run = new RunSim(3, new TuningData(), CharacterStats.Get(CharacterId.Chicken));
            run.x = 999.99f;
            run.runner.stompT = 1f;
            run.Step(false);
            Assert.AreEqual(Flavour.Chocolate, run.flavour);
            Assert.IsTrue((run.runEvents & RunEvents.FlavourChanged) != 0);
        }
    }

    public class MissionTests
    {
        [Test]
        public void FirstMissionsAreEasy()
        {
            var t = new TuningData();
            var a = Missions.Make(0, t);
            Assert.AreEqual(MissionKind.Distance, a.kind); Assert.AreEqual(150, a.target);
            var b = Missions.Make(1, t);
            Assert.AreEqual(MissionKind.Cherries, b.kind); Assert.AreEqual(15, b.target);
            var c = Missions.Make(2, t);
            Assert.AreEqual(MissionKind.NearMisses, c.kind); Assert.AreEqual(2, c.target);
        }

        [Test]
        public void MissionsGetHarderButStayFair()
        {
            var t = new TuningData();
            var last = new int[11];
            for (int n = 0; n < 300; n++)
            {
                var m = Missions.Make(n, t);
                Assert.AreEqual(m.target, Missions.Make(n, t).target, "same number, same mission");
                Assert.GreaterOrEqual(m.target, last[(int)m.kind]);
                last[(int)m.kind] = m.target;
                Assert.That(m.reward, Is.InRange(25, 75));
                if (m.kind == MissionKind.Combo) Assert.LessOrEqual(m.target, t.comboMax);
                if (m.kind == MissionKind.Distance) Assert.LessOrEqual(m.target, 3000);
            }
        }

        [Test]
        public void ProgressReadsTheRun()
        {
            var t = new TuningData();
            var run = new RunSim(1, t, CharacterStats.Get(CharacterId.Chicken));
            var m = Missions.Make(0, t);
            Assert.IsFalse(Missions.Done(m, run));
            run.x = 150.5f;
            Assert.IsTrue(Missions.Done(m, run));
            run.Take(PowerKind.Magnet);
            Assert.AreEqual(1, Missions.Progress(MissionKind.PowerUps, run));
            run.OnPassed(true, false); run.OnPassed(true, false);
            Assert.AreEqual(2, Missions.Progress(MissionKind.Combo, run));
            Assert.AreEqual(2, Missions.Progress(MissionKind.NearMisses, run));
        }
    }

    public class LevelTests
    {
        [Test]
        public void LevelsFromScore()
        {
            var t = new TuningData();
            Assert.AreEqual(1, Levels.From(0, t, out int into, out int need)); Assert.AreEqual(0, into); Assert.AreEqual(400, need);
            Assert.AreEqual(2, Levels.From(400, t, out into, out need)); Assert.AreEqual(0, into); Assert.AreEqual(600, need);
            Assert.AreEqual(2, Levels.From(999, t, out into, out need)); Assert.AreEqual(599, into);
            Assert.AreEqual(3, Levels.From(1000, t, out into, out need));
            Assert.AreEqual(30, Levels.Reward(2, t));
            Assert.AreEqual(80, Levels.Reward(40, t));
        }
    }
}
