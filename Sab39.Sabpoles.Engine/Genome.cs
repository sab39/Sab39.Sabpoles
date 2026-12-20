using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What a sabpole inherited: fixed for its whole life.
/// </summary>
/// <remarks>
/// One value per entry in <see cref="Genes.All"/>, in the same order. Only scalar genes so far; the
/// brain's blueprint joins them when there is a brain.
/// </remarks>
public sealed class Genome
{
    private readonly ImmutableArray<float> values;

    private Genome(ImmutableArray<float> values) => this.values = values;

    public float this[GeneDescriptor gene] => this.values[Genes.All.IndexOf(gene)];

    public float Hue => this[Genes.Hue];
    public float AdultRadius => this[Genes.AdultRadius];
    public float GrowthRate => this[Genes.GrowthRate];

    /// <summary>
    /// A genome for the starting population, built gene by gene.
    /// </summary>
    public static Genome Create(Func<GeneDescriptor, float> valueOf)
        => new([.. Genes.All.Select(gene => gene.Normalize(valueOf(gene)))]);

    /// <summary>
    /// A child's genome: the midpoint of its parents' values for every gene, then mutated.
    /// </summary>
    /// <remarks>
    /// Fully blended, for want of anything else yet: how much a characteristic is inherited from one
    /// parent rather than blended is meant to evolve, and how that's represented is still open.
    /// </remarks>
    public static Genome Cross(Genome mother, Genome father)
        => new([.. Genes.All.Select(gene => gene.Mutate(gene.Midpoint(mother[gene], father[gene])))]);

    /// <summary>
    /// How different two genomes are, from 0 for identical to 1 for as far apart as every gene can
    /// be.
    /// </summary>
    public float DistanceTo(Genome other)
        => Genes.All.Average(gene => gene.NormalizedDifference(this[gene], other[gene]));
}
