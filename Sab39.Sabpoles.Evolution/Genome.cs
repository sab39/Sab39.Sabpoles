using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// Everything it takes to make a sabpole again: its mutations, and a value for every gene of its body and every organ in it.
/// </summary>
/// <remarks>
/// It keeps the genes of an organ that's only missing because the mutation that adds it is dormant, but not of one that a mutation has removed.
/// So if that's ever gained again, it starts from scratch.
/// </remarks>
/// <param name="mutations">Its mutations.</param>
/// <param name="genes">Values for its genes. Any that are missing start as the mutation that adds the organ says.</param>
/// <param name="dormantGenes">Genes for organs that it would have, if only what a mutation applies to were there. They don't drift.</param>
public sealed class Genome(MutationSet mutations, IReadOnlyDictionary<GeneId, Gene>? genes = null, IEnumerable<InheritedGene>? dormantGenes = null)
{
    public MutationSet Mutations { get; } = mutations;

    public ImmutableDictionary<GeneId, Gene> Genes { get; } = genes?.ToImmutableDictionary() ?? [];

    public ImmutableArray<InheritedGene> DormantGenes { get; } = [.. dormantGenes ?? []];
}
