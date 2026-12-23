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

    internal Genome(ImmutableArray<float> values, BrainBlueprint brain, int generation)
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

    public float this[GeneDescriptor gene] => this.values[Genes.Set.IndexOf(gene)];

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
    public static Genome Create(Func<GeneDescriptor, float> valueOf) => new(Genes.Set.Create(valueOf), BrainBlueprint.Starting, 0);

    /// <summary>
    /// A child's genome: every trait inherited as its dimorphism gene says, every dimorphism gene the
    /// midpoint of the parents', then everything mutated; and the brain crossed.
    /// </summary>
    /// <remarks>
    /// See <see cref="GeneSet.Cross"/> for the scalar genes and <see cref="BrainBlueprint.Cross"/>
    /// for the brain and eyes. The brains crossed are what
    /// each parent passes on, from <see cref="Brain.Seed"/> - somewhere between what it was born
    /// with and what it has learned - rather than its own blueprint.
    /// </remarks>
    public static Genome Cross(Genome mother, BrainBlueprint motherBrain, Genome father, BrainBlueprint fatherBrain)
        => new(
            Genes.Set.Cross(mother.values, father.values),
            BrainBlueprint.Cross(motherBrain, fatherBrain),
            int.Max(mother.Generation, father.Generation) + 1);

    /// <summary>
    /// How different two would-be parents are, from 0 for identical, given the brains each would pass
    /// on.
    /// </summary>
    /// <remarks>
    /// Added up over every inherited number alike: each scalar gene, scaled by its range, and each
    /// brain weight and eye gene, and anything only one of them has, as
    /// <see cref="BrainBlueprint.Differences"/> scales them. Added up rather than averaged, so that a
    /// difference counts the same in a small brain as in a big one.
    ///
    /// The brains are the ones the parents would pass on, from <see cref="Brain.Seed"/>, partway
    /// between birth and what they have learned, so that similar "personalities" are more
    /// compatible. To revisit.
    /// </remarks>
    public static float Distance(Genome first, BrainBlueprint firstBrain, Genome second, BrainBlueprint secondBrain)
        => Genes.Set.Differences(first.values, second.values).Concat(firstBrain.Differences(secondBrain)).Sum();
}
