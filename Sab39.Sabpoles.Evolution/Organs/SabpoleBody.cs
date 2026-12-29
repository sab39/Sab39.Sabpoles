using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// A whole sabpole's body, which every other organ is part of, or part of an organ that is.
/// </summary>
/// <remarks>
/// Every sabpole has one, without any mutation adding it, so its type isn't registered with the rest.
/// </remarks>
public sealed class SabpoleBody : IOrgan
{
    private readonly List<IOrgan> children = [];

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "body";

    public IOrganType Type => SabpoleBodyOrganType.Instance;

    public OrganId Id => UniqueId;

    IOrgan? IOrgan.Parent => null;

    public IReadOnlyList<IOrgan> Children => this.children;

    void IOrgan.AddChild(IOrgan child) => this.children.Add(child);
    void IOrgan.RemoveChild(IOrgan child) => this.children.Remove(child);

    private ImmutableDictionary<OrganId, ImmutableArray<MutationId>> addedBy = [];

    /// <summary>
    /// Which mutations added an organ, not counting any that have been undone. None for the body itself, or for an organ that isn't there.
    /// </summary>
    public ImmutableArray<MutationId> GetAddedBy(OrganId organ) => this.addedBy.TryGetValue(organ, out var mutations) ? mutations : [];

    /// <summary>
    /// Says which mutations added every organ, once they're all there. Only for <see cref="BodyBuilder"/>.
    /// </summary>
    internal void SetAddedBy(IReadOnlyDictionary<OrganId, List<MutationId>> addedBy)
        => this.addedBy = addedBy.ToImmutableDictionary(organ => organ.Key, organ => organ.Value.ToImmutableArray());

    /// <summary>
    /// The size growth heads towards, in world units of radius.
    /// </summary>
    [Gene(Min = 0.5f, Max = 8, DriftSize = 0.1f)]
    public Gene AdultRadius { get; private init; }

    /// <summary>
    /// How fast it grows when it's full of energy, as the fraction of the remaining way to adult size covered per second.
    /// </summary>
    [Gene(Min = 0.01f, Max = 1, DriftSize = 0.01f)]
    public Gene GrowthRate { get; private init; }

    /// <summary>
    /// How big it's born, as a fraction of its own <see cref="AdultRadius"/>.
    /// </summary>
    [Gene(Min = 0.1f, Max = 0.95f, DriftSize = 0.02f)]
    public Gene BirthSize { get; private init; }

    /// <summary>
    /// How much plant it eats per second while eating, in units of plant area.
    /// </summary>
    [Gene(Min = 0.1f, Max = 40, DriftSize = 0.2f)]
    public Gene EatingEfficiency { get; private init; }

    /// <summary>
    /// How much energy it can hold for its size, as a multiple of the usual.
    /// </summary>
    [Gene(Min = 0.5f, Max = 4, DriftSize = 0.05f)]
    public Gene EnergyStorage { get; private init; }

    /// <summary>
    /// How genetically different from it a father has to be for them never to be fertile.
    /// </summary>
    [Gene(Min = 0.05f, Max = 2, DriftSize = 0.02f)]
    public Gene FertileDistance { get; private init; }

    /// <summary>
    /// How much its children's genes drift, with their other parent's: the midpoint of the two is what to multiply every change by.
    /// </summary>
    /// <remarks>
    /// This gene itself always drifts as much, or a low value could hardly ever go back up.
    /// </remarks>
    [Gene(Min = 0.1f, Max = 1, DriftSize = 0.03f, IgnoresMutability = true)]
    public Gene Mutability { get; private init; }

    /// <summary>
    /// What a body's genes start as, by name, since no mutation adds it to say.
    /// </summary>
    /// <remarks>
    /// Only a placeholder until there are founders to say: about what the engine's <c>gentle</c> ones have.
    /// </remarks>
    public static ImmutableDictionary<string, Gene> StartingGenes { get; } = ImmutableDictionary<string, Gene>.Empty
        .Add(nameof(AdultRadius), new(1))
        .Add(nameof(GrowthRate), new(0.5f))
        .Add(nameof(BirthSize), new(0.825f))
        .Add(nameof(EatingEfficiency), new(2))
        .Add(nameof(EnergyStorage), new(1))
        .Add(nameof(FertileDistance), new(0.77f))
        .Add(nameof(Mutability), new(1));

    /// <summary>
    /// The organ with this ID, whether that's the body itself or part of it, or null if there isn't one.
    /// </summary>
    public IOrgan? Find(OrganId id) => id == Id ? this : this.GetOrgan(id);
}
