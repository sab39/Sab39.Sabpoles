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

        HasRods = !EyeGenes.Rods.IsAbsent(Rods);
        Sensors = [.. HasRods ? [RodsId] : Array.Empty<NeuronId>(), .. cones.Select(IdOf)];
    }

    public NeuronId Id { get; }

    public ImmutableArray<float> Values { get; }

    public ImmutableArray<ConeGene> Cones { get; }

    /// <summary>
    /// The inputs it feeds: its rods if it has any, then each of its cones in the order of <see cref="Cones"/>.
    /// </summary>
    public ImmutableArray<NeuronId> Sensors { get; }

    public float this[GeneDescriptor gene] => Values[EyeGenes.Set.IndexOf(gene)];

    public float Direction { get; }
    public float FieldOfView { get; }
    public float Range { get; }
    public float Rods { get; }

    public bool HasRods { get; }

    /// <summary>
    /// What its rods are called, whether or not it has any.
    /// </summary>
    public NeuronId RodsId => new($"{Id}R");

    /// <summary>
    /// What one of its cones is called as an input to the brain.
    /// </summary>
    public NeuronId IdOf(ConeGene cone) => new($"{Id}{cone.Name}");

    /// <summary>
    /// A newly evolved eye, without any rods or cones yet. It can look any way, but the closer to straight
    /// ahead the likelier: see <see cref="FixedForNow.NewEyeFocus"/>.
    /// </summary>
    public static EyeGene Create(World world, NeuronId id)
    {
        var side = world.Randomness.Chance(0.5f) ? 1 : -1;
        var direction = EyeGenes.Direction.Normalize(side * float.Pow(world.Randomness.NextSingle(), world.FixedForNow.NewEyeFocus) * EyeGenes.Direction.Range / 2);

        return new(
            id,
            EyeGenes.Set.Create(gene => gene switch
            {
                _ when gene == EyeGenes.Direction => direction,
                _ when gene == EyeGenes.FieldOfView => world.FixedForNow.NewEyeFieldOfView,
                _ when gene == EyeGenes.Range => world.FixedForNow.NewEyeRange,
                _ when gene == EyeGenes.Rods => 0,
                _ => world.FixedForNow.NewDimorphism,
            }),
            []);
    }

    /// <summary>
    /// The same eye with rods this strong, or none for 0.
    /// </summary>
    public EyeGene WithRods(float strength) => new(Id, Values.SetItem(EyeGenes.Set.IndexOf(EyeGenes.Rods), strength), Cones);

    public EyeGene WithCones(ImmutableArray<ConeGene> cones) => new(Id, Values, cones);

    /// <summary>
    /// The same eye without its rods or one of its cones.
    /// </summary>
    public EyeGene Without(NeuronId sensor) => sensor == RodsId ? WithRods(0) : WithCones([.. Cones.Where(cone => IdOf(cone) != sensor)]);

    /// <summary>
    /// The same eye under another name.
    /// </summary>
    public EyeGene Renamed(NeuronId id) => new(id, Values, Cones);

    /// <summary>
    /// One half of this eye split in two: the same in every way but seeing half as much, its rods
    /// and cones each half as strong, so the two halves together see what it did.
    /// </summary>
    /// <remarks>
    /// Except that neither half's can be weaker than the weakest there can be.
    /// </remarks>
    public EyeGene Halved(NeuronId id)
        => new(
            id,
            [.. EyeGenes.Set.All.Select((gene, index) => gene == EyeGenes.Rods ? gene.Normalize(Values[index] / 2) : Values[index])],
            [.. Cones.Select(cone => cone.Halved(cone.Name))]);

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
                ({ } a, { } b) => ConeGene.Merged(a.Name, a, b),
                var (a, b) => (a ?? b)!,
            })]);

    /// <summary>
    /// A child's eye, from the same eye in each parent: see <see cref="GeneSet.Cross"/>. Rods or a cone only
    /// one parent has are kept, just as that parent has it, or not, as <paramref name="keep"/> says.
    /// </summary>
    public static EyeGene Cross(World world, EyeGene mother, EyeGene father, Func<bool> keep, float mutability)
        => new(
            mother.Id,
            EyeGenes.Set.Cross(world, mother.Values, father.Values, keep, mutability),
            [.. Matched(mother, father).SelectMany<(ConeGene? First, ConeGene? Second), ConeGene>(pair => (pair.First, pair.Second) switch
            {
                ({ } a, { } b) => [ConeGene.Cross(world, a, b, keep, mutability)],
                var (a, b) => keep() ? [(a ?? b)!] : [],
            })]);

    /// <summary>
    /// How many rods and cones only the first of two eyes has, and only the second.
    /// </summary>
    public static (int First, int Second) OnlyIn(EyeGene first, EyeGene second)
    {
        var shared = first.Sensors.Intersect(second.Sensors).Count();
        return (first.Sensors.Length - shared, second.Sensors.Length - shared);
    }

    /// <summary>
    /// How different each gene is from the same eye's in another, scaled by its range. A cone only
    /// one has counts as <see cref="FixedForNow.StructuralDifference"/> and how strong it is.
    /// </summary>
    public IEnumerable<float> Differences(World world, EyeGene other)
        => EyeGenes.Set.Differences(world, Values, other.Values).Concat(Matched(this, other).SelectMany(pair => (pair.First, pair.Second) switch
        {
            ({ } a, { } b) => ConeGenes.Set.Differences(world, a.Values, b.Values),
            var (a, b) => [world.FixedForNow.StructuralDifference + ConeGenes.Strength.NormalizedDifference(0, (a ?? b)!.Strength)],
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
        HueRelativity = this[ConeGenes.HueRelativity];
    }

    /// <summary>
    /// A newly evolved cone: as likely as not near the plants' green and nearly absolute, and otherwise
    /// near the sabpole's own hue and nearly relative to it.
    /// </summary>
    /// <remarks>
    /// It can still be tuned to any hue, and be anywhere from absolute to relative, only much less often
    /// the further it is from that. See <see cref="FixedForNow.NewConeFocus"/>.
    /// </remarks>
    public static ConeGene Create(World world, string name, float ownHue)
    {
        float nearZero() => float.Pow(world.Randomness.NextSingle(), world.FixedForNow.NewConeFocus);

        var isRelative = world.Randomness.Chance(0.5f);
        var side = world.Randomness.Chance(0.5f) ? 1 : -1;
        var hue = (isRelative ? ownHue : world.Rules.PlantHue) + (side * nearZero() * ConeGenes.Hue.Range / 2);
        var off = nearZero();

        return new(name, ConeGenes.Set.Create(gene => gene switch
        {
            _ when gene == ConeGenes.Strength => world.FixedForNow.NewSensorStrength,
            _ when gene == ConeGenes.Hue => hue,
            _ when gene == ConeGenes.HueWidth => world.FixedForNow.NewConeHueWidth,
            _ when gene == ConeGenes.HueRelativity => isRelative ? 1 - off : off,
            _ => world.FixedForNow.NewDimorphism,
        }));
    }

    public string Name { get; }

    public ImmutableArray<float> Values { get; }

    public float this[GeneDescriptor gene] => Values[ConeGenes.Set.IndexOf(gene)];

    public float Strength { get; }
    public float Hue { get; }
    public float HueWidth { get; }
    public float HueRelativity { get; }

    /// <summary>
    /// The same cone under another name.
    /// </summary>
    public ConeGene Renamed(string name) => new(name, Values);

    /// <summary>
    /// The same cone as it is for a child whose own hue is <paramref name="childHue"/>, from a parent
    /// whose own is <paramref name="parentHue"/>: shifted as far as it's relative to that.
    /// </summary>
    public ConeGene Shifted(float parentHue, float childHue)
        => new(Name, Values.SetItem(
            ConeGenes.Set.IndexOf(ConeGenes.Hue),
            ConeGenes.Hue.Normalize(Hue + (HueRelativity * Genes.Hue.Offset(parentHue, childHue)))));

    /// <summary>
    /// One half of this cone split in two: the same but half as strong, though never weaker than the
    /// weakest there can be.
    /// </summary>
    public ConeGene Halved(string name)
        => new(name, [.. ConeGenes.Set.All.Select((gene, index) => gene == ConeGenes.Strength ? gene.Normalize(Values[index] / 2) : Values[index])]);

    public static ConeGene Merged(string name, ConeGene first, ConeGene second)
        => new(name, [
            .. ConeGenes.Set.All.Select((gene, index) => gene == ConeGenes.Strength
                ? gene.Normalize(first.Values[index] + second.Values[index])
                : gene.Midpoint(first.Values[index], second.Values[index])),
        ]);

    public static ConeGene Cross(World world, ConeGene mother, ConeGene father, Func<bool> keep, float mutability)
        => new(mother.Name, ConeGenes.Set.Cross(world, mother.Values, father.Values, keep, mutability));
}
