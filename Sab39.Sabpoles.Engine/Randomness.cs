namespace Sab39.Sabpoles.Engine;

/// <summary>
/// The kinds of random number <see cref="Random"/> doesn't offer itself.
/// </summary>
public static class Randomness
{
    /// <summary>
    /// A normally distributed sample with mean 0 and standard deviation 1.
    /// </summary>
    /// <remarks>
    /// Box-Muller. One minus the first sample so that the logarithm is never of zero.
    /// </remarks>
    public static float NextGaussian()
    {
        var u1 = 1 - Random.Shared.NextSingle();
        var u2 = Random.Shared.NextSingle();

        return float.Sqrt(-2 * float.Log(u1)) * float.Cos(float.Tau * u2);
    }

    /// <summary>
    /// A sample uniformly between <paramref name="min"/> and <paramref name="max"/>.
    /// </summary>
    public static float NextBetween(float min, float max) => float.Lerp(min, max, Random.Shared.NextSingle());

    /// <summary>
    /// True with probability <paramref name="probability"/>.
    /// </summary>
    public static bool Chance(float probability) => Random.Shared.NextSingle() < probability;
}
