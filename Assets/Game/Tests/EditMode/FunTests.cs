using NUnit.Framework;
using WobbleRun.Rules;

namespace WobbleRun.Tests
{
    public class RushTests
    {
        static RunSim NewRun(int seed = 1) => new RunSim(seed, new TuningData(), CharacterStats.Get(CharacterId.Chicken));

        /// <summary>Keeps her running on hard custard, so she runs straight into anything tall.</summary>
        static void StepOnTop(RunSim run) { run.runner.stompT = 1f; run.Step(false); }

        [Test]
        public void CherriesAndNearMissesFillTheBar()
        {
            var run = NewRun();
            var t = run.t;
            run.AddRush(t.rushNeed - 1);
            Assert.AreEqual(0f, run.rushT);
            Assert.AreEqual((t.rushNeed - 1) / (float)t.rushNeed, run.RushFill, 1e-4f);
            run.OnPassed(true, false); // a near miss tops it up
            Assert.AreEqual(t.rushTime, run.rushT, 1e-4f);
            Assert.AreEqual(0, run.rushMeter);
            Assert.AreEqual(1, run.rushes);
            Assert.IsTrue((run.runEvents & RunEvents.Rush) != 0);
            run.AddRush(100); // nothing fills during the rush
            Assert.AreEqual(0, run.rushMeter);
        }

        [Test]
        public void RushSmashesWhatSheHits()
        {
            var run = NewRun();
            run.StartRush();
            int before = run.bonusPoints;
            // The first obstacle is a biscuit wall at 30 m. Running on top she would hit it.
            for (int i = 0; i < 60 * 5 && run.x < 34f; i++) StepOnTop(run);
            Assert.IsFalse(run.over, "the rush should smash the biscuit");
            Assert.IsTrue(run.course.obstacles[0].broken);
            Assert.AreEqual(1, run.smashed);
            Assert.GreaterOrEqual(run.bonusPoints - before, run.t.pointsSmash);
        }

        [Test]
        public void AirStaysFullDuringTheRush()
        {
            var run = NewRun();
            run.StartRush();
            // Let her sink and stay down for 4 s: longer than her air would last.
            for (int i = 0; i < 60 * 4; i++) run.Step(false);
            Assert.IsFalse(run.over);
            Assert.AreEqual(RunnerMode.Under, run.runner.mode);
            Assert.Greater(run.runner.air, run.p.airMax - 0.05f);
        }

        [Test]
        public void AfterTheRushAShortGraceThenHitsCountAgain()
        {
            var run = NewRun();
            run.StartRush();
            run.rushT = 0.05f;
            bool ended = false;
            for (int i = 0; i < 10; i++) { StepOnTop(run); if ((run.runEvents & RunEvents.RushEnded) != 0) ended = true; run.ClearEvents(); }
            Assert.IsTrue(ended);
            Assert.AreEqual(0f, run.rushT);
            Assert.Greater(run.shieldGraceT, 0.5f);
            for (int i = 0; i < 60 * 6 && !run.over; i++) StepOnTop(run);
            Assert.IsTrue(run.over);
            Assert.AreEqual(EndReason.Hit, run.reason);
        }

        [Test]
        public void RushPushesTheSpoonBack()
        {
            var run = NewRun();
            run.spoon.distance = 1.5f;
            run.StartRush();
            Assert.AreEqual(run.t.spoonStart, run.spoon.distance);
        }

        [Test]
        public void GoldenCherryIsWorthALot()
        {
            var run = NewRun();
            var t = run.t;
            run.course.cherries.Insert(0, new Cherry { x = 0.5f, y = run.runner.y, golden = true });
            for (int i = 0; i < 10; i++) StepOnTop(run);
            Assert.AreEqual(t.goldenCherries, run.cherriesTaken);
            Assert.AreEqual(1, run.goldenTaken);
            Assert.AreEqual(t.rushPerGolden, run.rushMeter);
            Assert.GreaterOrEqual(run.bonusPoints, t.pointsGolden);
            Assert.IsTrue((run.runEvents & RunEvents.Golden) != 0);
        }
    }

    public class WaveTests
    {
        [Test]
        public void WavesComeAt150mThenEvery250m()
        {
            var t = new TuningData();
            float minLate = 999f, maxLate = 0f, minLen = 999f, maxLen = 0f;
            for (int seed = 1; seed <= 200; seed++)
            {
                var c = new Course(seed * 101, t);
                c.EnsureUntil(1200f);
                Assert.AreEqual(0, c.waveFails, $"course {c.seed}: wave failed ({c.lastWaveFail} at {c.lastWaveFailX:F0} m)");
                Assert.GreaterOrEqual(c.waves.Count, 4, $"course {c.seed}");
                for (int k = 0; k < c.waves.Count; k++)
                {
                    float mark = t.waveFirst + k * t.waveEvery;
                    float late = c.waves[k].from - mark, len = c.waves[k].to - c.waves[k].from;
                    minLate = System.Math.Min(minLate, late); maxLate = System.Math.Max(maxLate, late);
                    minLen = System.Math.Min(minLen, len); maxLen = System.Math.Max(maxLen, len);
                    Assert.That(late, Is.InRange(0f, 100f), $"course {c.seed} wave {k}");
                    Assert.That(len, Is.InRange(20f, 150f), $"course {c.seed} wave {k} length");
                }
            }
            TestContext.WriteLine($"waves start {minLate:F0} to {maxLate:F0} m after their mark, {minLen:F0} to {maxLen:F0} m long");
        }

