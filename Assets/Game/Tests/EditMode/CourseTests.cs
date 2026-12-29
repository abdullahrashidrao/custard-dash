using System;
using NUnit.Framework;
using WobbleRun.Rules;

namespace WobbleRun.Tests
{
    public class CourseTests
    {
        [Test]
        public void SameSeedGivesSameCourse()
        {
            var t = new TuningData();
            var a = new Course(777, t);
            var b = new Course(777, t);
            a.EnsureUntil(1000f);
            b.EnsureUntil(1000f);
            Assert.AreEqual(a.obstacles.Count, b.obstacles.Count);
            for (int i = 0; i < a.obstacles.Count; i++)
            {
                Assert.AreEqual(a.obstacles[i].kind, b.obstacles[i].kind);
                Assert.AreEqual(a.obstacles[i].x, b.obstacles[i].x);
                Assert.AreEqual(a.obstacles[i].phase, b.obstacles[i].phase);
            }
            Assert.AreEqual(a.cherries.Count, b.cherries.Count);
        }

        [Test]
        public void FirstObstacleIsABiscuitAt30m()
        {
            var c = new Course(1, new TuningData());
            c.EnsureUntil(100f);
            Assert.AreEqual(ObstacleKind.Biscuit, c.obstacles[0].kind);
            Assert.AreEqual(30f, c.obstacles[0].Left, 0.01f);
        }

        [Test]
        public void ObstaclesUnlockByDistance()
        {
            var t = new TuningData();
            for (int seed = 0; seed < 50; seed++)
            {
                var c = new Course(seed, t);
                c.EnsureUntil(1000f);
                foreach (var o in c.obstacles)
                {
                    if (o.Left < 100f) Assert.That(o.kind == ObstacleKind.Biscuit || o.kind == ObstacleKind.Strawberry);
                    if (o.Left < 300f) Assert.AreNotEqual(ObstacleKind.Whisk, o.kind);
                }
            }
        }

        [Test]
        public void SpacingRulesHold()
        {
            var t = new TuningData();
            for (int seed = 0; seed < 100; seed++)
            {
                var c = new Course(seed, t);
                c.EnsureUntil(1000f);
                for (int i = 1; i < c.obstacles.Count; i++)
                {
                    var a = c.obstacles[i - 1];
                    var b = c.obstacles[i];
                    float gapS = (b.Left - a.Right) / t.SpeedAt(a.Right);
                    if (Zones.At(a.Right, t) == Zone.Cold) gapS *= t.coldGap;
                    Assert.GreaterOrEqual(gapS, t.gapEnd - 0.03f);
                    if (a.ForcesUnder && b.ForcesUnder) Assert.GreaterOrEqual(gapS, t.gapBothUnder - 0.03f);
                    if (a.kind == ObstacleKind.Whisk || b.kind == ObstacleKind.Whisk) Assert.GreaterOrEqual(gapS, t.gapWhisk - 0.03f);
                }
            }
        }

        /// <summary>
        /// The test robot: 1,000 random courses of 1,000 m. Because each obstacle is checked
        /// by the robot as it is made, every course can be finished. We report how often an
        /// obstacle had to be chosen again.
        /// </summary>
        [Test]
        public void Robot_1000Courses_AllFinishable()
        {
            var t = new TuningData();
            int totalObstacles = 0, rerolls = 0, skips = 0;
            var byKind = new int[Obstacle.KindCount];
            for (int seed = 1; seed <= 1000; seed++)
            {
                var c = new Course(seed * 7919, t);
                c.EnsureUntil(1000f);
                Assert.GreaterOrEqual(c.BuiltUntil, 1000f);
                totalObstacles += c.obstacles.Count;
                rerolls += c.rerolls;
                skips += c.skips;
                for (int k = 0; k < Obstacle.KindCount; k++) byKind[k] += c.failsByKind[k];
                AssertPlayable(c, t, CharacterStats.Get(CharacterId.Chicken));
            }
            float rate = rerolls / (float)Math.Max(1, totalObstacles);
            TestContext.WriteLine($"obstacles {totalObstacles}, re-chosen {rerolls} ({rate:P1}), empty stretches {skips}");
            TestContext.WriteLine($"re-chosen by kind: biscuit {byKind[0]}, strawberry {byKind[1]}, ladle {byKind[2]}, raisins {byKind[3]}, whisk {byKind[4]}");
            Assert.Less(rate, 0.15f, "spacing rules make too many obstacles impossible");
            Assert.Less(skips, 10, "too many empty stretches");
        }

