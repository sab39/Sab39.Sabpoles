using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// What a sabpole swims with, and a dearer way than a tail of holding still.
/// </summary>
[Organ]
public sealed class FinsOrgan(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<FinsOrgan>, IMovingOrgan, IBrakingOrgan, IActiveOrgan
{
    public static string Name => "fins";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "fins";

    /// <summary>
    /// How strong they are, as a multiple of the usual.
    /// </summary>
    [Gene(Min = Weakest, Max = 4, DriftSize = 0.1f)]
    public Gene Strength { get; private init; }

    public const float Weakest = 0.1f;

    public static FinsOrgan Create(OrganContext context) => new(context);

    /// <summary>
    /// How strong they are, of the sabpoles that have any.
    /// </summary>
    public static OrganMeasure Size { get; } = new("finSize", "Fin sizes", body => body.GetOrgan<FinsOrgan>()?.Strength.Value) { Note = "How strong they are, of those that have any." };

    public static IReadOnlyList<OrganMeasure> Measures => [Size];

    /// <summary>
    /// Pushes it forward, as hard as its thrust says times how strong they are, weakened by age, and less the heavier it is for its size.
    /// </summary>
    void IMovingOrgan.Push(Sabpole sabpole, Motion motion)
        => motion.Acceleration += motion.Facing
            * (sabpole.Thrust * Strength.Value * sabpole.World.Get<MovementSettings>().MaxSwimAcceleration * sabpole.Effectiveness / sabpole.Density);

    BrakingPower IBrakingOrgan.GetBrakingPower(World world) => new(Strength.Value * world.Get<MovementSettings>().FinStopping, 1, GetCostFactor(world));

    // How many times dearer using them is for how strong they are.
    private float GetCostFactor(World world) => SuperLinear.PerUse(Strength.Value, world.Get<MovementSettings>().SteepMuscles);

    public static EnergyUse ExertionUse => ThrustEffector.Swimming;

    /// <summary>
    /// Swimming, by how hard that is times how strong they are. What they cost for holding still goes with <see cref="ThrustEffector"/>.
    /// </summary>
    public static float GetExertion(OrganCostContext context)
    {
        var fins = (FinsOrgan)context.Organs[0];
        return context.World.Get<MovementSettings>().SwimmingCostPerArea * context.Sabpole!.Thrust * fins.Strength.Value * fins.GetCostFactor(context.World);
    }

    public static float GetFullExertion(OrganCostContext context)
    {
        var rules = context.World.Get<MovementSettings>();
        return rules.SwimmingCostPerArea * SuperLinear.Of(((FinsOrgan)context.Organs[0]).Strength.Value, rules.SteepMuscles);
    }

    public static float GetComplexity(OrganCostContext context) => 1;

    // Only for drawing.

    /// <summary>
    /// Where they are in their beat, in radians, for drawing them flapping. It advances faster
    /// the harder it thrusts, and stops when it doesn't. Nothing in the simulation reads it.
    /// </summary>
    public float Phase { get; private set; }

    /// <summary>
    /// How many times a second they beat at full thrust.
    /// </summary>
    private const float BeatsPerSecond = 3;

    void IActiveOrgan.Act(Sabpole sabpole, float seconds) => Phase = (Phase + (float.Tau * BeatsPerSecond * sabpole.Thrust * seconds)) % float.Tau;
}
