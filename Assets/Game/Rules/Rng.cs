namespace WobbleRun.Rules
{
    /// <summary>Small deterministic random numbers (xorshift32). Same seed, same numbers, on every device.</summary>
    public struct Rng
    {
        uint state;

        public Rng(int seed)
        {
            // Scramble the seed so nearby seeds give different streams.
            uint s = (uint)seed * 2654435761u + 0x9E3779B9u;
            s ^= s >> 16; s *= 0x85EBCA6Bu; s ^= s >> 13; s *= 0xC2B2AE35u; s ^= s >> 16;
            state = s == 0 ? 0x1234567u : s;
        }

        public uint NextUInt()
        {
            uint x = state;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            state = x;
            return x;
        }

        /// <summary>0 (inclusive) to 1 (exclusive).</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>min inclusive, max exclusive.</summary>
        public int Range(int min, int max) => max <= min ? min : min + (int)(NextUInt() % (uint)(max - min));
    }
}
