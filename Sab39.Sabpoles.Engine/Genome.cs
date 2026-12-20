using System.Collections.Immutable;

using Sab39.Sabpoles.Engine.Brains;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What a sabpole inherited: fixed for its whole life.
/// </summary>
/// <remarks>
/// The scalar genes, one value per entry in <see cref="Genes.All"/> in the same order, and the
/// blueprint of the brain it was born with.
/// </remarks>
public sealed class Genome
{
    private readonly ImmutableArray<float> values;

    private Genome(ImmutableArray<float> values, BrainBlueprint brain, int generation)
    {
        this.values = values;
        Brain = brain;
        Generation = generation;
    }

    /// <summary>
    /// How many generations it is from the founders: 0 for a founder, and one more than the later
    /// of its parents for a child. Not a gene, just a record kept for watching.
    /// </summary>
    public int Generation { get; }

    public float this[GeneDescriptor gene] => this.values[Genes.All.IndexOf(gene)];

    public float Hue => this[Genes.Hue];
    public float AdultRadius => this[Genes.AdultRadius];
    public float GrowthRate => this[Genes.GrowthRate];
    public float EatingEfficiency => this[Genes.EatingEfficiency];
    public float MuscleStrength => this[Genes.MuscleStrength];
    public float TailLength => this[Genes.TailLength];

    public BrainBlueprint Brain { get; }

    /// <summary>
    /// A genome for the starting population, built gene by gene, with the starting brain.
    /// </summary>
    public static Genome Create(Func<GeneDescriptor, float> valueOf)
        => new([.. Genes.All.Select(gene => gene.Normalize(valueOf(gene)))], BrainBlueprint.Starting, 0);

    /// <summary>
    /// A child's genome: every trait inherited as its dimorphism gene says, every dimorphism gene and
    /// brain weight the midpoint of the parents', then everything mutated.
    /// </summary>
    /// <remarks>
    /// For each trait separately, one parent is picked at random, and the child gets a weighted
    /// average leaning towards that parent: the parents' blended dimorphism value, plus a little
    /// noise of <see cref="WorldRules.DimorphismSpread"/>, of the way from the midpoint to the
    /// picked parent's value. So a dimorphism of 0.5 averages a 75/25 split, but each trait in each
    /// child splits a little differently.
    ///
    /// Dimorphism genes themselves are blended, with no dimorphism of their own, and so is the
    /// brain. The brains crossed are what each parent passes on, from <see cref="Brain.Seed"/> -
    /// somewhere between what it was born with and what it has learned - rather than its own
    /// blueprint.
    /// </remarks>
    public static Genome Cross(Genome mother, BrainBlueprint motherBrain, Genome father, BrainBlueprint fatherBrain)
        => new(
            [.. Genes.All.Select(gene => gene.Mutate(Inherit(gene, mother, father)))],
            BrainBlueprint.Cross(motherBrain, fatherBrain),
            int.Max(mother.Generation, father.Generation) + 1);

    private static float Inherit(GeneDescriptor gene, Genome mother, Genome father)
    {
        if (Genes.IsDimorphism(gene)) return gene.Midpoint(mother[gene], father[gene]);

        var dimorphism = Genes.DimorphismOf(gene);
        var lean = dimorphism.Midpoint(mother[dimorphism], father[dimorphism]) + (Randomness.NextGaussian() * WorldRules.DimorphismSpread);

        var (picked, other) = Randomness.Chance(0.5f) ? (mother, father) : (father, mother);

        // From the midpoint, at a lean of 0, to the picked parent's value, at a lean of 1.
        return gene.Lerp(other[gene], picked[gene], 0.5f + (float.Clamp(lean, 0, 1) / 2));
    }

    /// <summary>
    /// How different two would-be parents are, from 0 for identical to 1 for as far apart as
    /// everything can be, given the brains each would pass on.
    /// </summary>
    /// <remarks>
    /// The average over every inherited number alike: each scalar gene, scaled by its range, and
    /// each brain bias and weight, as <see cref="BrainBlueprint.Differences"/> scales them. So the
    /// brain, being most of the numbers, is most of the distance.
    ///
    /// The brains are the ones the parents would pass on, from <see cref="Brain.Seed"/>, partway
    /// between birth and what they have learned, so that similar "personalities" are more
    /// compatible. To revisit.
    /// </remarks>
    public static float Distance(Genome first, BrainBlueprint firstBrain, Genome second, BrainBlueprint secondBrain)
        => Genes.All
            .Select(gene => gene.NormalizedDifference(first[gene], second[gene]))
            .Concat(firstBrain.Differences(secondBrain))
            .Average();
}
