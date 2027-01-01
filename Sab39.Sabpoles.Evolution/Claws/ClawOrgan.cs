using System.Numerics;

using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Claws;

/// <summary>
/// A claw, which hurts any other sabpole within its reach. A <see cref="ClawEffector"/> says how far it's extended.
/// </summary>
/// <remarks>
/// It reaches a circle round where it is on the skin, bigger the further it's extended.
/// </remarks>
[Organ]
public sealed class ClawOrgan(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<ClawOrgan>, IActiveOrgan
{
    public static string Name => "claw";

    /// <summary>
    /// Where it is on the skin, in degrees off straight ahead: negative to the left, positive to the right.
    /// </summary>
    [Gene(Min = -180, Max = 180, DriftSize = 3, IsCircular = true)]
    public Gene Direction { get; private init; }

    /// <summary>
    /// How far it reaches when it's fully extended, as a multiple of its sabpole's radius.
    /// </summary>
    [Gene(Min = 0.1f, Max = 2, DriftSize = 0.03f)]
    public Gene Reach { get; private init; }

    /// <summary>
    /// How much harm it does.
    /// </summary>
    [Gene(Min = 0.1f, Max = 5, DriftSize = 0.1f)]
    public Gene Strength { get; private init; }

    public static ClawOrgan Create(OrganContext context) => new(context);

    /// <summary>
    /// How many claws a sabpole has, of those that have any.
    /// </summary>
    public static OrganMeasure Count { get; } = new("claws", "Claws", body => body.GetOrgans<ClawOrgan>().Count() is > 0 and var count ? count : null)
    {
        IsWhole = true,
        Note = "How many each has, of those with any.",
    };

    /// <summary>
    /// How strong its strongest claw is, of the sabpoles that have any.
    /// </summary>
    public static OrganMeasure StrengthMeasure { get; } = new("clawStrength", "Claw strengths", body => body.GetOrgans<ClawOrgan>().Max(claw => (float?)claw.Strength.Value))
    {
        Note = "The strongest that each has, of those with any.",
    };

    public static IReadOnlyList<OrganMeasure> Measures => [Count, StrengthMeasure];

    private OrganId effector => ClawEffector.GetId(Id);

    /// <summary>
    /// How far it's extended, from 0 to 1. Half when nothing's telling it to do anything, and not at all while its sabpole's asleep.
    /// </summary>
    public float GetExtension(Sabpole sabpole) => sabpole.IsAsleep ? 0 : (sabpole.Brain[effector] + 1) / 2;

    /// <summary>
    /// How far it was extended the last time it did anything, or null if it hasn't yet.
    /// </summary>
    [State]
    private float? lastExtension { get; set; }

    /// <summary>
    /// How much it's been extended and withdrawn since its sabpole last paid for that, as how fast squared, times how long for.
    /// </summary>
    [State]
    private float unpaidMoving { get; set; }

    /// <summary>
    /// How much harm it's done since its sabpole last paid for that, as how much health it took times the area of whoever it took it from.
    /// </summary>
    [State]
    private float unpaidHarm { get; set; }

    /// <summary>
    /// Hurts whoever's in reach, by how much of them is, compared with how big they are: more the further it's extended and the stronger and healthier its sabpole is, more
    /// again while it's being extended and less while it's being withdrawn.
    /// </summary>
    void IActiveOrgan.Act(Sabpole sabpole, float seconds)
    {
        // Being asleep is another way of turning it off, apart from how far it's extended. So that doesn't change, and waking up doesn't count as extending it, or falling asleep as withdrawing it.
        if (sabpole.IsAsleep) return;

        var rules = sabpole.World.Get<ClawSettings>();
        var extension = GetExtension(sabpole);
        var change = extension - (lastExtension ?? extension);
        lastExtension = extension;
        if (seconds > 0) unpaidMoving += change * change / seconds;

        if (sabpole.Age < rules.ClawlessTime) return;

        var reach = Reach.Value * sabpole.Radius * extension;
        var time = seconds + (rules.ClawLungeTime * change);
        if (reach <= 0 || time <= 0) return;

        var harm = rules.ClawDamage * Strength.Value * sabpole.Effectiveness * float.Pow(extension, rules.ClawExtensionExponent) * time;
        var grid = sabpole.World.Grid;
        var position = Torus.Wrap(sabpole.Position + (Sabpole.GetHeading(sabpole.Rotation + float.DegreesToRadians(Direction.Value)) * sabpole.Radius));

        foreach (var thing in grid.ThingsNear(position, reach + grid.LargestThingRadius))
        {
            if (thing == sabpole || thing is not Sabpole other || other.Age < rules.ClawlessTime) continue;

            var overlap = Circle.Overlap(reach, other.Radius, Torus.Offset(position, other.Position).Length());
            if (overlap <= 0) continue;

            var lost = other.Hurt(harm * overlap / other.Area);
            if (lost <= 0) continue;

            unpaidHarm += lost * other.Area;
            Splash(other, position, lost);
        }
    }

    /// <summary>
    /// How far across what comes off one that loses all its health at once is, as a fraction of how far across it is itself.
    /// </summary>
    private const float SplashSize = 0.5f;

    /// <summary>
    /// The smallest there is, in the same way, so that a scratch shows at all.
    /// </summary>
    private const float SmallestSplash = 0.04f;

    /// <summary>
    /// Shows that somebody's been hurt, with something coming off them on the side the claw's on. Its area goes by how much health they lost and how big they are.
    /// </summary>
    private static void Splash(Sabpole other, Vector2 claw, float lost)
    {
        var way = Torus.Offset(other.Position, claw);

        // Not the world's own random numbers, since this is only for show and mustn't change what happens.
        var angle = float.Atan2(way.Y, way.X) + ((Random.Shared.NextSingle() - 0.5f) * float.Pi * 0.8f);
        var skin = other.Position + (way == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(way) * other.Radius);

        other.World.Splashes.Add(new(skin, Sabpole.GetHeading(angle) * other.Radius, other.Radius * float.Max(SmallestSplash, SplashSize * float.Sqrt(lost))));
    }

    // What they cost, each by itself.

    /// <summary>
    /// Energy spent on having claws and moving them.
    /// </summary>
    public static EnergyUse Clawing { get; } = new(nameof(Clawing), "claws");

    public static EnergyUse UpkeepUse => Clawing;

    /// <summary>
    /// More the further they're extended.
    /// </summary>
    public static OrganUpkeep GetUpkeep(OrganCostContext context)
    {
        var rules = context.World.Get<ClawSettings>();
        var total = 0f;
        foreach (ClawOrgan claw in context.Organs)
        {
            var extension = context.Sabpole is { } sabpole ? claw.GetExtension(sabpole) : 0.5f;
            var size = SuperLinear.Of(claw.Strength.Value, rules.SteepClawStrength) + SuperLinear.Of(claw.Reach.Value, rules.SteepClawReach);
            total += size * float.Lerp(rules.WithdrawnClawUpkeep, 1, extension);
        }

        return new(context.World.Get<BodySettings>().RestingCostPerArea * rules.ClawUpkeep * total);
    }

    public static EnergyUse ExertionUse => Clawing;

    /// <summary>
    /// For moving them, by the square of how fast, and for whatever harm they did.
    /// </summary>
    public static float TakeExertion(OrganCostContext context)
    {
        var (total, harm) = (0f, 0f);
        foreach (ClawOrgan claw in context.Organs)
        {
            total += claw.unpaidMoving * claw.GetMovingCost(context.World);
            harm += claw.unpaidHarm;
            (claw.unpaidMoving, claw.unpaidHarm) = (0, 0);
        }

        // That costs the same however big the one that did it is, and this is for each unit of its area.
        return harm > 0 && context.Sabpole is { } sabpole ? total + (harm * context.World.Get<ClawSettings>().ClawHarmCostPerArea / sabpole.Area) : total;
    }

    /// <summary>
    /// As if it kept moving them fast enough to go all the way in a second.
    /// </summary>
    public static float GetFullExertion(OrganCostContext context) => context.Organs.Sum(claw => ((ClawOrgan)claw).GetMovingCost(context.World));

    // What moving it all the way in a second costs, for each unit of body area.
    private float GetMovingCost(World world)
    {
        var rules = world.Get<ClawSettings>();
        return rules.ClawSpeedCostPerArea * SuperLinear.Of(Strength.Value, rules.SteepClawStrength);
    }

    /// <summary>
    /// Less for weak ones, but never more than a part each.
    /// </summary>
    public static float GetComplexity(OrganCostContext context) => context.Organs.Sum(claw => float.Min(1, ((ClawOrgan)claw).Strength.Value));
}