using System;

namespace WobbleRun.Rules
{
    public enum Zone { Warm, Hot, Cold }

    public enum CharacterId { Chicken = 0, Duck = 1, Grandma = 2, Sumo = 3, Astronaut = 4 }

    /// <summary>How a character differs from the chicken. Zero means "use the tuning value".</summary>
    public struct CharacterStats
    {
        public CharacterId id;
        public float air;
        public float sinkMul;
        public float riseMul;
        public float stuckTime;
        public bool breaksThinBiscuits;
        public int cost;

        public static readonly int Count = 5;

        public static CharacterStats Get(CharacterId id)
        {
            var c = new CharacterStats { id = id, sinkMul = 1f, riseMul = 1f };
            switch (id)
            {
                case CharacterId.Duck: c.air = 4f; c.sinkMul = 0.8f; c.cost = 200; break;
                case CharacterId.Grandma: c.riseMul = 1.25f; c.stuckTime = 1.0f; c.cost = 400; break;
                case CharacterId.Sumo: c.sinkMul = 1.3f; c.breaksThinBiscuits = true; c.cost = 600; break;
                case CharacterId.Astronaut: c.air = 5f; c.sinkMul = 0.6f; c.cost = 800; break;
            }
            return c;
        }
    }

    public static class Zones
    {
        public static Zone At(float d, TuningData t)
        {
            if (d < 200f) return Zone.Warm;
            if (d < 400f) return Zone.Hot;
            if (d < 600f) return Zone.Cold;
            int i = (int)((d - 600f) / t.zoneSwapEvery);
            return (i & 1) == 0 ? Zone.Hot : Zone.Cold;
        }

        /// <summary>Distance of the next zone change after d, or -1.</summary>
        public static float NextChange(float d, TuningData t)
        {
            if (d < 200f) return 200f;
            if (d < 400f) return 400f;
            if (d < 600f) return 600f;
            int i = (int)((d - 600f) / t.zoneSwapEvery);
            return 600f + (i + 1) * t.zoneSwapEvery;
        }
    }

    public enum ObstacleKind { Biscuit, Strawberry, Ladle, Raisins, Whisk, Fish }

    public struct Obstacle
    {
        public ObstacleKind kind;
        public float x;        // centre
        public float halfWidth;
        public float phase;    // whisk only, seconds
        public bool thin;      // biscuit only: sumo breaks it
        public bool broken;    // set during a run
        public bool shielded;  // set during a run: the shield popped on it, it can no longer hit her

        public float Left => x - halfWidth;
        public float Right => x + halfWidth;
        public bool ForcesUnder => kind == ObstacleKind.Biscuit || kind == ObstacleKind.Ladle;
        public bool Moves => kind == ObstacleKind.Whisk || kind == ObstacleKind.Fish;
        public const int KindCount = 6;

        public static Obstacle Make(ObstacleKind k, float left, TuningData t)
        {
            float hw;
            switch (k)
            {
                case ObstacleKind.Biscuit: hw = t.biscuitWidth * 0.5f; break;
                case ObstacleKind.Strawberry: hw = t.strawberryRadius; break;
                case ObstacleKind.Ladle: hw = t.ladleWidth * 0.5f; break;
                case ObstacleKind.Raisins: hw = t.raisinWidth * 0.5f; break;
                case ObstacleKind.Fish: hw = t.fishRadius; break;
                default: hw = t.whiskRadius; break;
            }
            return new Obstacle { kind = k, x = left + hw, halfWidth = hw };
        }

        public float WhiskY(float time, TuningData t)
        {
            float mid = (t.whiskHigh + t.whiskLow) * 0.5f;
            float amp = (t.whiskHigh - t.whiskLow) * 0.5f;
            return mid + amp * (float)Math.Cos(2.0 * Math.PI * (time + phase) / t.whiskPeriod);
        }

