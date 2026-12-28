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

    public enum MissionKind { Distance, Cherries, NearMisses, PowerUps, Bottoms, Score, Combo }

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
            MissionKind.Bottoms, MissionKind.Score, MissionKind.Combo,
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
}
