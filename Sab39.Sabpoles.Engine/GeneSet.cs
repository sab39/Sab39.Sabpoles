using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// A set of scalar genes: some traits, and a dimorphism gene for each, in the order their values
/// are stored in.
/// </summary>
/// <remarks>
/// The genome's own genes are one set and each eye's are another, so both inherit, mutate and
/// compare the same way.
/// </remarks>
public sealed class GeneSet
{
    private readonly FrozenDictionary<GeneDescriptor, GeneDescriptor> dimorphisms;
    private readonly FrozenDictionary<GeneDescriptor, int> indices;

    public GeneSet(ImmutableArray<GeneDescriptor> traits)
    {
        Traits = traits;
        this.dimorphisms = traits.ToFrozenDictionary(trait => trait, trait => new GeneDescriptor($"{trait.Name}Dimorphism", 0, 1, 0.02f));
        All = [.. traits, .. traits.Select(trait => this.dimorphisms[trait])];
        this.indices = All.Select((gene, index) => (gene, index)).ToFrozenDictionary(pair => pair.gene, pair => pair.index);
    }

    /// <summary>
    /// The genes that are characteristics in their own right, as opposed to dimorphism genes.
    /// </summary>
    public ImmutableArray<GeneDescriptor> Traits { get; }

    /// <summary>
    /// Every gene in the set: the traits, then their dimorphism genes in the same order.
    /// </summary>
    public ImmutableArray<GeneDescriptor> All { get; }

    /// <summary>
    /// A trait's dimorphism gene: how far, from 0 to 1, a child gets that trait from one parent
    /// picked at random rather than the midpoint of both.
    /// </summary>
    /// <remarks>
    /// At 0 the child gets the midpoint; at 1, exactly the picked parent's value; between, a
    /// weighted average, so 0.5 is 75/25 towards the picked parent. See <see cref="Cross"/>.
    /// </remarks>
    public GeneDescriptor DimorphismOf(GeneDescriptor trait) => this.dimorphisms[trait];

    public bool IsDimorphism(GeneDescriptor gene) => !this.dimorphisms.ContainsKey(gene);

    /// <summary>
    /// Where a gene's value is kept, in values laid out as <see cref="All"/> is.
    /// </summary>
    public int IndexOf(GeneDescriptor gene) => this.indices[gene];

    /// <summary>
    /// Values built gene by gene, each brought into its range.
    /// </summary>
    public ImmutableArray<float> Create(Func<GeneDescriptor, float> valueOf) => [.. All.Select(gene => gene.Normalize(valueOf(gene)))];

    /// <summary>
    /// A child's values: every trait inherited as its dimorphism gene says, every dimorphism gene
    /// the midpoint of the parents', then everything mutated.
    /// </summary>
    /// <remarks>
    /// For each trait separately, one parent is picked at random, and the child gets a weighted
    /// average leaning towards that parent: the parents' blended dimorphism value, plus a little
    /// noise of <see cref="WorldRules.DimorphismSpread"/>, of the way from the midpoint to the
    /// picked parent's value. So a dimorphism of 0.5 averages a 75/25 split, but each trait in each
    /// child splits a little differently.
    ///
    /// Dimorphism genes themselves are blended, with no dimorphism of their own.
    ///
    /// Something that can be absent, and that only one parent has, is all or nothing instead, as
    /// <paramref name="keep"/> says.
    /// </remarks>
    public ImmutableArray<float> Cross(World world, ImmutableArray<float> mother, ImmutableArray<float> father, Func<bool> keep, float mutability)
        => [.. All.Select(gene => gene.Mutate(world, Inherit(world, gene, mother, father, keep), gene == Genes.Mutability ? 1 : mutability))];

    /// <summary>
    /// How many things that can be absent only the first of two sets of values has, and only the second.
    /// </summary>
    public (int First, int Second) OnlyIn(ImmutableArray<float> first, ImmutableArray<float> second)
        => (
            All.Index().Count(gene => !gene.Item.IsAbsent(first[gene.Index]) && gene.Item.IsAbsent(second[gene.Index])),
            All.Index().Count(gene => gene.Item.IsAbsent(first[gene.Index]) && !gene.Item.IsAbsent(second[gene.Index])));

    private float Inherit(World world, GeneDescriptor gene, ImmutableArray<float> mother, ImmutableArray<float> father, Func<bool> keep)
    {
        var index = IndexOf(gene);
        if (IsDimorphism(gene)) return gene.Midpoint(mother[index], father[index]);

        // Something only one parent has isn't blended with nothing: the child has it as that parent does,
        // or not at all.
        if (gene.IsAbsent(mother[index]) != gene.IsAbsent(father[index]))
        {
            return keep() ? float.Max(mother[index], father[index]) : 0;
        }

        var dimorphism = DimorphismOf(gene);
        var dimorphismIndex = IndexOf(dimorphism);
        var lean = dimorphism.Midpoint(mother[dimorphismIndex], father[dimorphismIndex]) + (world.Randomness.NextGaussian() * world.Rules.DimorphismSpread);

        var (picked, other) = world.Randomness.Chance(0.5f) ? (mother, father) : (father, mother);

        // From the midpoint, at a lean of 0, to the picked parent's value, at a lean of 1.
        return gene.Lerp(other[index], picked[index], 0.5f + (float.Clamp(lean, 0, 1) / 2));
    }

    /// <summary>
    /// How different each gene is between two sets of values, scaled by its range, one value per
    /// gene. Something only one has at all counts as <see cref="FixedForNow.StructuralDifference"/> more.
    /// </summary>
    public IEnumerable<float> Differences(World world, ImmutableArray<float> first, ImmutableArray<float> second)
        => All.Select((gene, index) => gene.NormalizedDifference(first[index], second[index])
            + (gene.IsAbsent(first[index]) != gene.IsAbsent(second[index]) ? world.FixedForNow.StructuralDifference : 0));
}
