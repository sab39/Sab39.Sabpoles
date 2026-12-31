using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// A connection in the brain, part of whatever it goes to. It goes away if either end does.
/// </summary>
/// <remarks>
/// Its ID says what it's from and to, so there's only ever one between the same two. See <see cref="ConnectionExtensions"/> for adding them.
/// </remarks>
[Organ]
public sealed class ConnectionOrgan(OrganContext context) : OrganBase<IEffector>(context), IOrgan<ConnectionOrgan>
{
    private const string Arrow = "->";

    public static string Name => "connection";

    public static OrganId GetId(OrganId source, OrganId target) => $"{source}{Arrow}{target}";

    /// <summary>
    /// The ID of the receptor it comes from.
    /// </summary>
    public OrganId Source { get; } = context.Id.Value[..context.Id.Value.LastIndexOf(Arrow, StringComparison.Ordinal)];

    /// <summary>
    /// The ID of the effector it goes to.
    /// </summary>
    public OrganId Target => Parent.Id;

    public override IReadOnlyList<OrganId> Needs => [Source];

    /// <summary>
    /// How much of the signal it passes on, as it was at birth. Negative turns it round.
    /// </summary>
    [Gene(DriftSize = 0.05f, HasDimorphism = false)]
    public Gene Weight { get; private init; }

    /// <summary>
    /// How far learning can take it from <see cref="Weight"/> before it starts being held back.
    /// </summary>
    [Gene(Min = 0, DriftSize = 0.01f, HasDimorphism = false)]
    public Gene Plasticity { get; private init; }

    /// <summary>
    /// Whether it was born with a weight of exactly zero: see <see cref="BlankWires"/>.
    /// </summary>
    public bool IsBlank => IsBlankWeight(Weight);

    private static bool IsBlankWeight(Gene weight) => weight.Value == 0;

    /// <remarks>
    /// Or a blank one would be anything but by the next generation.
    /// </remarks>
    public static bool IsDriftless(GeneType type, Gene gene) => type.Name == nameof(Weight) && IsBlankWeight(gene);

    /// <summary>
    /// How plastic a new connection with this weight is.
    /// </summary>
    public static float GetStartingPlasticity(World world, float weight)
    {
        var rules = world.Get<BrainSettings>();
        return (rules.DriftDampingFraction * float.Abs(weight)) + rules.DriftDampingFloor;
    }

    public static float GetDriftSize(World world, GeneType gene)
        => gene.Name switch
        {
            nameof(Weight) => world.Get<BrainSettings>().BrainMutationSize,
            nameof(Plasticity) => world.Get<BrainSettings>().PlasticityMutationSize,
            _ => gene.DriftSize,
        };

    /// <summary>
    /// How different the weight it passes on is from <see cref="Weight"/>, because of what's been learned. The brain that's learned it has to say.
    /// </summary>
    public float PassedOnChange { get; set; }

    public override Gene GetGeneToPassOn(GeneType type, Gene gene)
        => type.Name == nameof(Weight) ? gene with { Value = gene.Value + PassedOnChange } : gene;

    // What they cost.

    /// <summary>
    /// Energy spent on having a brain.
    /// </summary>
    public static EnergyUse HavingABrain { get; } = new("Brain", "having a brain");

    public static EnergyUse UpkeepUse => HavingABrain;

    public static OrganUpkeep GetUpkeep(OrganCostContext context)
    {
        var rules = context.World.Get<BrainSettings>();
        return new(FullGrown: rules.ConnectionCost * context.CountSuperLinearly(rules.SteepConnections));
    }

    /// <summary>
    /// How many connections a sabpole has, not counting any to or from a neuron that can't do anything.
    /// </summary>
    public static OrganMeasure Count { get; }
        = new("connections", "Brain connections", body => body.GetOrgans<ConnectionOrgan>().Count(connection => !connection.IsUseless)) { IsWhole = true };

    public static IReadOnlyList<OrganMeasure> Measures => [Count];

    public static ConnectionOrgan Create(OrganContext context) => new(context);
}
