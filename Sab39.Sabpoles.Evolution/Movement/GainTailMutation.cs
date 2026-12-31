using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Gains a <see cref="TailOrgan"/>, as short as a tail can be, with a <see cref="ThrustEffector"/> to hold still with and a <see cref="TurnEffector"/>.
/// </summary>
/// <remarks>
/// It comes with a neuron that turns it towards nourishment when it's less than half full, and away when it's more, harder the further from half.
/// </remarks>
[Mutation]
public sealed class GainTailMutation(MutationOrigin origin, BlankWires? wires = null) : MutationBase<SabpoleBody>(origin), IMutation<GainTailMutation>
{
    public static string Name => "gain a tail";

    public static float Likelihood => 0.04f;

    public static float DistanceWeight => 3;

    public static GainTailMutation? Create(MutationContext context)
        => context.Sabpole.Body.GetOrgan(TailOrgan.UniqueId) is not null ? null : new(context.CreateOrigin(), BlankWires.PickInto(context, TurnEffector.UniqueId, SteeringNeuronId));

    /// <summary>
    /// The ID of the neuron that decides how to turn. It's always the same, so gaining a tail twice only gives it one.
    /// </summary>
    public static OrganId SteeringNeuronId { get; } = "steering";

    /// <summary>
    /// The blank connections it comes with, or null if it's from before it did.
    /// </summary>
    public BlankWires? Wires { get; } = wires;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        builder.AddOrgan<TailOrgan>(TailOrgan.UniqueId, body, (nameof(TailOrgan.Length), new(TailOrgan.Shortest)));
        builder.AddThrust();
        builder.AddOrgan<TurnEffector>(TurnEffector.UniqueId, body);

        var steering = builder.AddOrgan<MultiplyingNeuron>(SteeringNeuronId, body);
        steering.FormedOn = new(NourishmentReceptor.UniqueId, TurnEffector.UniqueId, NourishmentReceptor.UniqueId);

        builder.Connect(NourishmentReceptor.UniqueId, SteeringNeuronId, 1);
        builder.Connect(AlwaysOnReceptor.UniqueId, SteeringNeuronId, -1);
        builder.Connect(EnergyReceptor.UniqueId, SteeringNeuronId, -1);
        // Weak, so that it only ever turns gently, and cheaply, until it learns or evolves to try harder.
        builder.Connect(SteeringNeuronId, TurnEffector.UniqueId, 0.3f);
        Wires?.Connect(TurnEffector.UniqueId, builder);
    }
}
