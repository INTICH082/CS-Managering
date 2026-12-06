using System;

namespace CSManager.Core.Random
{
    /// <summary>
    /// Deterministic SplitMix64-based PRNG. Produces identical sequences across platforms and .NET versions.
    /// </summary>
    public sealed class SeededRandom : IRandom
    {
        private ulong _state;

        public ulong State => _state;

        public SeededRandom(ulong seed)
        {
            // Avoid a zero-locked seed edge case by mixing once
            _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        public static SeededRandom FromState(ulong savedState)
        {
            return new SeededRandom(savedState);
        }

        private ulong NextUInt64()
        {
            _state += 0x9E3779B97F4A7C15UL;
            ulong z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Must be positive.");
            }

            return (int)(NextDouble() * maxExclusive);
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");
            }

            uint span = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextDouble() * span);
        }

        public double NextDouble()
        {
            // Top 53 bits divided by 2^53 gives uniform [0.0, 1.0)
            return (NextUInt64() >> 11) * (1.0 / (1UL << 53));
        }

        public float Range(float minInclusive, float maxInclusive)
        {
            if (maxInclusive < minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInclusive));
            }

            return minInclusive + (float)NextDouble() * (maxInclusive - minInclusive);
        }

        public bool Chance(double probability)
        {
            if (probability <= 0.0) return false;
            if (probability >= 1.0) return true;
            return NextDouble() < probability;
        }
    }
}
