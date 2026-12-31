using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// How hard a sabpole swims forward, or if it's negative, how hard it holds still over the ground.
/// </summary>
/// <remarks>
/// It can't swim backwards. <see cref="FinsOrgan"/> do the swimming. Holding still takes every <see cref="IBrakingOrgan"/> it has between them, so this shares it out.
/// </remarks>
[Organ]
public sealed class ThrustEffector(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<ThrustEffector>, IEffector, IMovingOrgan
{
    public static string Name => "thrust";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "thrust";

    public static ThrustEffector Create(OrganContext context) => new(context);

    /// <summary>
    /// How hard it's worked to hold still since it last paid for that, times how long for: what it's charged on, as swimming is on how hard that is times how strong
    /// its fins are.
    /// </summary>
    [State]
    private float unpaidHolding { get; set; }

    private IBrakingOrgan[]? brakes;

    /// <summary>
    /// How much use each of its organs is for holding still, the cheapest first, and how hard they can push between them, if age didn't weaken them. Null when that has to be worked out
    /// again: whenever it pays, in case the world's rules have changed, rather than every tick.
    /// </summary>
    private (BrakingPower[] Each, float Total)? powers;

    private (BrakingPower[] Each, float Total) WorkOutPowers(Sabpole sabpole)
    {
        this.brakes ??= [.. sabpole.Body.GetOrgans<IBrakingOrgan>()];

        BrakingPower[] powers = [.. this.brakes.Select(brake => brake.GetBrakingPower(sabpole.World)).OrderBy(power => power.Cost)];
        return (powers, powers.Sum(power => power.Strength));
    }

    /// <summary>
    /// Holds still, if it's trying to: slows it over
    /// the ground, whatever set it moving, be that the current or bouncing off another, as hard as its organs
    /// can manage between them, weakened by poor health.
    /// </summary>
    /// <remarks>
    /// Never past stopping, and it only pays for as much as that took, or for a little of what it was trying to do
    /// if that's more. The cheapest way of doing it goes first, and anything dearer only does what that isn't strong enough to.
    /// </remarks>
    void IMovingOrgan.Brake(Sabpole sabpole, Motion motion)
    {
        var holding = sabpole.Holding;
        if (holding <= 0) return;

        var rules = sabpole.World.Get<MovementSettings>();

        // As hard as they could push if age didn't weaken them, which is what they're charged by.
        var (powers, strength) = this.powers ??= WorkOutPowers(sabpole);
        var trying = holding * strength;
        if (trying <= 0) return;

        var speed = motion.Velocity.Length();
        var weakened = sabpole.Effectiveness * motion.Seconds / sabpole.Density;
        var slowed = float.Min(speed, trying * weakened);

        var effort = float.Max(GetEffort(powers, slowed / weakened, rules), rules.LeastStoppingEffort * GetEffort(powers, trying, rules));
        unpaidHolding += effort * motion.Seconds;

        if (speed > 0) motion.Velocity *= 1 - (slowed / speed);
    }

    /// <summary>
    /// What pushing this hard to hold still is charged as, with the cheapest doing as much of it as it can first. The harder each works for how strong it is, the dearer.
    /// </summary>
    private static float GetEffort(BrakingPower[] powers, float push, MovementSettings rules)
    {
        var effort = 0f;
        foreach (var power in powers)
        {
            if (push <= 0) break;

            var share = float.Min(1, push / power.Strength);
            push -= power.Strength;
            effort += MovementSettings.Raise(share, rules.EffortCostExponent) * power.Strength * power.Cost * power.CostFactor / rules.MaxSwimAcceleration;
        }

        return effort;
    }

    /// <summary>
    /// Energy spent on swimming, or on holding still.
    /// </summary>
    public static EnergyUse Swimming { get; } = new(nameof(Swimming), "swimming and stopping");

    public static EnergyUse ExertionUse => Swimming;

    /// <summary>
    /// Holding still, whichever organs did it.
    /// </summary>
    public static float TakeExertion(OrganCostContext context)
    {
        var effector = (ThrustEffector)context.Organs[0];
        var holding = effector.unpaidHolding;
        effector.unpaidHolding = 0;
        effector.powers = null;

        return context.World.Get<MovementSettings>().SwimmingCostPerArea * holding;
    }
}
