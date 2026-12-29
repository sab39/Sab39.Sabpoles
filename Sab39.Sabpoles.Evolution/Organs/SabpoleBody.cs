using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Brain;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Reproduction;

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
    /// The organs that every body has from the start, without any mutation adding them. They can't be removed.
    /// </summary>
    /// <remarks>
    /// Eating and reproduction are part of the body itself for now, so what goes with them is here.
    /// </remarks>
    internal static ImmutableArray<(IOrganType Type, OrganId Id)> BuiltIn { get; } =
    [
        (OrganType<AlwaysOnReceptor>.Instance, AlwaysOnReceptor.UniqueId),
        (OrganType<AlwaysOffReceptor>.Instance, AlwaysOffReceptor.UniqueId),
        (OrganType<SpeedReceptor>.Instance, SpeedReceptor.UniqueId),
        (OrganType<TurningSpeedReceptor>.Instance, TurningSpeedReceptor.UniqueId),
        (OrganType<EnergyReceptor>.Instance, EnergyReceptor.UniqueId),
        (OrganType<PlantsReceptor>.Instance, PlantsReceptor.UniqueId),
        (OrganType<NourishmentReceptor>.Instance, NourishmentReceptor.UniqueId),
        (OrganType<EatingReceptor>.Instance, EatingReceptor.UniqueId),
        (OrganType<EatEffector>.Instance, EatEffector.UniqueId),
        (OrganType<MatingReceptor>.Instance, MatingReceptor.UniqueId),
        (OrganType<PregnancyReceptor>.Instance, PregnancyReceptor.UniqueId),
        (OrganType<BumpReceptor>.Instance, BumpReceptor.UniqueId),
        (OrganType<AdvanceReceptor>.Instance, AdvanceReceptor.UniqueId),
        (OrganType<MotherEffector>.Instance, MotherEffector.UniqueId),
        (OrganType<FatherEffector>.Instance, FatherEffector.UniqueId),
    ];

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
    /// How much its children's genes drift, with their other parent's: the midpoint of the two is what to multiply every change by. A child's own
    /// is what to multiply the chance of each new mutation by.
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
    /// About what the engine's <c>gentle</c> founders have. See also <see cref="Founders"/>.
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
    public IOrgan? Find(OrganId id) => id == Id ? this : this.index.GetValueOrDefault(id);

    /// <summary>
    /// Every organ that's part of the body, however deeply, by ID.
    /// </summary>
    private readonly Dictionary<OrganId, IOrgan> index = [];

    /// <summary>
    /// Adds an organ to another that's in this body, or to the body itself. Only for <see cref="BodyBuilder"/>.
    /// </summary>
    internal void Add(IOrgan organ, IOrgan parent)
    {
        parent.AddChild(organ);
        this.index.Add(organ.Id, organ);
    }

    /// <summary>
    /// Removes an organ, and everything that's part of it. Only for <see cref="BodyBuilder"/>.
    /// </summary>
    internal void Remove(IOrgan organ)
    {
        foreach (var gone in organ.GetOrgans<IOrgan>().Prepend(organ)) this.index.Remove(gone.Id);

        organ.Parent!.RemoveChild(organ);
    }
}
