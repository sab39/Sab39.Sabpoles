namespace Sab39.Sabpoles.Engine;

/// <summary>
/// How many there are of each of a range of whole numbers, such as how many sabpoles are of each generation.
/// </summary>
public sealed class Tally
{
    private readonly int[] counts;

    private Tally(int lowest, int[] counts)
    {
        Lowest = lowest;
        this.counts = counts;
        Total = counts.Sum();
    }

    public static Tally Of(IReadOnlyCollection<int> values)
    {
        if (values.Count == 0) return new(0, []);

        var (lowest, highest) = (values.Min(), values.Max());
        var counts = new int[highest - lowest + 1];
        foreach (var value in values) counts[value - lowest]++;

        return new(lowest, counts);
    }

    /// <summary>
    /// The lowest number, then how many there are of it and each one after it, or nothing if there's nothing here.
    /// </summary>
    internal int[] ToNumbers() => Total == 0 ? [] : [Lowest, .. this.counts];

    internal static Tally FromNumbers(int[] numbers) => numbers is [var lowest, .. var counts] ? new(lowest, counts) : new(0, []);

    /// <summary>
    /// The lowest number there's any of, or 0 if there's nothing here.
    /// </summary>
    public int Lowest { get; }

    /// <summary>
    /// The highest number there's any of, or 0 if there's nothing here.
    /// </summary>
    public int Highest => Lowest + int.Max(0, this.counts.Length - 1);

    /// <summary>
    /// How many there are altogether.
    /// </summary>
    public int Total { get; }

    /// <summary>
    /// How many there are of a number.
    /// </summary>
    public int this[int value] => value >= Lowest && value - Lowest < this.counts.Length ? this.counts[value - Lowest] : 0;

    /// <summary>
    /// The number that as many are above as below, or 0 if there's nothing here.
    /// </summary>
    public int Median
    {
        get
        {
            var before = 0;
            for (var i = 0; i < this.counts.Length; i++)
            {
                before += this.counts[i];
                if (before > Total / 2) return Lowest + i;
            }

            return 0;
        }
    }

    /// <summary>
    /// How many are below a point on the scale, counting each number as spread evenly from itself up to the
    /// next.
    /// </summary>
    public float CountBelow(float point)
    {
        var count = 0f;
        for (var i = 0; i < this.counts.Length; i++) count += this.counts[i] * float.Clamp(point - (Lowest + i), 0, 1);

        return count;
    }
}
