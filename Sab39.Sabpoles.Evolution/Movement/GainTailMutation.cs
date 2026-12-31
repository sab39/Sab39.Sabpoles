using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Gains a <see cref="TailOrgan"/>, as short as a tail can be, with a <see cref="ThrustEffector"/> to hold still with and a <see cref="TurnEffector"/>.
/// </summary>
/// <remarks>
/// Nothing is connected to either but <see cref="BlankWires"/>.
/// </remarks>
[Mutation]
public sealed class GainTailMutation(MutationOrigin origin, BlankWires turnWires, BlankWires thrustWires) : MutationBase<SabpoleBody>(origin), IMutation<GainTailMutation>
{
    public static string Name => "gain a tail";

    public static float Likelihood => 0.04f;

    public static float DistanceWeight => 3;

    public static float HueShiftScale => 3;

    public static GainTailMutation? Create(MutationContext context)
        => context.Sabpole.Body.GetOrgan(TailOrgan.UniqueId) is not null ? null : new(context.CreateOrigin(), BlankWires.PickInto(context, TurnEffector.UniqueId), BlankWires.PickInto(context, ThrustEffector.UniqueId));

    /// <summary>
    /// The blank connections to turning.
    /// </summary>
    public BlankWires TurnWires { get; } = turnWires;

    /// <summary>
    /// The blank connections to thrust, or none if it had that already.
    /// </summary>
    public BlankWires ThrustWires { get; } = thrustWires;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        builder.AddOrgan<TailOrgan>(TailOrgan.UniqueId, body, (nameof(TailOrgan.Length), new(TailOrgan.Shortest)));
        builder.AddOrgan<ThrustEffector>(ThrustEffector.UniqueId, body);
        builder.AddOrgan<TurnEffector>(TurnEffector.UniqueId, body);
        TurnWires.Connect(TurnEffector.UniqueId, builder);
        ThrustWires.Connect(ThrustEffector.UniqueId, builder);
    }
}
