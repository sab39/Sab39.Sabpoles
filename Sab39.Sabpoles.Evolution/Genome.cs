using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// Everything a sabpole inherited: its mutations, and a value for every gene of every organ they add and of the body itself.
/// </summary>
/// <remarks>
/// That includes an organ that isn't in the body because its parent isn't there, but not one that another mutation has removed. So if that's
/// ever gained again, it starts from scratch.
/// </remarks>
/// <param name="mutations">Its mutations.</param>
/// <param name="genes">Values for its genes. Any that are missing start as the mutation that adds the organ says, and any it has no use for are left out.</param>
public sealed class Genome(MutationSet mutations, IReadOnlyDictionary<GeneId, Gene>? genes = null)
{
    public MutationSet Mutations { get; } = mutations;

    public ImmutableDictionary<GeneId, Gene> Genes { get; } = mutations.GetGenes().ToImmutableDictionary(
        gene => gene.Id,
        gene => genes is not null && genes.TryGetValue(gene.Id, out var value) ? value
            : gene.Starting ?? throw new ArgumentException($"There's no value for {gene.Id}, and nothing says what it starts as.", nameof(mutations)));

    /// <summary>
    /// The same with one more mutation. Every gene stays as it was, and those of any new organ start as the mutation says.
    /// </summary>
    public Genome With(IMutation mutation) => new(Mutations.With(mutation), Genes);

    /// <summary>
    /// Makes the body of a new sabpole with this genome: see <see cref="MutationSet.CreateBody(IReadOnlyDictionary{GeneId, Gene})"/>.
    /// </summary>
    public SabpoleBody CreateBody() => Mutations.CreateBody(Genes);

    /// <summary>
    /// What a child inherits, before any new mutations: see <see cref="MutationSet.Inherit"/> for its mutations.
    /// </summary>
    /// <remarks>
    /// A gene that both parents have is blended, and one that only one has is as that parent has it. Then they all drift a little, except in
    /// organs that aren't in the body because their parents aren't there, which stay as they are for whenever they might be.
    /// </remarks>
    public static Genome Inherit(Sabpole mother, Sabpole father, Random random)
    {
        var mutations = MutationSet.Inherit(mother.Mutations, father.Mutations, random);

        Dictionary<GeneId, Gene> genes = [];
        foreach (var (id, type, _) in mutations.GetGenes())
        {
            var gene = (mother.GetGeneToPassOn(id, type), father.GetGeneToPassOn(id, type)) switch
            {
                ({ } fromMother, { } fromFather) => type.Blend(fromMother, fromFather, random),
                var (fromMother, fromFather) => fromMother ?? fromFather,
            };

            if (gene is { } inherited) genes.Add(id, inherited);
        }

        Genome undrifted = new(mutations, genes);
        var body = undrifted.CreateBody();
        var mutability = float.Lerp(mother.Body.Mutability.Value, father.Body.Mutability.Value, 0.5f);

        foreach (var (id, type, _) in mutations.GetGenes())
        {
            // One that neither parent has a value for has only just started, so it doesn't drift yet either.
            if (genes.TryGetValue(id, out var gene) && body.Find(id.Organ) is not null) genes[id] = type.Drift(gene, mutability, random);
        }

        return new(mutations, genes);
    }
}