        [Test]
        public void Robot_Next60DailyBowls()
        {
            var t = new TuningData();
            var day = new DateTime(2026, 12, 28);
            for (int i = 0; i < 60; i++)
            {
                var d = day.AddDays(i);
                var c = new Course(DailySeed.ForDate(d.Year, d.Month, d.Day), t);
                c.EnsureUntil(1000f);
                AssertPlayable(c, t, CharacterStats.Get(CharacterId.Chicken));
            }
        }

        [Test]
        public void Robot_EveryCharacterFinishes200Courses()
        {
            var t = new TuningData();
            for (int id = 0; id < CharacterStats.Count; id++)
            {
                var ch = CharacterStats.Get((CharacterId)id);
                int fails = 0;
                for (int seed = 1; seed <= 200; seed++)
                {
                    var c = new Course(seed * 31, t, ch); // each character's course is checked by a robot playing that character
                    c.EnsureUntil(1000f);
                    if (!Replay(c, t, ch)) fails++;
                    Assert.Less(c.skips, 3, $"{(CharacterId)id} course {c.seed} has too many empty stretches");
                }
                TestContext.WriteLine($"{(CharacterId)id}: {fails} of 200 failed");
                Assert.AreEqual(0, fails, $"{(CharacterId)id} cannot finish the courses");
            }
        }

        /// <summary>Plays the whole course again with a fresh robot from the start.</summary>
        static void AssertPlayable(Course c, TuningData t, CharacterStats ch)
        {
            Assert.IsTrue(Replay(c, t, ch), $"course {c.seed} could not be finished");
        }

        static bool Replay(Course c, TuningData t, CharacterStats ch)
        {
            var s = Robot.State.Begin(t, ch);
            foreach (var o in c.obstacles)
            {
                if (o.Right > 1000f) break;
                if (!Robot.Pass(ref s, o, t, ch, null, null)) return false;
            }
            return true;
        }
    }

    public class ScoreTests
    {
        [Test]
        public void MetresAndCherriesScore()
        {
            var t = new TuningData();
            var run = new RunSim(5, t, CharacterStats.Get(CharacterId.Chicken));
            // Robot-like play: keep stomping for 20 m (before the first obstacle).
            for (int i = 0; i < 60 * 2; i++) run.Step(i % 20 == 0);
            Assert.IsFalse(run.over);
            Assert.AreEqual(run.Metres, (int)run.x);
            Assert.AreEqual(run.Metres + run.bonusPoints, run.Score);
        }

        [Test]
        public void DoingNothingRunsOutOfAir()
        {
            var t = new TuningData();
            var run = new RunSim(5, t, CharacterStats.Get(CharacterId.Chicken));
            for (int i = 0; i < 60 * 10 && !run.over; i++) run.Step(false);
            Assert.IsTrue(run.over);
            Assert.AreEqual(EndReason.Air, run.reason);
        }

        [Test]
        public void PanicTappingBringsTheSpoon()
        {
            var t = new TuningData();
            var run = new RunSim(5, t, CharacterStats.Get(CharacterId.Chicken));
            // Sink a bit, then tap again and again under the custard.
            for (int i = 0; i < 60 && !run.over; i++) run.Step(false);
            for (int i = 0; i < 60 * 6 && !run.over; i++) run.Step(i % 6 == 0);
            Assert.IsTrue(run.over);
            Assert.AreEqual(EndReason.Spoon, run.reason);
        }

        [Test]
        public void CherriesFollowedByRobotAreCollected()
        {
            var t = new TuningData();
            var c = new Course(99, t);
            c.EnsureUntil(300f);
            Assert.Greater(c.cherries.Count, 5);
            foreach (var ch in c.cherries)
            {
                Assert.GreaterOrEqual(ch.y, t.deepY - 0.01f);
                bool inSky = false;
                foreach (var j in c.jellies) if (ch.x >= j.from && ch.x <= j.to) inSky = true;
                // Only the cherries after a jelly are up in the sky, and never above the ceiling.
                Assert.LessOrEqual(ch.y, (inSky ? t.skyCeiling : t.topY) + 0.01f);
            }
        }
    }
}
