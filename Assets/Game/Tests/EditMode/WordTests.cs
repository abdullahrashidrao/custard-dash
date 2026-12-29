using NUnit.Framework;
using WobbleRun.Rules;

namespace WobbleRun.Tests
{
    public class FishTests
    {
        [Test]
        public void FishLeapsOutAndHides()
        {
            var t = new TuningData();
            var o = Obstacle.Make(ObstacleKind.Fish, 10f, t);
            Assert.AreEqual(t.fishLow, o.FishY(0f, t), 1e-3f, "the leap starts low");
            Assert.AreEqual(t.fishHigh, o.FishY(t.fishJump * 0.5f, t), 1e-3f, "top of the leap");
            Assert.Greater(o.FishY(t.fishJump * 0.5f, t), t.topY, "it leaps higher than her");
            Assert.IsTrue(float.IsNaN(o.FishY(t.fishJump + 0.1f, t)), "then it hides");
            Assert.Greater(o.Clearance(o.x, t.deepY, t.hitRadius, t.fishJump + 0.1f, t, 0f), 100f, "a hidden fish cannot hit her");
            Assert.Less(o.Clearance(o.x, t.fishHigh, t.hitRadius, t.fishJump * 0.5f, t, 0f), 0f);
            float period = t.fishJump + t.fishRest;
            Assert.AreEqual(o.FishY(0.3f, t), o.FishY(0.3f + period, t), 1e-3f, "it repeats");
        }

        [Test]
        public void FishComeAfter200mAndOften()
        {
            var t = new TuningData();
            int fish = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                var c = new Course(seed * 17, t);
                c.EnsureUntil(1000f);
                foreach (var o in c.obstacles)
                {
                    if (o.kind != ObstacleKind.Fish) continue;
                    fish++;
                    Assert.GreaterOrEqual(o.Left, t.fishFrom - 30f, $"course {c.seed}: fish too early");
                }
            }
            Assert.Greater(fish, 200, "about one fish or more in every course");
        }

        [Test]
        public void FishKeepTheirDistanceLikeTheWhisk()
        {
            var t = new TuningData();
            for (int seed = 1; seed <= 100; seed++)
            {
                var c = new Course(seed * 23, t);
                c.EnsureUntil(1000f);
                for (int i = 1; i < c.obstacles.Count; i++)
                {
                    var a = c.obstacles[i - 1]; var b = c.obstacles[i];
                    if (!a.Moves && !b.Moves) continue;
                    float gapS = (b.Left - a.Right) / t.SpeedAt(a.Right);
                    float need = t.gapWhisk * (Zones.At(a.Right, t) == Zone.Cold ? 1f / t.coldGap : 1f);
                    Assert.GreaterOrEqual(gapS, System.Math.Min(need, t.gapWhisk) - 0.03f, $"course {c.seed}: {a.kind} then {b.kind}");
                }
            }
        }
    }

    public class LetterTests
    {
        [Test]
        public void LettersSitOnTheSafePath()
        {
            var t = new TuningData();
            int total = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                var c = new Course(seed * 41, t);
                c.EnsureUntil(1000f);
                total += c.letters.Count;
                for (int i = 0; i < c.letters.Count; i++)
                {
                    var l = c.letters[i];
                    if (i > 0) Assert.Less(c.letters[i - 1].x, l.x, "letters stay in order");
                    Assert.GreaterOrEqual(l.x, t.letterFrom - t.hitRadius - t.letterBefore - 0.01f);
                    bool inSky = false;
                    foreach (var j in c.jellies) if (l.x >= j.from && l.x <= j.to) inSky = true;
                    Assert.That(l.y, Is.InRange(t.deepY - 0.01f, (inSky ? t.skyCeiling : t.topY) + 0.01f));
                    foreach (var o in c.obstacles)
                        if (!o.Moves) Assert.Greater(o.Clearance(l.x, l.y, 0f, 0f, t, 0f), 0f, $"course {c.seed}: letter inside {o.kind}");
                }
            }
            Assert.Greater(total, 100 * 9, "enough letters to spell the word in a good run");
        }

        [Test]
        public void SevenLettersSpellCustard()
        {
            var t = new TuningData();
            var run = new RunSim(1, t, CharacterStats.Get(CharacterId.Chicken));
            for (int i = 0; i < Word.Length - 1; i++) run.TakeLetter(10f, 0f);
            Assert.AreEqual(Word.Length - 1, run.letters);
            Assert.AreEqual(0, run.words);
            Assert.AreEqual(0f, run.rushT);
            int cherries = run.cherriesTaken, points = run.bonusPoints;
            run.ClearEvents();
            run.TakeLetter(10f, 0f);
            Assert.AreEqual(1, run.words);
            Assert.AreEqual(0, run.letters, "a new word starts");
            Assert.AreEqual(Word.Length, run.lettersTotal);
            Assert.AreEqual(t.wordCherries, run.cherriesTaken - cherries);
            Assert.AreEqual(t.pointsWord, run.bonusPoints - points);
            Assert.AreEqual(t.rushTime, run.rushT, 1e-4f, "spelling it starts the Golden Rush");
            Assert.IsTrue((run.runEvents & RunEvents.Word) != 0);
            Assert.AreEqual(Word.Length, Missions.Progress(MissionKind.Letters, run));
        }

        [Test]
        public void RobotPicksUpMostLetters()
        {
            var t = new TuningData();
            int passed = 0, taken = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var run = new RunSim(seed * 7, t, CharacterStats.Get(CharacterId.Chicken));
                bool down = false, breathing = false;
                for (int i = 0; i < 60 * 90 && !run.over && run.x < 600f; i++) run.Step(Robot.AutoDown(run, ref down, ref breathing));
                foreach (var l in run.course.letters) if (l.x < run.x) passed++;
                taken += run.lettersTotal;
            }
            Assert.Greater(passed, 30);
            Assert.GreaterOrEqual(taken, passed * 0.6f, "letters are on the path a player follows");
        }
    }
}
