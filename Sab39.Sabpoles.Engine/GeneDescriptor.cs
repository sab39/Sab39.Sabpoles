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
public sealed class GeneDescriptor(string name, float min, float max, float mutationSize, bool isCircular = false, float? smallest = null, bool comesAndGoes = true, float? beforeItExisted = null)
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
    /// For a gene for something a sabpole can be without, the smallest it can be if it's there at all.
    /// Null for any other gene.
    /// </summary>
    /// <remarks>
    /// Nothing between zero, for not having it, and this. So going from none to some is a leap, rare
    /// and big enough to matter, rather than something that everyone drifts into.
    /// </remarks>
    public float? Smallest { get; } = smallest;

    /// <summary>
    /// For a gene for something a sabpole can be without, whether mutating the gene can gain or lose it.
    /// False if something else decides that.
    /// </summary>
    public bool ComesAndGoes { get; } = comesAndGoes;

    /// <summary>
    /// What a genome saved before there was any such gene counts as having, or null if every genome has to say.
    /// </summary>
    public float? BeforeItExisted { get; } = beforeItExisted;

    /// <summary>
    /// Whether <paramref name="value"/> means not having what this gene is for at all.
    /// </summary>
    public bool IsAbsent(float value) => Smallest is not null && value <= 0;

    /// <summary>
    /// Whether this gene can have a value.
    /// </summary>
    public bool IsValid(float value) => value >= Min && value <= Max && (IsAbsent(value) || value >= (Smallest ?? Min));

    /// <summary>
    /// Brings a value back into range: round the circle for a circular gene, clamped otherwise.
    /// </summary>
    public float Normalize(float value)
        => IsCircular
            ? Min + ((((value - Min) % Range) + Range) % Range)
            : IsAbsent(value) ? 0 : float.Clamp(value, Smallest ?? Min, Max);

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
    /// How far it is from <paramref name="a"/> to <paramref name="b"/>, negative for down: the short way
    /// round for a circular gene.
    /// </summary>
    public float Offset(float a, float b)
    {
        var offset = b - a;
        if (!IsCircular) return offset;

        if (offset > Range / 2) return offset - Range;
        return offset < -Range / 2 ? offset + Range : offset;
    }

    /// <summary>
    /// The value <paramref name="t"/> of the way from <paramref name="a"/> to <paramref name="b"/>:
    /// the short way round for a circular gene.
    /// </summary>
    public float Lerp(float a, float b, float t) => IsCircular ? Normalize(a + (Offset(a, b) * t)) : float.Lerp(a, b, t);

    /// <summary>
    /// A value after mutation: a little more or less, and for something that can be absent, now and
    /// then gained at its smallest or lost altogether. All of it is less, and less likely, the lower
    /// <paramref name="mutability"/> is: see <see cref="Genes.Mutability"/>.
    /// </summary>
    public float Mutate(World world, float value, float mutability)
    {
        if (Smallest is not { } smallest) return Normalize(value + (world.Randomness.NextGaussian() * MutationSize * mutability));

        if (IsAbsent(value)) return ComesAndGoes && world.Randomness.Chance(world.FixedForNow.GainChance * mutability) ? smallest : 0;

        return ComesAndGoes && world.Randomness.Chance(world.FixedForNow.LossChance * mutability)
            ? 0
            : float.Clamp(value + (world.Randomness.NextGaussian() * MutationSize * mutability), smallest, Max);
    }
}
