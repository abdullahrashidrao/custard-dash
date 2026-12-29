namespace WobbleRun.Rules
{
    public enum PowerKind { Shield = 0, AirBottle = 1, Magnet = 2 }

    /// <summary>A pick-up on the course. Always placed on the robot's safe path.</summary>
    public struct PowerUp
    {
        public PowerKind kind;
        public float x, y;
        public bool taken;
    }

    /// <summary>The bowl's flavour. Only changes the look; the rules are the same.</summary>
    public enum Flavour { Custard = 0, Chocolate = 1, Jelly = 2 }

    public static class Flavours
    {
        public const int Count = 3;

        public static Flavour At(float d, TuningData t)
        {
            if (d < 0f || t.flavourEvery <= 0f) return Flavour.Custard;
            return (Flavour)((int)(d / t.flavourEvery) % Count);
        }
    }

    /// <summary>A Cherry Wave: no obstacles from "from" to "to", a wave of cherries and one golden cherry.</summary>
    public struct Wave
    {
        public float from, to;
        public float goldX, goldY;
    }

    /// <summary>A Jelly Bounce: no obstacles from "from" to "to". The jelly is at jellyX.</summary>
    public struct Jelly
    {
        public float from, to;
        public float x;
        public bool used; // set during a run
    }

    /// <summary>An air bubble deep in the custard. Touching it gives air back.</summary>
    public struct AirBubble
    {
        public float x, y;
        public bool taken;
        public float takenAt;
    }

    /// <summary>A letter badge on the safe path. Taking it gives the next letter of C-U-S-T-A-R-D.</summary>
    public struct LetterToken
    {
        public float x, y;
        public bool taken;
        public float takenAt;
    }

    public static class Word
    {
        public const string Letters = "CUSTARD";
        public static int Length => Letters.Length;
    }

    public enum Difficulty { Easy = 0, Medium = 1, Hard = 2 }

    /// <summary>
    /// The three levels. Medium is the tuning as it is. Easy is for young children: slower, more air,
    /// more space, a kinder spoon and the hard obstacles much later. Hard is faster with less room.
    /// The robot checks every course with the same numbers, so every level can always be finished.
    /// </summary>
    public static class Difficulties
    {
        public const int Count = 3;

        public static TuningData Apply(TuningData baseT, Difficulty d)
        {
            var t = baseT.Clone();
            switch (d)
            {
                case Difficulty.Easy:
                    t.startSpeed = 5.5f; t.maxSpeed = 8.5f;
                    t.sinkTime = 1.6f;        // sinks more slowly
                    t.riseTime = 1.3f;        // swims up faster
                    t.air = 4.5f; t.coldAir = 6f;
                    t.stuckTime = 0.5f;
                    t.spoonStep = 1.5f; t.spoonRecoverDelay = 3f;
                    t.gapStart = 3.8f; t.gapEnd = 3.0f; // much more room between obstacles
                    t.hitKindness = 0.15f;    // hit areas a little smaller
                    t.ladleFrom = 150f; t.fishFrom = 450f; t.whiskFrom = 650f;
                    t.flapsMax = 4;
                    t.bubbleChance = 0.8f;
                    t.rushNeed = 30;
                    break;
                case Difficulty.Hard:
                    t.startSpeed = 8f; t.maxSpeed = 14f;
                    t.air = 2.6f; t.coldAir = 4f;
                    t.spoonStep = 3f;
                    t.gapStart = 2.1f; t.gapEnd = 1.6f;
                    t.hitKindness = 0.02f;
                    t.ladleFrom = 60f; t.fishFrom = 150f; t.whiskFrom = 220f;
                    t.rushNeed = 50;
                    break;
            }
            return t;
        }
    }

    public enum MissionKind { Distance, Cherries, NearMisses, PowerUps, Bottoms, Score, Combo, Rush, Bounces, Bubbles, Letters }

    /// <summary>A goal for one run. Finishing it gives cherries and a new goal. No timers.</summary>
    public struct Mission
    {
        public int number;
        public MissionKind kind;
        public int target;
        public int reward;
    }

    public static class Missions
    {
        public const int Slots = 3;
        static readonly MissionKind[] Order =
        {
            MissionKind.Distance, MissionKind.Cherries, MissionKind.NearMisses, MissionKind.PowerUps,
            MissionKind.Bottoms, MissionKind.Score, MissionKind.Combo, MissionKind.Rush,
            MissionKind.Bounces, MissionKind.Bubbles, MissionKind.Letters,
        };

        /// <summary>Mission number n. The same number is always the same mission. They get harder slowly.</summary>
        public static Mission Make(int n, TuningData t)
        {
            if (n < 0) n = 0;
            var kind = Order[n % Order.Length];
            int level = n / Order.Length;
            int target;
            switch (kind)
            {
                case MissionKind.Distance: target = Cap(150 + 150 * level, 3000); break;
                case MissionKind.Cherries: target = Cap(15 + 10 * level, 120); break;
                case MissionKind.NearMisses: target = Cap(2 + 2 * level, 20); break;
                case MissionKind.PowerUps: target = Cap(1 + level, 6); break;
                case MissionKind.Bottoms: target = Cap(2 + 2 * level, 16); break;
                case MissionKind.Score: target = Cap(300 + 300 * level, 5000); break;
                case MissionKind.Rush: target = Cap(1 + level, 4); break;
                case MissionKind.Bounces: target = Cap(1 + level, 5); break;
                case MissionKind.Bubbles: target = Cap(2 + 2 * level, 12); break;
                case MissionKind.Letters: target = Cap(3 + 2 * level, 14); break;
                default: target = Cap(2 + level, t.comboMax); break;
            }
            return new Mission { number = n, kind = kind, target = target, reward = 25 + 10 * Cap(level, 5) };
        }

        public static int Progress(MissionKind k, RunSim run)
        {
            switch (k)
            {
                case MissionKind.Distance: return run.Metres;
                case MissionKind.Cherries: return run.cherriesTaken;
                case MissionKind.NearMisses: return run.nearMisses;
                case MissionKind.PowerUps: return run.powerUpsTaken;
                case MissionKind.Bottoms: return run.bottoms;
                case MissionKind.Score: return run.Score;
                case MissionKind.Rush: return run.rushes;
                case MissionKind.Bounces: return run.bounces;
                case MissionKind.Bubbles: return run.bubblesTaken;
                case MissionKind.Letters: return run.lettersTotal;
                default: return run.bestCombo;
            }
        }

        public static bool Done(in Mission m, RunSim run) => Progress(m.kind, run) >= m.target;

        static int Cap(int v, int max) => v > max ? max : v;
    }

    /// <summary>Chef level from total score ever. Level 1 needs levelXpBase, each next one levelXpStep more.</summary>
    public static class Levels
    {
        public static int Need(int level, TuningData t) => t.levelXpBase + t.levelXpStep * (level - 1);

        /// <summary>Level (from 1) and how far into it, for a total amount of score.</summary>
        public static int From(long xp, TuningData t, out int into, out int need)
        {
            int level = 1;
            if (xp < 0) xp = 0;
            need = Need(level, t);
            while (xp >= need && level < 999)
            {
                xp -= need;
                level++;
                need = Need(level, t);
            }
            into = (int)xp;
            return level;
        }

        public static int Reward(int newLevel, TuningData t)
        {
            int r = t.levelReward + t.levelRewardStep * (newLevel - 2);
            return r > t.levelRewardMax ? t.levelRewardMax : (r < t.levelReward ? t.levelReward : r);
        }
    }

    public enum StickerStat { Metres, Bowl, Cherries, Golden, Rushes, Smashed, Combo, Bottoms, ShieldSaves, PowerUps, LowAir, Score }

    public struct StickerGoal
    {
        public StickerStat stat;
        public int target;
        public StickerGoal(StickerStat s, int t) { stat = s; target = t; }
    }

    /// <summary>
    /// The sticker book: each sticker is earned once, ever, by doing something in one run.
    /// Nothing is random: the same deed always gives the same sticker.
    /// </summary>
    public static class Stickers
    {
        public static readonly StickerGoal[] Goals =
        {
            new StickerGoal(StickerStat.Metres, 100),
            new StickerGoal(StickerStat.Metres, 300),
            new StickerGoal(StickerStat.Metres, 600),
            new StickerGoal(StickerStat.Bowl, 1),      // the chocolate bowl
            new StickerGoal(StickerStat.Bowl, 2),      // the jelly bowl
            new StickerGoal(StickerStat.Cherries, 40),
            new StickerGoal(StickerStat.Golden, 1),
            new StickerGoal(StickerStat.Rushes, 1),
            new StickerGoal(StickerStat.Smashed, 5),
            new StickerGoal(StickerStat.Combo, 3),
            new StickerGoal(StickerStat.Bottoms, 5),
            new StickerGoal(StickerStat.ShieldSaves, 1),
            new StickerGoal(StickerStat.PowerUps, 3),
            new StickerGoal(StickerStat.LowAir, 1),
            new StickerGoal(StickerStat.Score, 1000),
            new StickerGoal(StickerStat.Score, 2500),
        };

        public static int Count => Goals.Length;

        public static int Read(StickerStat s, RunSim r)
        {
            switch (s)
            {
                case StickerStat.Metres: return r.Metres;
                case StickerStat.Bowl: return r.t.flavourEvery > 0f ? (int)(r.x / r.t.flavourEvery) : 0;
                case StickerStat.Cherries: return r.cherriesTaken;
                case StickerStat.Golden: return r.goldenTaken;
                case StickerStat.Rushes: return r.rushes;
                case StickerStat.Smashed: return r.smashed;
                case StickerStat.Combo: return r.bestCombo;
                case StickerStat.Bottoms: return r.bottoms;
                case StickerStat.ShieldSaves: return r.shieldSaves;
                case StickerStat.PowerUps: return r.powerUpsTaken;
                case StickerStat.LowAir: return r.lowAirSurfaces;
                default: return r.Score;
            }
        }

        public static bool Earned(int i, RunSim r) => Read(Goals[i].stat, r) >= Goals[i].target;
    }
}
