namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What one scalar gene is: its name, the values it can take, and how much it mutates by.
/// </summary>
/// <remarks>
/// Everything that blends, mutates or compares genes does it through this, so adding a gene is
/// adding a descriptor and an accessor rather than touching any of that logic.
///
/// A class rather than a record so that two descriptors are never equal just because they happen to
/// describe the same numbers: a genome finds its slot for a gene by reference.
/// </remarks>
public sealed class GeneDescriptor(string name, float min, float max, float mutationSize, bool isCircular = false)
{
    public string Name { get; } = name;

    public float Min { get; } = min;
    public float Max { get; } = max;

    public float Range => Max - Min;

    /// <summary>
    /// The standard deviation of the change a single mutation makes.
    /// </summary>
    public float MutationSize { get; } = mutationSize;

    /// <summary>
    /// True for a gene whose range wraps around, such as a hue, where Max is the same as Min.
    /// </summary>
    public bool IsCircular { get; } = isCircular;

    /// <summary>
    /// Brings a value back into range: round the circle for a circular gene, clamped otherwise.
    /// </summary>
    public float Normalize(float value)
        => IsCircular
            ? Min + ((((value - Min) % Range) + Range) % Range)
            : float.Clamp(value, Min, Max);

    /// <summary>
    /// How far apart two values are: the short way round for a circular gene.
    /// </summary>
    public float Difference(float a, float b)
    {
        var difference = float.Abs(a - b);

        return IsCircular ? float.Min(difference, Range - difference) : difference;
    }

    /// <summary>
    /// How far apart two values are as a fraction of the furthest apart they could be, from 0 to 1.
    /// </summary>
    /// <remarks>
    /// Half the range for a circular gene, because going the short way round nothing is further
    /// away than the opposite side.
    /// </remarks>
    public float NormalizedDifference(float a, float b) => Difference(a, b) / (IsCircular ? Range / 2 : Range);

    /// <summary>
    /// The midpoint of two values: the short way round for a circular gene, so 350 and 10 blend to
    /// 0 rather than to 180.
    /// </summary>
    public float Midpoint(float a, float b) => Lerp(a, b, 0.5f);

    /// <summary>
    /// The value <paramref name="t"/> of the way from <paramref name="a"/> to <paramref name="b"/>:
    /// the short way round for a circular gene.
    /// </summary>
    public float Lerp(float a, float b, float t)
    {
        if (!IsCircular) return float.Lerp(a, b, t);

        var offset = b - a;
        if (offset > Range / 2) offset -= Range;
        if (offset < -Range / 2) offset += Range;

        return Normalize(a + (offset * t));
    }

    public float Mutate(float value) => Normalize(value + (Randomness.NextGaussian() * MutationSize));
}
