using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Gains <see cref="FinsOrgan"/>, as weak as fins can be, and a <see cref="ThrustEffector"/> to use them with.
/// </summary>
[Mutation]
public sealed class GainFinsMutation(MutationOrigin origin, BlankWires? wires = null) : MutationBase<SabpoleBody>(origin), IMutation<GainFinsMutation>
{
    public static string Name => "gain fins";

    public static float Likelihood => 0.04f;

    public static float DistanceWeight => 3;

    public static GainFinsMutation? Create(MutationContext context)
        => context.Sabpole.Body.GetOrgan(FinsOrgan.UniqueId) is not null ? null : new(context.CreateOrigin(), BlankWires.PickInto(context, ThrustEffector.UniqueId, PlantsReceptor.UniqueId));

    /// <summary>
    /// The blank connections it comes with, or null if it's from before it did.
    /// </summary>
    public BlankWires? Wires { get; } = wires;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        builder.AddOrgan<FinsOrgan>(FinsOrgan.UniqueId, body, (nameof(FinsOrgan.Strength), new(FinsOrgan.Weakest)));
        builder.AddThrust();
        Wires?.Connect(ThrustEffector.UniqueId, builder);
    }
}
