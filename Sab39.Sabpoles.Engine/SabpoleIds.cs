namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Makes up the IDs sabpoles have in saved worlds: 8 random-looking lowercase letters, so that one
/// put into another world is very unlikely to clash with any already there.
/// </summary>
public static class SabpoleIds
{
    private const int Length = 8;

    /// <summary>
    /// The ID of the sabpole that's the <paramref name="serial"/>th to come into a world with this
    /// seed.
    /// </summary>
    /// <remarks>
    /// Scrambled from the two (by SplitMix64) rather than drawn from <see cref="Randomness"/>, so
    /// that it's the same every run without using up any of the numbers the simulation runs on.
    /// </remarks>
    public static string Create(int seed, long serial)
    {
        var bits = (((ulong)(uint)seed << 32) ^ (ulong)serial) + 0x9E3779B97F4A7C15;
        bits = (bits ^ (bits >> 30)) * 0xBF58476D1CE4E5B9;
        bits = (bits ^ (bits >> 27)) * 0x94D049BB133111EB;
        bits ^= bits >> 31;

        Span<char> letters = stackalloc char[Length];
        foreach (ref var letter in letters)
        {
            letter = (char)('a' + (bits % 26));
            bits /= 26;
        }

        return new(letters);
    }
}
