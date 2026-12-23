using System.Collections.Immutable;

using Sab39.Sabpoles.Engine.Brains;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One eye as inherited: where it looks, how strong its rods are, and its cones.
/// </summary>
/// <remarks>
/// Part of the brain's blueprint, since its rods and each of its cones are inputs to the brain. Its
/// values are one per entry in <see cref="EyeGenes.Set"/>. The typed ones are read out once, since
/// vision reads them for everything in view.
/// </remarks>
public sealed class EyeGene
{
    public EyeGene(NeuronId id, ImmutableArray<float> values, ImmutableArray<ConeGene> cones)
    {
        Id = id;
        Values = values;
        Cones = cones;

        Direction = this[EyeGenes.Direction];
        FieldOfView = this[EyeGenes.FieldOfView];
        Range = this[EyeGenes.Range];
        Rods = this[EyeGenes.Rods];

        Sensors = [new($"{id}R"), .. cones.Select(cone => new NeuronId($"{id}{cone.Name}"))];
    }

    public NeuronId Id { get; }

    public ImmutableArray<float> Values { get; }

    public ImmutableArray<ConeGene> Cones { get; }

    /// <summary>
    /// The inputs it feeds: its rods, then each of its cones in the order of <see cref="Cones"/>.
    /// </summary>
    public ImmutableArray<NeuronId> Sensors { get; }

    public float this[GeneDescriptor gene] => Values[EyeGenes.Set.IndexOf(gene)];

    public float Direction { get; }
    public float FieldOfView { get; }
    public float Range { get; }
    public float Rods { get; }

    /// <summary>
    /// The same eye under another name.
    /// </summary>
    public EyeGene Renamed(NeuronId id) => new(id, Values, Cones);

    /// <summary>
    /// One half of this eye split in two: the same in every way but seeing half as much, its rods
    /// and cones each half as strong, so the two halves together see what it did.
    /// </summary>
    public EyeGene Halved(NeuronId id)
        => new(
            id,
            [.. EyeGenes.Set.All.Select((gene, index) => gene == EyeGenes.Rods ? Values[index] / 2 : Values[index])],
            [.. Cones.Select(cone => cone.Halved())]);

    /// <summary>
    /// Two halves of a split eye made one again, the reverse of <see cref="Halved"/>: rods and cones
    /// added together, and every other gene the midpoint of the two. A cone only one has is kept.
    /// </summary>
    public static EyeGene Merged(NeuronId id, EyeGene first, EyeGene second)
        => new(
            id,
            [
                .. EyeGenes.Set.All.Select((gene, index) => gene == EyeGenes.Rods
                    ? gene.Normalize(first.Values[index] + second.Values[index])
                    : gene.Midpoint(first.Values[index], second.Values[index])),
            ],
            [.. Matched(first, second).Select(pair => (pair.First, pair.Second) switch
            {
                ({ } a, { } b) => ConeGene.Merged(a, b),
                var (a, b) => (a ?? b)!,
            })]);

    /// <summary>
    /// A child's eye, from the same eye in each parent: see <see cref="GeneSet.Cross"/>. A cone only
    /// one parent has is kept, just as that parent has it, or not, as <paramref name="keep"/> says.
    /// </summary>
    public static EyeGene Cross(EyeGene mother, EyeGene father, Func<bool> keep)
        => new(
            mother.Id,
            EyeGenes.Set.Cross(mother.Values, father.Values),
            [.. Matched(mother, father).SelectMany<(ConeGene? First, ConeGene? Second), ConeGene>(pair => (pair.First, pair.Second) switch
            {
                ({ } a, { } b) => [ConeGene.Cross(a, b)],
                var (a, b) => keep() ? [(a ?? b)!] : [],
            })]);

    /// <summary>
    /// How different each gene is from the same eye's in another, scaled by its range. A cone only
    /// one has counts as <see cref="FixedForNow.StructuralDifference"/> and how strong it is.
    /// </summary>
    public IEnumerable<float> Differences(EyeGene other)
        => EyeGenes.Set.Differences(Values, other.Values).Concat(Matched(this, other).SelectMany(pair => (pair.First, pair.Second) switch
        {
            ({ } a, { } b) => ConeGenes.Set.Differences(a.Values, b.Values),
            var (a, b) => [FixedForNow.StructuralDifference + ConeGenes.Strength.NormalizedDifference(0, (a ?? b)!.Strength)],
        }));

    /// <summary>
    /// Two eyes' cones matched up by name, with null for whichever doesn't have one the other does.
    /// </summary>
    private static IEnumerable<(ConeGene? First, ConeGene? Second)> Matched(EyeGene first, EyeGene second)
        => first.Cones
            .Select(cone => ((ConeGene?)cone, second.Cones.FirstOrDefault(other => other.Name == cone.Name)))
            .Concat(second.Cones
                .Where(cone => first.Cones.All(other => other.Name != cone.Name))
                .Select(cone => ((ConeGene?)null, (ConeGene?)cone)));
}

/// <summary>
/// One of an eye's cones as inherited: its name within the eye, such as <c>1C</c>, and its genes, one
/// value per entry in <see cref="ConeGenes.Set"/>.
/// </summary>
public sealed class ConeGene
{
    public ConeGene(string name, ImmutableArray<float> values)
    {
        Name = name;
        Values = values;

        Strength = this[ConeGenes.Strength];
        Hue = this[ConeGenes.Hue];
        HueWidth = this[ConeGenes.HueWidth];
    }

    public string Name { get; }

    public ImmutableArray<float> Values { get; }

    public float this[GeneDescriptor gene] => Values[ConeGenes.Set.IndexOf(gene)];

    public float Strength { get; }
    public float Hue { get; }
    public float HueWidth { get; }

    public ConeGene Halved()
        => new(Name, [.. ConeGenes.Set.All.Select((gene, index) => gene == ConeGenes.Strength ? Values[index] / 2 : Values[index])]);

    public static ConeGene Merged(ConeGene first, ConeGene second)
        => new(first.Name, [
            .. ConeGenes.Set.All.Select((gene, index) => gene == ConeGenes.Strength
                ? gene.Normalize(first.Values[index] + second.Values[index])
                : gene.Midpoint(first.Values[index], second.Values[index])),
        ]);

    public static ConeGene Cross(ConeGene mother, ConeGene father) => new(mother.Name, ConeGenes.Set.Cross(mother.Values, father.Values));
}
