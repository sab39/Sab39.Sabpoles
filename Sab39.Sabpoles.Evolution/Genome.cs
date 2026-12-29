using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// Everything a sabpole inherited: its mutations, and a value for every gene of its body and every organ in it.
/// </summary>
/// <remarks>
/// It keeps the genes of an organ that's only missing because the mutation that adds it is dormant, but not of one that a mutation has removed.
/// So if that's ever gained again, it starts from scratch.
/// </remarks>
public sealed class Genome
{
    /// <param name="mutations">Its mutations.</param>
    /// <param name="genes">Values for its genes. Any that are missing start as the mutation that adds the organ says, and any it has no use for are left out.</param>
    /// <param name="dormantGenes">Genes that might be for organs it doesn't have. They count for ones it does have too, if <paramref name="genes"/> has no value.</param>
    public Genome(MutationSet mutations, IReadOnlyDictionary<GeneId, Gene>? genes = null, IReadOnlyCollection<InheritedGene>? dormantGenes = null)
    {
        var values = (dormantGenes ?? []).ToDictionary(gene => gene.Id, gene => gene.Gene);
        foreach (var (id, gene) in genes ?? ImmutableDictionary<GeneId, Gene>.Empty) values[id] = gene;

        BodyBuilder builder = new(mutations, values);

        Mutations = mutations;
        Genes = builder.Genes.ToImmutableDictionary();
        DormantGenes = [.. (dormantGenes ?? []).Where(gene => !Genes.ContainsKey(gene.Id) && !builder.IsRemoved(gene.Id.Organ) && gene.AddedBy.Any(builder.Dormant.Contains))];
    }

    public MutationSet Mutations { get; }

    /// <summary>
    /// The value of every gene of its body and every organ in it.
    /// </summary>
    public ImmutableDictionary<GeneId, Gene> Genes { get; }

    /// <summary>
    /// Genes for organs that it would have, if only what a mutation applies to were there. They don't drift.
    /// </summary>
    public ImmutableArray<InheritedGene> DormantGenes { get; }

    /// <summary>
    /// The same with one more mutation. Every gene stays as it was, and those of any new organ start as the mutation says.
    /// </summary>
    /// <remarks>
    /// See also <see cref="Sabpole.With"/>, which allows for the change in hue.
    /// </remarks>
    public Genome With(IMutation mutation) => new(Mutations.With(mutation), Genes, DormantGenes);

    /// <summary>
    /// Makes the body of a new sabpole with this genome, and every organ in it.
    /// </summary>
    /// <exception cref="InvalidOperationException">Two mutations add an organ with the same ID in different places.</exception>
    public SabpoleBody CreateBody() => new BodyBuilder(Mutations, Genes).Body;

    /// <summary>
    /// What a child inherits, before any new mutations: see <see cref="MutationSet.Inherit"/> for its mutations.
    /// </summary>
    /// <remarks>
    /// A gene that both parents have is blended, and one that only one has is as that parent has it. Then they all drift a little, except
    /// <see cref="DormantGenes"/>, which stay as they are for whenever they might be needed.
    /// </remarks>
    public static Genome Inherit(Sabpole mother, Sabpole father, Random random)
    {
        var mutations = MutationSet.Inherit(mother.Mutations, father.Mutations, random);

        OrderedDictionary<GeneId, InheritedGene> inherited = [];
        foreach (var gene in mother.GetGenesToPassOn(mutations)) inherited.Add(gene.Id, gene);
        foreach (var gene in father.GetGenesToPassOn(mutations))
        {
            inherited[gene.Id] = inherited.TryGetValue(gene.Id, out var fromMother) ? InheritedGene.Blend(fromMother, gene, random) : gene;
        }

        // This finds which of them it has a use for. Those that have only just started aren't in what's inherited, so they don't drift yet.
        Genome undrifted = new(mutations, null, inherited.Values);
        var mutability = float.Lerp(mother.Body.Mutability.Value, father.Body.Mutability.Value, 0.5f);

        var genes = undrifted.Genes.ToDictionary();
        foreach (var (id, type, gene, _) in inherited.Values)
        {
            if (genes.ContainsKey(id)) genes[id] = type.Drift(gene, mutability, random);
        }

        return new(mutations, genes, undrifted.DormantGenes);
    }
}
