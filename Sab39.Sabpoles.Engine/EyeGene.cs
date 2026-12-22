using System.Collections.Immutable;

using Sab39.Sabpoles.Engine.Brains;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One eye as inherited: the input node it feeds, and its genes, one value per entry in
/// <see cref="EyeGenes.Set"/>.
/// </summary>
/// <remarks>
/// Part of the brain's blueprint, since an eye is an input node and splits as one. The typed
/// values are read out once, since vision reads them for everything in view.
/// </remarks>
public sealed class EyeGene
{
    public EyeGene(NodeId id, ImmutableArray<float> values)
    {
        Id = id;
        Values = values;

        Direction = this[EyeGenes.Direction];
        FieldOfView = this[EyeGenes.FieldOfView];
        Range = this[EyeGenes.Range];
        Rods = this[EyeGenes.Rods];
        Cones = this[EyeGenes.Cones];
        ConeHue = this[EyeGenes.ConeHue];
        ConeHueWidth = this[EyeGenes.ConeHueWidth];
    }

    public NodeId Id { get; }

    public ImmutableArray<float> Values { get; }

    public float this[GeneDescriptor gene] => Values[EyeGenes.Set.IndexOf(gene)];

    public float Direction { get; }
    public float FieldOfView { get; }
    public float Range { get; }
    public float Rods { get; }
    public float Cones { get; }
    public float ConeHue { get; }
    public float ConeHueWidth { get; }

    /// <summary>
    /// One half of this eye split in two: the same in every way but seeing half as much, its rods
    /// and cones each half as strong, so the two halves together see what it did.
    /// </summary>
    public EyeGene Halved(NodeId id)
        => new(id, [.. EyeGenes.Set.All.Select((gene, index) => IsSensitivity(gene) ? Values[index] / 2 : Values[index])]);

    /// <summary>
    /// Two halves of a split eye made one again, the reverse of <see cref="Halved"/>: rods and cones
    /// added together, and every other gene the midpoint of the two.
    /// </summary>
    public static EyeGene Merged(NodeId id, EyeGene first, EyeGene second)
        => new(id, [
            .. EyeGenes.Set.All.Select((gene, index) => IsSensitivity(gene)
                ? gene.Normalize(first.Values[index] + second.Values[index])
                : gene.Midpoint(first.Values[index], second.Values[index])),
        ]);

    private static bool IsSensitivity(GeneDescriptor gene) => gene == EyeGenes.Rods || gene == EyeGenes.Cones;

    /// <summary>
    /// A child's eye, from the same eye in each parent: see <see cref="GeneSet.Cross"/>.
    /// </summary>
    public static EyeGene Cross(EyeGene mother, EyeGene father) => new(mother.Id, EyeGenes.Set.Cross(mother.Values, father.Values));

    /// <summary>
    /// How different each gene is from the same eye's in another, scaled by its range.
    /// </summary>
    public IEnumerable<float> Differences(EyeGene other) => EyeGenes.Set.Differences(Values, other.Values);
}
