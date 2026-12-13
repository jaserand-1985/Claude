using System;

namespace WackyTown.Tracks
{
    // util.js RNG: the mulberry32 generator with the same 32-bit arithmetic, so a seed gives the same numbers as the game.
    public sealed class SeededRandom
    {
        uint state;

        public SeededRandom(uint seed)
        {
            state = seed;
        }

        // RNG.next(): a number in [0, 1).
        public double Next()
        {
            unchecked
            {
                state += 0x6d2b79f5u;
                uint t = state;
                t = (t ^ (t >> 15)) * (t | 1u);          // Math.imul(t ^ (t >>> 15), t | 1)
                t ^= t + (t ^ (t >> 7)) * (t | 61u);     // t ^= t + Math.imul(t ^ (t >>> 7), t | 61)
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        // RNG.pick(arr): one of the items, chosen with one number.
        public T Pick<T>(T[] items)
        {
            return items[(int)Math.Floor(Next() * items.Length)];
        }

        // hash2 in util.js: a hash of two integers to [0, 1), stable across runs. The town's road nodes use it for their
        // traffic-light phases.
        public static double Hash2(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;                  // (Math.imul(x | 0, ...) + Math.imul(y | 0, ...)) | 0
                h = (h ^ (int)((uint)h >> 13)) * 1274126177;            // Math.imul(h ^ (h >>> 13), 1274126177)
                return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296.0; // ((h ^ (h >>> 16)) >>> 0) / 2^32
            }
        }
    }
}
