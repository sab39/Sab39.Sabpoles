using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// What a sabpole swims with, and a dearer way than a tail of holding still.
/// </summary>
[Organ]
public sealed class FinsOrgan(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<FinsOrgan>, IMovingOrgan, IBrakingOrgan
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
    /// Pushes it forward, as hard as its thrust says times how strong they are, weakened by poor health, and less the heavier it is for its size.
    /// </summary>
    void IMovingOrgan.Push(Sabpole sabpole, Motion motion)
    {
        var thrust = sabpole.Thrust;
        if (thrust <= 0) return;

        motion.Acceleration += motion.Facing * (thrust * Strength.Value * sabpole.World.Get<MovementSettings>().MaxSwimAcceleration * sabpole.Effectiveness / sabpole.Density);
        unpaidThrust += MovementSettings.Raise(thrust, sabpole.World.Get<MovementSettings>().EffortCostExponent) * motion.Seconds;
        Phase = (Phase + (float.Tau * BeatsPerSecond * thrust * motion.Seconds)) % float.Tau;
    }

    /// <summary>
    /// How hard it's thrust since it last paid for that, for what that costs, times how long for.
    /// </summary>
    [State]
    private float unpaidThrust { get; set; }

    BrakingPower IBrakingOrgan.GetBrakingPower(World world) => new(Strength.Value * world.Get<MovementSettings>().FinStopping, 1, GetSizeCost(world) / Strength.Value);

    // How much using them as hard as can be costs, compared with what the usual would.
    private float GetSizeCost(World world) => world.Get<MovementSettings>().GetSizeCost(Strength.Value, world.Get<MovementSettings>().SteepMuscles);

    public static EnergyUse ExertionUse => ThrustEffector.Swimming;

    /// <summary>
    /// Swimming, by how hard that is and how strong they are. What they cost for holding still goes with <see cref="ThrustEffector"/>.
    /// </summary>
    public static float TakeExertion(OrganCostContext context)
    {
        var fins = (FinsOrgan)context.Organs[0];
        var thrust = fins.unpaidThrust;
        fins.unpaidThrust = 0;

        return thrust > 0 ? context.World.Get<MovementSettings>().SwimmingCostPerArea * thrust * fins.GetSizeCost(context.World) : 0;
    }

    public static float GetFullExertion(OrganCostContext context)
        => context.World.Get<MovementSettings>().SwimmingCostPerArea * ((FinsOrgan)context.Organs[0]).GetSizeCost(context.World);

    public static float GetComplexity(OrganCostContext context) => context.World.Get<MovementSettings>().GetSizeComplexity(((FinsOrgan)context.Organs[0]).Strength.Value);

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
}
