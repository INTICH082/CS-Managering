namespace CSManager.Core.Random
{
    /// <summary>
    /// Deterministic pseudo-random number generator abstraction used across simulation and match engine.
    /// </summary>
    public interface IRandom
    {
        ulong State { get; }

        /// <summary>Returns a non-negative integer strictly less than maxExclusive.</summary>
        int NextInt(int maxExclusive);

        /// <summary>Returns an integer in [minInclusive, maxExclusive).</summary>
        int Range(int minInclusive, int maxExclusive);

        /// <summary>Returns a double in [0.0, 1.0).</summary>
        double NextDouble();

        /// <summary>Returns a float in [minInclusive, maxInclusive].</summary>
        float Range(float minInclusive, float maxInclusive);

        /// <summary>Returns true with the specified probability in [0.0, 1.0].</summary>
        bool Chance(double probability);
    }
}
