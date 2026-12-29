using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// All the mutations a sabpole has, and so which organs it has.
/// </summary>
/// <remarks>
/// A set, so what order they're given in makes no difference.
/// </remarks>
public sealed class MutationSet(IEnumerable<IMutation> mutations)
{
    public ImmutableArray<IMutation> Mutations { get; }
        = [.. mutations.DistinctBy(mutation => mutation.Id).OrderBy(mutation => mutation.Id.Value, StringComparer.Ordinal)];

    /// <summary>
    /// The hue that these mutations make a sabpole, before any difference of its own.
    /// </summary>
    public float Hue => Hues.Normalize(Hues.Starting + Mutations.Sum(mutation => mutation.HueShift));

    /// <summary>
    /// The mutations a child inherits: all that its parents share, and each that only one of them has half the time.
    /// </summary>
    public static MutationSet Inherit(MutationSet mother, MutationSet father, Random random)
    {
        var shared = mother.Mutations.Select(mutation => mutation.Id).Intersect(father.Mutations.Select(mutation => mutation.Id)).ToHashSet();
        MutationSet either = new([.. mother.Mutations, .. father.Mutations]);

        return new([.. either.Mutations.Where(mutation => shared.Contains(mutation.Id) || random.NextSingle() < 0.5f)]);
    }

    /// <summary>
    /// These mutations and one more.
    /// </summary>
    public MutationSet With(IMutation mutation) => new([.. Mutations, mutation]);

    /// <summary>
    /// Every organ there still is, once for each mutation that adds it without another having undone that.
    /// </summary>
    private IEnumerable<(MutationId Mutation, OrganAddition Addition)> Remaining()
    {
        var removed = (from mutation in Mutations
                       from removal in mutation.Removals
                       from adder in removal.AddedBy
                       select (removal.Organ, adder)).ToHashSet();

        return from mutation in Mutations
               from addition in mutation.Additions
               where !removed.Contains((addition.Organ, mutation.Id))
               select (mutation.Id, addition);
    }

    /// <summary>
    /// Whether any mutation here still adds an organ, even if what it would be part of isn't there.
    /// </summary>
    public bool HasOrgan(OrganId organ) => Remaining().Any(remaining => remaining.Addition.Organ == organ);

    /// <summary>
    /// What it takes to remove an organ, or null if <see cref="HasOrgan"/> says there isn't one.
    /// </summary>
    public OrganRemoval? Remove(OrganId organ)
    {
        ImmutableArray<MutationId> adders = [.. Remaining().Where(remaining => remaining.Addition.Organ == organ).Select(remaining => remaining.Mutation)];

        return adders.IsEmpty ? null : new(organ, adders);
    }

    /// <summary>
    /// Every gene of the body and of each organ these mutations add, even if what it would be part of isn't there, with what it starts as if
    /// anything says. Always in the same order.
    /// </summary>
    internal IEnumerable<(GeneId Id, GeneType Type, Gene? Starting)> GetGenes()
    {
        foreach (var type in SabpoleBodyOrganType.Instance.Genes) yield return (new(SabpoleBody.UniqueId, type.Name), type, getStarting(SabpoleBody.StartingGenes, type));

        foreach (var addition in Remaining().Select(remaining => remaining.Addition).DistinctBy(addition => addition.Organ))
        {
            foreach (var type in addition.Type.Genes) yield return (new(addition.Organ, type.Name), type, getStarting(addition.Genes, type));
        }

        static Gene? getStarting(ImmutableDictionary<string, Gene> genes, GeneType type) => genes.TryGetValue(type.Name, out var gene) ? gene : null;
    }

    /// <summary>
    /// Makes a body for these mutations with every gene as it starts.
    /// </summary>
    public SabpoleBody CreateBody() => new Genome(this).CreateBody();

    /// <summary>
    /// Makes the body of a new sabpole with these mutations, and every organ in it. One that several mutations add is only made once,
    /// and one whose parent isn't there isn't made at all.
    /// </summary>
    /// <param name="genes">A value for every gene.</param>
    /// <exception cref="InvalidOperationException">
    /// Two mutations add the same organ to different parents. That's an error even if only one of them has any effect here, since both might
    /// in a descendant.
    /// </exception>
    public SabpoleBody CreateBody(IReadOnlyDictionary<GeneId, Gene> genes)
    {
        CheckOrgansHaveOneParent();

        var additions = Remaining().Select(remaining => remaining.Addition).DistinctBy(addition => addition.Organ).ToLookup(addition => addition.Parent);
        var body = SabpoleBodyOrganType.Instance.CreateBody(genes);
        addChildren(body);

        return body;

        void addChildren(IOrgan parent)
        {
            foreach (var addition in additions[parent.Id])
            {
                var child = addition.Type.CreateOrgan(addition.Organ, parent, genes);
                parent.AddChild(child);
                addChildren(child);
            }
        }
    }

    private void CheckOrgansHaveOneParent()
    {
        Dictionary<OrganId, OrganId?> parents = [];
        parents.Add(SabpoleBody.UniqueId, null);

        foreach (var addition in Mutations.SelectMany(mutation => mutation.Additions))
        {
            if (!parents.TryAdd(addition.Organ, addition.Parent) && parents[addition.Organ] != addition.Parent)
            {
                throw new InvalidOperationException(
                    $"{addition.Organ} can't be part of {addition.Parent}, since its place is already {parents[addition.Organ]?.Value ?? "the whole body"}.");
            }
        }
    }
}
