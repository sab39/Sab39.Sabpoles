using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Gains <see cref="FinsOrgan"/>, as weak as fins can be, and a <see cref="ThrustEffector"/> to use them with, connected by nothing but <see cref="BlankWires"/>.
/// </summary>
[Mutation]
public sealed class GainFinsMutation(MutationOrigin origin, BlankWires wires) : MutationBase<SabpoleBody>(origin), IMutation<GainFinsMutation>
{
    public static string Name => "gain fins";

    public static float Likelihood => 0.04f;

    public static float DistanceWeight => 3;

    public static float HueShiftScale => 3;

    public static GainFinsMutation? Create(MutationContext context)
        => context.Sabpole.Body.GetOrgan(FinsOrgan.UniqueId) is not null ? null : new(context.CreateOrigin(), BlankWires.PickInto(context, ThrustEffector.UniqueId));

    /// <summary>
    /// The blank connections to thrust, or none if it had that already.
    /// </summary>
    public BlankWires Wires { get; } = wires;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        builder.AddOrgan<FinsOrgan>(FinsOrgan.UniqueId, body, (nameof(FinsOrgan.Strength), new(FinsOrgan.Weakest)));
        builder.AddOrgan<ThrustEffector>(ThrustEffector.UniqueId, body);
        Wires.Connect(ThrustEffector.UniqueId, builder);
    }
}