        [Test]
        public void WavesHaveNoObstaclesAndOneDeepGoldenCherry()
        {
            var t = new TuningData();
            for (int seed = 1; seed <= 100; seed++)
            {
                var c = new Course(seed * 13, t);
                c.EnsureUntil(1200f);
                foreach (var w in c.waves)
                {
                    foreach (var o in c.obstacles)
                        Assert.IsTrue(o.Right < w.from - t.hitRadius || o.Left > w.to, $"course {c.seed}: obstacle inside a wave");
                    int golden = 0, plain = 0;
                    float lowestPlain = 99f;
                    foreach (var ch in c.cherries)
                    {
                        if (ch.x < w.from || ch.x > w.to) continue;
                        if (ch.golden) { golden++; Assert.Less(ch.y, -1.5f, "the golden cherry is deep"); }
                        else { plain++; if (ch.y < lowestPlain) lowestPlain = ch.y; }
                    }
                    Assert.LessOrEqual(w.goldY, lowestPlain + 0.05f, $"course {c.seed}: the golden cherry is the deepest");
                    Assert.AreEqual(1, golden, $"course {c.seed}");
                    Assert.That(plain, Is.InRange(10, 80), $"course {c.seed}");
                }
                int allGolden = 0;
                foreach (var ch in c.cherries) if (ch.golden) allGolden++;
                Assert.AreEqual(c.waves.Count + c.jellies.Count, allGolden, "golden cherries only in waves and up in the sky after a jelly");
                for (int i = 1; i < c.cherries.Count; i++)
                    Assert.LessOrEqual(c.cherries[i - 1].x, c.cherries[i].x, "cherries must stay in order");
            }
        }

        [Test]
        public void EveryCharacterCanFollowTheWave()
        {
            var t = new TuningData();
            for (int id = 0; id < CharacterStats.Count; id++)
            {
                var ch = CharacterStats.Get((CharacterId)id);
                for (int seed = 1; seed <= 40; seed++)
                {
                    var c = new Course(seed * 59, t, ch);
                    c.EnsureUntil(1200f);
                    Assert.AreEqual(0, c.waveFails, $"{(CharacterId)id} course {c.seed}: wave failed ({c.lastWaveFail} at {c.lastWaveFailX:F0} m)");
                    Assert.GreaterOrEqual(c.waves.Count, 4, $"{(CharacterId)id} course {c.seed} lost a wave");
                }
            }
        }

        [Test]
        public void RunTellsWhenAWaveIsNear()
        {
            var run = new RunSim(3, new TuningData(), CharacterStats.Get(CharacterId.Chicken));
            run.course.EnsureUntil(400f);
            var w = run.course.waves[0];
            run.x = w.from - run.t.waveWarn - 0.05f;
            run.runner.stompT = 1f;
            bool seen = false;
            for (int i = 0; i < 3; i++) { run.runner.stompT = 1f; run.Step(false); if ((run.runEvents & RunEvents.Wave) != 0) seen = true; }
            Assert.IsTrue(seen);
        }
    }

    public class StickerTests
    {
        [Test]
        public void StickersReadTheRun()
        {
            var run = new RunSim(1, new TuningData(), CharacterStats.Get(CharacterId.Chicken));
            for (int i = 0; i < Stickers.Count; i++) Assert.IsFalse(Stickers.Earned(i, run), $"sticker {i} at the start");
            run.x = 100.5f;
            Assert.IsTrue(Stickers.Earned(0, run));
            Assert.IsFalse(Stickers.Earned(3, run));
            run.x = 1000.5f;
            Assert.IsTrue(Stickers.Earned(3, run), "chocolate bowl");
            Assert.IsFalse(Stickers.Earned(4, run));
            run.StartRush();
            Assert.IsTrue(Stickers.Earned(7, run), "golden rush");
        }

        [Test]
        public void SixteenStickersEachDifferent()
        {
            Assert.AreEqual(16, Stickers.Count);
            for (int i = 0; i < Stickers.Count; i++)
                for (int j = i + 1; j < Stickers.Count; j++)
                    Assert.IsFalse(Stickers.Goals[i].stat == Stickers.Goals[j].stat && Stickers.Goals[i].target == Stickers.Goals[j].target);
        }

        [Test]
        public void RushMissionsComeAndStayFair()
        {
            var t = new TuningData();
            int seen = 0;
            for (int n = 0; n < 100; n++)
            {
                var m = Missions.Make(n, t);
                if (m.kind != MissionKind.Rush) continue;
                seen++;
                Assert.That(m.target, Is.InRange(1, 4));
            }
            Assert.Greater(seen, 5);
        }
    }
}
