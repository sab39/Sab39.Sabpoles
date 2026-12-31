using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Claws;

/// <summary>
/// Gains a <see cref="ClawOrgan"/>, with a <see cref="ClawEffector"/> connected by nothing but <see cref="BlankWires"/>.
/// </summary>
/// <remarks>
/// It can be anywhere, but the nearer to <see cref="LikeliestAngle"/> degrees either side of straight ahead the likelier.
/// </remarks>
[Mutation]
public sealed class GainClawMutation(MutationOrigin origin, float direction, BlankWires wires) : MutationBase<SabpoleBody>(origin), IMutation<GainClawMutation>
{
    public static string Name => "gain a claw";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 3;

    public static float HueShiftScale => 3;

    public const float LikeliestAngle = 45;

    public static float GetLikelihoodFactor(MutationContext context)
        => float.Exp2(-context.World.Get<ClawSettings>().ClawRarityExponent * context.Sabpole.Body.GetOrgans<ClawOrgan>().Count());

    public static GainClawMutation? Create(MutationContext context)
    {
        var random = context.Random;

        // As likely to be nearer the front than that as nearer the back.
        var end = random.NextSingle() < 0.5f ? 0 : 180;
        var angle = float.Lerp(LikeliestAngle, end, float.Pow(random.NextSingle(), context.World.Get<ClawSettings>().NewClawFocus));
        var side = random.NextSingle() < 0.5f ? 1 : -1;

        var origin = context.CreateOrigin();
        return new(origin, side * angle, BlankWires.PickInto(context, ClawEffector.GetId(origin.Id.GetOrganId())));
    }

    /// <summary>
    /// Where it starts out, in degrees off straight ahead.
    /// </summary>
    public float Direction { get; } = direction;

    /// <summary>
    /// The blank connections to its <see cref="ClawEffector"/>.
    /// </summary>
    public BlankWires Wires { get; } = wires;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        var rules = builder.World.Get<ClawSettings>();
        var claw = builder.AddOrgan<ClawOrgan>(
            Id.GetOrganId(),
            body,
            (nameof(ClawOrgan.Direction), new(Direction)),
            (nameof(ClawOrgan.Reach), new(rules.NewClawReach)),
            (nameof(ClawOrgan.Strength), new(rules.NewClawStrength)));

        var effector = builder.AddOrgan<ClawEffector>(ClawEffector.GetId(claw.Id), claw);
        Wires.Connect(effector.Id, builder);
    }
}