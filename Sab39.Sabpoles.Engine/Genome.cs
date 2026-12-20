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

    private Genome(ImmutableArray<float> values, BrainBlueprint brain)
    {
        this.values = values;
        Brain = brain;
    }

    public float this[GeneDescriptor gene] => this.values[Genes.All.IndexOf(gene)];

    public float Hue => this[Genes.Hue];
    public float AdultRadius => this[Genes.AdultRadius];
    public float GrowthRate => this[Genes.GrowthRate];

    public BrainBlueprint Brain { get; }

    /// <summary>
    /// A genome for the starting population, built gene by gene, with the starting brain.
    /// </summary>
    public static Genome Create(Func<GeneDescriptor, float> valueOf)
        => new([.. Genes.All.Select(gene => gene.Normalize(valueOf(gene)))], BrainBlueprint.Starting);

    /// <summary>
    /// A child's genome: the midpoint of its parents' values for every gene and every brain weight,
    /// then mutated.
    /// </summary>
    /// <remarks>
    /// Fully blended, for want of anything else yet: how much a characteristic is inherited from one
    /// parent rather than blended is meant to evolve, and how that's represented is still open.
    ///
    /// The brains crossed are what each parent passes on, from <see cref="Brain.Seed"/> - somewhere
    /// between what it was born with and what it has learned - rather than its own blueprint.
    /// </remarks>
    public static Genome Cross(Genome mother, BrainBlueprint motherBrain, Genome father, BrainBlueprint fatherBrain)
        => new(
            [.. Genes.All.Select(gene => gene.Mutate(gene.Midpoint(mother[gene], father[gene])))],
            BrainBlueprint.Cross(motherBrain, fatherBrain));

    /// <summary>
    /// How different two genomes' scalar genes are, from 0 for identical to 1 for as far apart as
    /// every gene can be.
    /// </summary>
    /// <remarks>
    /// The brain isn't counted.
    /// </remarks>
    public float DistanceTo(Genome other)
        => Genes.All.Average(gene => gene.NormalizedDifference(this[gene], other[gene]));
}
