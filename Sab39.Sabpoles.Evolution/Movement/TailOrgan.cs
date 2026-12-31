using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// What a sabpole turns with, and a cheaper way than fins of holding still.
/// </summary>
/// <remarks>
/// It also turns a sabpole to face the way it's moving, whether it wants to or not, since that's the water dragging on it.
/// </remarks>
[Organ]
public sealed class TailOrgan(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<TailOrgan>, IMovingOrgan, IBrakingOrgan
{
    public static string Name => "tail";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "tail";

    /// <summary>
    /// How long it is. That's how hard it can turn, and how strongly it turns a sabpole to face the way it's moving.
    /// </summary>
    [Gene(Min = Shortest, Max = 3, DriftSize = 0.1f)]
    public Gene Length { get; private init; }

    public const float Shortest = 0.6f;

    public static TailOrgan Create(OrganContext context) => new(context);

    /// <summary>
    /// How long it is, of the sabpoles that have one.
    /// </summary>
    public static OrganMeasure Size { get; } = new("tailLength", "Tail lengths", body => body.GetOrgan<TailOrgan>()?.Length.Value) { Note = "Of those that have one." };

    public static IReadOnlyList<OrganMeasure> Measures => [Size];

    /// <summary>
    /// How hard it's turned since it last paid for that, for what that costs, times how long for.
    /// </summary>
    [State]
    private float unpaidTurning { get; set; }

    /// <summary>
    /// Turns it, as hard as <see cref="TurnEffector"/> says times how long the tail is, weakened by poor health, and less the heavier it is for its size.
    /// </summary>
    /// <remarks>
    /// The water's drag settles how fast that turns it, and stops it once it isn't trying to.
    /// </remarks>
    void IMovingOrgan.Steer(Sabpole sabpole, Motion motion)
    {
        motion.AngularAcceleration += GetSwing(sabpole.World, motion);

        var turn = sabpole.Turn;
        if (turn == 0) return;

        var rules = sabpole.World.Get<MovementSettings>();
        motion.AngularAcceleration += turn * Length.Value * rules.MaxTurnAcceleration * sabpole.Effectiveness / sabpole.Density;
        unpaidTurning += MovementSettings.Raise(float.Abs(turn), rules.EffortCostExponent) * motion.Seconds;
    }
    /// <summary>
    /// How hard the water dragging on it swings the head round to face the way it's moving through that: harder the faster and the further off-line that is, and not
    /// at all when it's already facing the way it's going.
    /// </summary>
    /// <remarks>
    /// It goes by how fast it's moving sideways, signed by which side, which is the cross product of facing and velocity. Not weakened by poor health, since it isn't anything the sabpole does.
    /// </remarks>
    private float GetSwing(World world, Motion motion)
    {
        var velocity = motion.Velocity - motion.Drift;
        var sideways = (motion.Facing.X * velocity.Y) - (motion.Facing.Y * velocity.X);

        return Length.Value * world.Get<MovementSettings>().TailStabilityPerLength * sideways;
    }

    BrakingPower IBrakingOrgan.GetBrakingPower(World world)
    {
        var rules = world.Get<MovementSettings>();
        return new(Length.Value * rules.TailStopping, rules.TailStoppingCostFraction, GetSizeCost(world) / Length.Value);
    }

    // How much having it, or using it as hard as can be, costs, compared with what the usual would.
    private float GetSizeCost(World world) => world.Get<MovementSettings>().GetSizeCost(Length.Value, world.Get<MovementSettings>().SteepTail);

    /// <summary>
    /// Energy spent on turning.
    /// </summary>
    public static EnergyUse Turning { get; } = new(nameof(Turning), "turning");

    /// <summary>
    /// How much one of the usual length adds to what only being alive costs, as a fraction: it's more body to keep.
    /// </summary>
    private const float UsualUpkeep = 0.2f;

    public static OrganUpkeep GetUpkeep(OrganCostContext context)
        => new(context.World.Get<BodySettings>().RestingCostPerArea * UsualUpkeep * ((TailOrgan)context.Organs[0]).GetSizeCost(context.World));

    public static EnergyUse ExertionUse => Turning;

    public static float TakeExertion(OrganCostContext context)
    {
        var tail = (TailOrgan)context.Organs[0];
        var turning = tail.unpaidTurning;
        tail.unpaidTurning = 0;

        return turning > 0 ? context.World.Get<MovementSettings>().TurnCostPerArea * tail.GetSizeCost(context.World) * turning : 0;
    }

    public static float GetFullExertion(OrganCostContext context)
        => context.World.Get<MovementSettings>().TurnCostPerArea * ((TailOrgan)context.Organs[0]).GetSizeCost(context.World);

    public static float GetComplexity(OrganCostContext context) => context.World.Get<MovementSettings>().GetSizeComplexity(((TailOrgan)context.Organs[0]).Length.Value);
}
