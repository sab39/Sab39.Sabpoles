namespace Sab39.Sabpoles.Universe;

/// <summary>
/// A random number generator whose state can be saved and restored.
/// </summary>
/// <remarks>
/// The algorithm of .NET's own <see cref="Random"/> when it's given a seed, number for number: Knuth's
/// subtractive generator. <see cref="Random"/> itself doesn't expose its state.
/// </remarks>
public sealed class SeededRandom
{
    /// <summary>
    /// What a saved state says it's the state of.
    /// </summary>
    public const string Algorithm = "dotnet-seeded";

    // Indexed from 1, so the first is never used.
    private const int ValueCount = 56;

    private readonly int[] values = new int[ValueCount];
    private int next;
    private int nextSubtracted;

    public SeededRandom(int seed)
    {
        var mj = 161803398 - (seed == int.MinValue ? int.MaxValue : int.Abs(seed));
        var mk = 1;
        this.values[55] = mj;

        for (var i = 1; i < 55; i++)
        {
            var index = 21 * i % 55;
            this.values[index] = mk;
            mk = mj - mk;
            if (mk < 0) mk += int.MaxValue;

            mj = this.values[index];
        }

        for (var round = 0; round < 4; round++)
        {
            for (var i = 1; i < ValueCount; i++)
            {
                this.values[i] -= this.values[1 + ((i + 30) % 55)];
                if (this.values[i] < 0) this.values[i] += int.MaxValue;
            }
        }

        this.nextSubtracted = 21;
    }

    private SeededRandom(IReadOnlyList<int> state)
    {
        this.next = state[0];
        this.nextSubtracted = state[1];
        for (var i = 0; i < ValueCount; i++) this.values[i] = state[i + 2];
    }

    /// <summary>
    /// Everything needed to carry on from here: the two positions in the values, then the values.
    /// </summary>
    public int[] State => [this.next, this.nextSubtracted, .. this.values];

    /// <summary>
    /// A generator carrying on from a <see cref="State"/>, or null if it isn't one.
    /// </summary>
    public static SeededRandom? FromState(IReadOnlyList<int> state)
        => state.Count == ValueCount + 2 && state.Take(2).All(position => position is >= 0 and < ValueCount) ? new(state) : null;

    /// <summary>
    /// A sample uniformly from 0 up to but not including 1.
    /// </summary>
    public float NextSingle()
    {
        while (true)
        {
            // A sample just below 1 can round up to it.
            var sample = (float)Sample();
            if (sample < 1) return sample;
        }
    }

    /// <summary>
    /// A whole number from 0 up to but not including <paramref name="limit"/>.
    /// </summary>
    public int Next(int limit) => (int)(Sample() * limit);

    private double Sample()
    {
        if (++this.next >= ValueCount) this.next = 1;
        if (++this.nextSubtracted >= ValueCount) this.nextSubtracted = 1;

        var value = this.values[this.next] - this.values[this.nextSubtracted];
        if (value == int.MaxValue) value--;
        if (value < 0) value += int.MaxValue;

        this.values[this.next] = value;

        return value * (1.0 / int.MaxValue);
    }
}