        /// <summary>The fish's height: a leap up out of the custard and back down, then hidden (NaN).</summary>
        public float FishY(float time, TuningData t)
        {
            float period = t.fishJump + t.fishRest;
            float u = (float)((time + phase) % period);
            if (u < 0f) u += period;
            if (u >= t.fishJump) return float.NaN;
            float k = u / t.fishJump;
            return t.fishLow + (t.fishHigh - t.fishLow) * 4f * k * (1f - k);
        }

        /// <summary>The fish's speed up (m/s), for drawing it nose first.</summary>
        public float FishVy(float time, TuningData t)
        {
            float period = t.fishJump + t.fishRest;
            float u = (float)((time + phase) % period);
            if (u < 0f) u += period;
            float k = u / t.fishJump;
            return (t.fishHigh - t.fishLow) * 4f * (1f - 2f * k) / t.fishJump;
        }

        /// <summary>
        /// Distance from the edge of a circle (centre cx, cy, radius r) to this obstacle's hit area.
        /// Below zero means they overlap. "shrink" makes hit areas smaller (kinder).
        /// </summary>
        public float Clearance(float cx, float cy, float r, float time, TuningData t, float shrink)
        {
            const float far = 1000f;
            switch (kind)
            {
                case ObstacleKind.Biscuit:
                    return RectClearance(cx, cy, Left + shrink, Right - shrink, t.biscuitBottom + shrink, far) - r;
                case ObstacleKind.Ladle:
                    return RectClearance(cx, cy, Left + shrink, Right - shrink, t.ladleBottom + shrink, far) - r;
                case ObstacleKind.Raisins:
                    return RectClearance(cx, cy, Left + shrink, Right - shrink, -far, t.raisinTop - shrink) - r;
                case ObstacleKind.Strawberry:
                    return CircleClearance(cx, cy, x, t.strawberryY, t.strawberryRadius - shrink) - r;
                case ObstacleKind.Fish:
                {
                    float fy = FishY(time, t);
                    if (float.IsNaN(fy)) return far; // hidden under the bowl
                    return CircleClearance(cx, cy, x, fy, t.fishRadius - shrink) - r;
                }
                default:
                    return CircleClearance(cx, cy, x, WhiskY(time, t), t.whiskRadius - shrink) - r;
            }
        }

        static float RectClearance(float px, float py, float x0, float x1, float y0, float y1)
        {
            float dx = px < x0 ? x0 - px : (px > x1 ? px - x1 : 0f);
            float dy = py < y0 ? y0 - py : (py > y1 ? py - y1 : 0f);
            if (dx == 0f && dy == 0f)
            {
                // Inside: negative distance to the nearest edge.
                float m = px - x0;
                if (x1 - px < m) m = x1 - px;
                if (py - y0 < m) m = py - y0;
                if (y1 - py < m) m = y1 - py;
                return -m;
            }
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        static float CircleClearance(float px, float py, float cx, float cy, float r)
        {
            float dx = px - cx, dy = py - cy;
            return (float)Math.Sqrt(dx * dx + dy * dy) - r;
        }
    }

    public struct Cherry
    {
        public float x, y;
        public bool taken;
        public float takenAt; // run time, so the picture can fly to her
        public bool golden;   // the big one at the bottom of a Cherry Wave
    }

    public struct Spoon
    {
        public float distance;
        public float sinceStuck;

        public static Spoon Start(TuningData t) => new Spoon { distance = t.spoonStart };

        public void OnStuck(TuningData t)
        {
            distance -= t.spoonStep;
            sinceStuck = 0f;
        }

        /// <summary>Returns true when the spoon reaches her.</summary>
        public bool Step(float dt, TuningData t)
        {
            sinceStuck += dt;
            if (sinceStuck >= t.spoonRecoverDelay)
            {
                sinceStuck -= t.spoonRecoverDelay;
                distance += t.spoonRecoverStep;
                if (distance > t.spoonStart) distance = t.spoonStart;
            }
            return distance <= 0f;
        }
    }

    public static class DailySeed
    {
        public static int ForDate(int year, int month, int day) => year * 10000 + month * 100 + day;
    }
}
