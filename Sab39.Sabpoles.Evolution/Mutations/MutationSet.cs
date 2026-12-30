using System.Collections.Immutable;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// All the mutations a sabpole has.
/// </summary>
/// <remarks>
/// A set, so what order they're given in makes no difference. They're always in the order they're applied in: by <see cref="IMutation.Sequence"/>,
/// and by ID where that's the same.
/// </remarks>
public sealed class MutationSet(IEnumerable<IMutation> mutations)
{
    public ImmutableArray<IMutation> Mutations { get; } =
    [
        .. mutations.DistinctBy(mutation => mutation.Id).OrderBy(mutation => mutation.Sequence).ThenBy(mutation => mutation.Id.Value, StringComparer.Ordinal),
    ];

    /// <summary>
    /// The <see cref="IMutation.Sequence"/> of a new mutation that happens to a sabpole with these.
    /// </summary>
    public int NextSequence => Mutations.IsEmpty ? 0 : Mutations[^1].Sequence + 1;

    /// <summary>
    /// The hue that these mutations make a sabpole, before any difference of its own.
    /// </summary>
    public float Hue => Hues.Normalize(Hues.Starting + Mutations.Sum(mutation => mutation.HueShift));

    private readonly HashSet<MutationId> ids = [.. mutations.Select(mutation => mutation.Id)];

    /// <summary>
    /// Whether it has the mutation with this ID.
    /// </summary>
    public bool Contains(MutationId id) => this.ids.Contains(id);

    /// <summary>
    /// The mutations that only one of two sets has.
    /// </summary>
    public IEnumerable<IMutation> GetDifferences(MutationSet other)
        => Mutations.Where(mutation => !other.Contains(mutation.Id)).Concat(other.Mutations.Where(mutation => !Contains(mutation.Id)));

    /// <summary>
    /// The mutations a child inherits: all that its parents share, and each that only one of them has half the time.
    /// </summary>
    /// <remarks>
    /// What organs that leaves it with is another matter: see <see cref="SharedOrgans"/>.
    /// </remarks>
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
}
