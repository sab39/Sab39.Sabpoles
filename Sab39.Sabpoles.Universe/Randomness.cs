namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Every random number one world uses, from one generator that its session seeds, so that a run with the
/// same seed comes out exactly the same.
/// </summary>
/// <remarks>
/// <see cref="SeededRandom"/> is the same algorithm on every runtime, so the sequence itself
/// is the same in the browser as on a desktop. What may not be is the floating-point maths the
/// simulation does with it: see the planning doc.
/// </remarks>
public sealed class Randomness
{
    private SeededRandom random = new(Random.Shared.Next());

    /// <summary>
    /// Starts the sequence again from <paramref name="seed"/>.
    /// </summary>
    public void Seed(int seed) => this.random = new(seed);

    /// <summary>
    /// Where the sequence has got to, for <see cref="Restore"/>.
    /// </summary>
    public int[] State => this.random.State;

    /// <summary>
    /// Carries the sequence on from a <see cref="State"/>.
    /// </summary>
    public void Restore(IReadOnlyList<int> state)
        => this.random = SeededRandom.FromState(state) ?? throw new ArgumentException("Not a state.", nameof(state));

    /// <summary>
    /// A sample uniformly from 0 up to but not including 1.
    /// </summary>
    public float NextSingle() => this.random.NextSingle();

    /// <summary>
    /// The same sequence as a <see cref="Random"/>, for what needs one of those. Whatever it's used for moves this on too.
    /// </summary>
    public Random AsRandom => field ??= new Adapter(this);

    private sealed class Adapter(Randomness randomness) : Random(0)
    {
        private readonly Randomness randomness = randomness;

        private SeededRandom random => this.randomness.random;

        public override int Next() => Next(int.MaxValue);

        public override int Next(int maxValue) => this.random.Next(maxValue);

        public override int Next(int minValue, int maxValue) => minValue + Next(maxValue - minValue);

        public override float NextSingle() => this.random.NextSingle();

        public override double NextDouble() => this.random.NextSingle();

        public override void NextBytes(byte[] buffer) => NextBytes(buffer.AsSpan());

        public override void NextBytes(Span<byte> buffer)
        {
            for (var i = 0; i < buffer.Length; i++) buffer[i] = (byte)Next(256);
        }

        public override long NextInt64() => throw new NotSupportedException();

        public override long NextInt64(long maxValue) => throw new NotSupportedException();

        public override long NextInt64(long minValue, long maxValue) => throw new NotSupportedException();

        protected override double Sample() => NextDouble();
    }

    /// <summary>
    /// A normally distributed sample with mean 0 and standard deviation 1.
    /// </summary>
    /// <remarks>
    /// Box-Muller. One minus the first sample so that the logarithm is never of zero.
    /// </remarks>
    public float NextGaussian()
    {
        var u1 = 1 - this.random.NextSingle();
        var u2 = this.random.NextSingle();

        return float.Sqrt(-2 * float.Log(u1)) * float.Cos(float.Tau * u2);
    }

    /// <summary>
    /// A sample uniformly between <paramref name="min"/> and <paramref name="max"/>.
    /// </summary>
    public float NextBetween(float min, float max) => float.Lerp(min, max, this.random.NextSingle());

    /// <summary>
    /// One of <paramref name="items"/>, each as likely as any other.
    /// </summary>
    public T Pick<T>(IReadOnlyList<T> items) => items[this.random.Next(items.Count)];

    /// <summary>
    /// True with probability <paramref name="probability"/>.
    /// </summary>
    public bool Chance(float probability) => this.random.NextSingle() < probability;
}
