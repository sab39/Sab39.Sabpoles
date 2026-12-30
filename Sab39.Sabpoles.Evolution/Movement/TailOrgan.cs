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
    /// How hard it's pushed its sabpole's turning on purpose since that last paid for it, in radians per second squared, times how heavy that is for its size and how long
    /// for: what turning is charged on.
    /// </summary>
    [State]
    private float unpaidTurning { get; set; }

    void IMovingOrgan.Steer(Sabpole sabpole, Motion motion)
    {
        var push = GetPush(sabpole);
        motion.AngularAcceleration += push + GetSwing(sabpole.World, motion);
        unpaidTurning += float.Abs(push) * sabpole.Density * motion.Seconds;
    }

    /// <summary>
    /// How hard to push: enough to reach the speed that <see cref="TurnEffector"/> asks for
    /// within <see cref="MovementSettings.TurnResponseTime"/>, and to hold it against the water's drag,
    /// but no harder than it can, weakened by age and by how heavy the sabpole is for its size.
    /// </summary>
    /// <remarks>
    /// So asking for the speed it's already turning at takes only what holding it costs, and asking
    /// not to turn at all brings it to a stop rather than swinging it past.
    /// </remarks>
    private float GetPush(Sabpole sabpole)
    {
        var rules = sabpole.World.Get<MovementSettings>();
        var speed = sabpole.AngularVelocity;

        var wanted = sabpole.Turn * rules.MaxTurnSpeed;
        var push = ((wanted - speed) / rules.TurnResponseTime) + (speed * sabpole.World.Rules.TurnDrag);
        var most = Length.Value * rules.MaxTurnAcceleration * sabpole.Effectiveness / sabpole.Density;

        return float.Clamp(push, -most, most);
    }

    /// <summary>
    /// How hard the water dragging on it swings the head round to face the way it's moving through that: harder the faster and the further off-line that is, and not
    /// at all when it's already facing the way it's going.
    /// </summary>
    /// <remarks>
    /// It goes by how fast it's moving sideways, signed by which side, which is the cross product of facing and velocity. Not weakened by age, since it isn't anything the sabpole does.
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
        return new(Length.Value * rules.TailStopping, rules.TailStoppingCostFraction, GetCostFactor(world));
    }

    // How many times dearer using it is for how long it is.
    private float GetCostFactor(World world) => SuperLinear.PerUse(Length.Value, world.Get<MovementSettings>().SteepTail);

    /// <summary>
    /// Energy spent on turning.
    /// </summary>
    public static EnergyUse Turning { get; } = new(nameof(Turning), "turning");

    /// <summary>
    /// How much each unit of length adds to what only being alive costs, as a fraction: it's more body to keep.
    /// </summary>
    private const float UpkeepPerLength = 0.2f;

    public static OrganUpkeep GetUpkeep(OrganCostContext context)
        => new(context.World.Get<BodySettings>().RestingCostPerArea * UpkeepPerLength * GetAmount(context));

    // How long it is, for what it costs.
    private static float GetAmount(OrganCostContext context)
        => SuperLinear.Of(((TailOrgan)context.Organs[0]).Length.Value, context.World.Get<MovementSettings>().SteepTail);

    public static EnergyUse ExertionUse => Turning;

    public static float TakeExertion(OrganCostContext context)
    {
        var tail = (TailOrgan)context.Organs[0];
        var rules = context.World.Get<MovementSettings>();
        var turning = tail.unpaidTurning;
        tail.unpaidTurning = 0;

        return rules.TurnCostPerArea * tail.GetCostFactor(context.World) * turning / rules.MaxTurnAcceleration;
    }

    public static float GetFullExertion(OrganCostContext context) => context.World.Get<MovementSettings>().TurnCostPerArea * GetAmount(context);

    public static float GetComplexity(OrganCostContext context) => 1;
}
