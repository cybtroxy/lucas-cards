using System;

namespace LucasCards
{
    /// <summary>
    /// Same generator as the web oracles (mulberry32 / Math.imul, low 32 bits).
    /// </summary>
    public static class Rng32
    {
        public static Func<double> Mulberry32(uint seed)
        {
            uint state = seed;
            return () =>
            {
                state += 0x6D2B79F5;
                uint t = state;
                t = unchecked((t ^ (t >> 15)) * (t | 1));
                t ^= unchecked(t + ((t ^ (t >> 7)) * (t | 61)));
                return (t ^ (t >> 14)) / 4294967296.0;
            };
        }
    }
}
