using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// A whole sabpole's body, which every other organ is part of, or part of an organ that is.
/// </summary>
/// <remarks>
/// Every sabpole has one, without any mutation adding it, so its type isn't registered with the rest.
///
/// Eating and reproduction are part of the body itself for now, rather than being organs of their own. They're in files of their own beside those receptors
/// and effectors. So are what feels good and bad, which goes by those.
/// </remarks>
public sealed partial class SabpoleBody : IActiveOrgan, ITouchingOrgan
{
    /// <summary>
    /// Whose body it is, once that's been born.
    /// </summary>
    private Sabpole sabpole
    {
        get => field ?? throw new InvalidOperationException("It hasn't been born yet.");
        set;
    }

    /// <summary>
    /// Makes it the body of a sabpole that's just been born, which it only ever is of one.
    /// </summary>
    internal void ComeAlive(Sabpole sabpole)
    {
        if (this.isAlive) throw new InvalidOperationException("It's somebody's body already.");

        (this.isAlive, this.sabpole) = (true, sabpole);
        Stomach = FindStomach();
    }

    private bool isAlive;

    void IActiveOrgan.Act(Sabpole sabpole, float seconds)
    {
        CarryOn(seconds);
        Eat(seconds);
    }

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

    private IReadOnlyDictionary<OrganId, List<MutationId>> addedBy = ImmutableDictionary<OrganId, List<MutationId>>.Empty;

    /// <summary>
    /// Which mutations added an organ, not counting any that have been undone. None for the body itself, or for an organ that isn't there.
    /// </summary>
    public ImmutableArray<MutationId> GetAddedBy(OrganId organ) => this.addedBy.TryGetValue(organ, out var mutations) ? [.. mutations] : [];

    /// <summary>
    /// Says where to look for which mutations added each organ, which is kept up to date. Only for <see cref="BodyBuilder"/>.
    /// </summary>
    internal void SetAddedBy(IReadOnlyDictionary<OrganId, List<MutationId>> addedBy) => this.addedBy = addedBy;

    /// <summary>
    /// The organs that every body has from the start, without any mutation adding them. They can't be removed.
    /// </summary>
    internal static ImmutableArray<(IOrganType Type, OrganId Id)> BuiltIn { get; }
        = [.. OrganTypes.All.Where(type => type.BuiltInId is not null).Select(type => (type, type.BuiltInId!.Value))];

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
    /// How big it's born, by radius.
    /// </summary>
    public float BirthRadius => BirthSize.Value * AdultRadius.Value;

    /// <summary>
    /// How much plant it eats per second while eating, in units of plant area.
    /// </summary>
    [Gene(Min = 0.1f, Max = 40, DriftSize = 0.2f)]
    public Gene PlantEatingEfficiency { get; private init; }

    /// <summary>
    /// How much energy it can hold for its size, as a multiple of the usual.
    /// </summary>
    [Gene(Min = 0.5f, Max = 4, DriftSize = 0.05f)]
    public Gene EnergyStorage { get; private init; }

    /// <summary>
    /// What it eats meat with, or null if it can't: if it hasn't got a stomach, or has one that's too small to work.
    /// </summary>
    /// <remarks>
    /// Its organs don't change once it's alive, so it doesn't have to be looked for again.
    /// </remarks>
    public StomachOrgan? Stomach
    {
        get => this.isAlive ? field : FindStomach();
        private set;
    }

    private StomachOrgan? FindStomach() => Find(StomachOrgan.UniqueId) is StomachOrgan { IsUseless: false } stomach ? stomach : null;

    /// <summary>
    /// How much energy it can hold for each unit of body area when it isn't pregnant. What's in a stomach is on top of that.
    /// </summary>
    public float GetStorage(World world)
        => world.Get<BodySettings>().EnergyPerArea * EnergyStorage.Value;

    /// <summary>
    /// How genetically different from it a father has to be for them to be fertile only half the time. See <see cref="Mating.GetInfertility"/>.
    /// </summary>
    /// <remarks>
    /// It drifts slowly, or mothers might soon evolve to be fertile with anybody, and there could never be separate species.
    /// </remarks>
    [Gene(Min = 0.02f, Max = 2, DriftSize = 0.005f)]
    public Gene HalfFertileDistance { get; private init; }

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
    /// See also <see cref="Founders"/>.
    /// </remarks>
    public static ImmutableDictionary<string, Gene> StartingGenes { get; } = ImmutableDictionary<string, Gene>.Empty
        .Add(nameof(AdultRadius), new(1))
        .Add(nameof(GrowthRate), new(0.5f))
        .Add(nameof(BirthSize), new(0.825f))
        .Add(nameof(PlantEatingEfficiency), new(2))
        .Add(nameof(EnergyStorage), new(1))
        .Add(nameof(HalfFertileDistance), new(0.3f))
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
    /// The same in order, each before those that are part of it. Kept until there's a change, since it's gone through many times for every child.
    /// </summary>
    internal IReadOnlyList<IOrgan> Organs => this.organs ??= [.. this.children.SelectMany(child => child.GetOrgans<IOrgan>().Prepend(child))];

    private IOrgan[]? organs;

    /// <summary>
    /// Adds an organ to another that's in this body, or to the body itself. Only for <see cref="BodyBuilder"/>.
    /// </summary>
    internal void Add(IOrgan organ, IOrgan parent)
    {
        parent.AddChild(organ);
        this.index.Add(organ.Id, organ);
        this.organs = null;
    }

    /// <summary>
    /// Removes an organ, and everything that's part of it. Only for <see cref="BodyBuilder"/>.
    /// </summary>
    internal void Remove(IOrgan organ)
    {
        foreach (var gone in organ.GetOrgans<IOrgan>().Prepend(organ)) this.index.Remove(gone.Id);

        organ.Parent!.RemoveChild(organ);
        this.organs = null;
    }
}
