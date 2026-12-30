namespace Sab39.Sabpoles.Evolution.Genes;

/// <summary>
/// What one of the genes of a type of organ is: what values it can have, and how it's inherited.
/// </summary>
public sealed class GeneType(string name, GeneAttribute attribute)
{
    /// <summary>
    /// The standard deviation of how much every gene's dimorphism changes in each child.
    /// </summary>
    private const float DimorphismDriftSize = 0.02f;

    /// <summary>
    /// The name of the organ's property for it.
    /// </summary>
    public string Name { get; } = name;

    /// <inheritdoc cref="GeneAttribute.Min"/>
    public float Min { get; } = attribute.Min;

    /// <inheritdoc cref="GeneAttribute.Max"/>
    public float Max { get; } = attribute.Max;

    /// <inheritdoc cref="GeneAttribute.DriftSize"/>
    public float DriftSize { get; } = attribute.DriftSize;

    /// <inheritdoc cref="GeneAttribute.IsCircular"/>
    public bool IsCircular { get; } = attribute.IsCircular;

    /// <inheritdoc cref="GeneAttribute.HasDimorphism"/>
    public bool HasDimorphism { get; } = attribute.HasDimorphism;

    /// <inheritdoc cref="GeneAttribute.IgnoresMutability"/>
    public bool IgnoresMutability { get; } = attribute.IgnoresMutability;

    private float range => Max - Min;

    /// <summary>
    /// Whether this gene can have a value.
    /// </summary>
    public bool IsValid(Gene gene) => gene.Value >= Min && gene.Value <= Max && gene.Dimorphism is >= 0 and <= 1;

    /// <summary>
    /// Brings a value back into range: round the circle for a circular gene, clamped otherwise.
    /// </summary>
    public float Normalize(float value)
        => IsCircular ? Min + ((((value - Min) % range) + range) % range) : float.Clamp(value, Min, Max);

    /// <summary>
    /// The value <paramref name="t"/> of the way from <paramref name="a"/> to <paramref name="b"/>: the short way round for a circular gene.
    /// </summary>
    public float Lerp(float a, float b, float t)
    {
        if (!IsCircular) return float.Lerp(a, b, t);

        var offset = b - a;
        if (offset > range / 2) offset -= range;
        if (offset < -range / 2) offset += range;

        return Normalize(a + (offset * t));
    }

    /// <summary>
    /// How many times its usual drift two values have to be apart to count as being as different as could be.
    /// </summary>
    /// <remarks>
    /// Going by drift rather than by range, since not every gene has a range, and few ever use most of it.
    /// </remarks>
    private const float MostDrifts = 20;

    /// <summary>
    /// How different two values are, from 0 for the same to 1 for as different as could be: the short way round for a circular gene.
    /// </summary>
    /// <param name="a">One value.</param>
    /// <param name="b">The other.</param>
    /// <param name="driftSize">The standard deviation of how much it changes in each child.</param>
    public float GetDifference(float a, float b, float driftSize)
    {
        var offset = float.Abs(b - a);
        if (IsCircular) offset = float.Min(offset, range - offset);

        // One that never drifts can only be different because of a mutation, which counts already.
        return driftSize > 0 ? float.Min(1, offset / (driftSize * MostDrifts)) : 0;
    }

    /// <summary>
    /// What a child gets from two parents that both have this gene, before any drift.
    /// </summary>
    /// <remarks>
    /// One parent is picked at random, and the child gets a value from the midpoint, at a dimorphism of 0, to exactly that parent's, at 1. The
    /// dimorphism is the midpoint of both parents', give or take a little. Dimorphism itself is always inherited as the midpoint.
    /// </remarks>
    /// <param name="mother">The mother's.</param>
    /// <param name="father">The father's.</param>
    /// <param name="dimorphismSpread">See <see cref="InheritanceSettings.DimorphismSpread"/>.</param>
    /// <param name="random">Where every bit of chance comes from.</param>
    public Gene Blend(Gene mother, Gene father, float dimorphismSpread, Random random)
    {
        var dimorphism = float.Lerp(mother.Dimorphism, father.Dimorphism, 0.5f);
        if (!HasDimorphism) return new(Lerp(mother.Value, father.Value, 0.5f), dimorphism);

        var lean = float.Clamp(dimorphism + (random.NextGaussian() * dimorphismSpread), 0, 1);
        var (picked, other) = random.NextSingle() < 0.5f ? (mother, father) : (father, mother);

        return new(Lerp(other.Value, picked.Value, 0.5f + (lean / 2)), dimorphism);
    }

    /// <summary>
    /// A gene changed a little at random, as it is in every child.
    /// </summary>
    /// <param name="gene">The gene as it was inherited.</param>
    /// <param name="driftSize">The standard deviation of the change.</param>
    /// <param name="mutability">What to multiply the size of the change by.</param>
    /// <param name="random">Where every bit of chance comes from.</param>
    public Gene Drift(Gene gene, float driftSize, float mutability, Random random)
    {
        var value = Normalize(gene.Value + (random.NextGaussian() * driftSize * (IgnoresMutability ? 1 : mutability)));
        if (!HasDimorphism) return gene with { Value = value };

        return new(value, float.Clamp(gene.Dimorphism + (random.NextGaussian() * DimorphismDriftSize * mutability), 0, 1));
    }
}
