namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Every random number the simulation uses, from one generator that a session seeds, so that a run
/// with the same seed comes out exactly the same.
/// </summary>
/// <remarks>
/// One generator for the whole process rather than one per session, because the genome and brain
/// code that draws on it is plain static code with no session to hand. So two sessions running at
/// once in the same process - two tabs in server mode, say - share it, and neither repeats.
///
/// <see cref="SeededRandom"/> is the same algorithm on every runtime, so the sequence itself
/// is the same in the browser as on a desktop. What may not be is the floating-point maths the
/// simulation does with it: see the planning doc.
/// </remarks>
public static class Randomness
{
    private static SeededRandom random = new(Random.Shared.Next());

    /// <summary>
    /// Starts the sequence again from <paramref name="seed"/>.
    /// </summary>
    public static void Seed(int seed) => random = new(seed);

    /// <summary>
    /// Where the sequence has got to, for <see cref="Restore"/>.
    /// </summary>
    public static int[] State => random.State;

    /// <summary>
    /// Carries the sequence on from a <see cref="State"/>.
    /// </summary>
    public static void Restore(IReadOnlyList<int> state)
        => random = SeededRandom.FromState(state) ?? throw new ArgumentException("Not a state.", nameof(state));

    /// <summary>
    /// A sample uniformly from 0 up to but not including 1.
    /// </summary>
    public static float NextSingle() => random.NextSingle();

    /// <summary>
    /// A normally distributed sample with mean 0 and standard deviation 1.
    /// </summary>
    /// <remarks>
    /// Box-Muller. One minus the first sample so that the logarithm is never of zero.
    /// </remarks>
    public static float NextGaussian()
    {
        var u1 = 1 - random.NextSingle();
        var u2 = random.NextSingle();

        return float.Sqrt(-2 * float.Log(u1)) * float.Cos(float.Tau * u2);
    }

    /// <summary>
    /// A sample uniformly between <paramref name="min"/> and <paramref name="max"/>.
    /// </summary>
    public static float NextBetween(float min, float max) => float.Lerp(min, max, random.NextSingle());

    /// <summary>
    /// One of <paramref name="items"/>, each as likely as any other.
    /// </summary>
    public static T Pick<T>(IReadOnlyList<T> items) => items[random.Next(items.Count)];

    /// <summary>
    /// True with probability <paramref name="probability"/>.
    /// </summary>
    public static bool Chance(float probability) => random.NextSingle() < probability;
}
