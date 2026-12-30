using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// What forming each kind of neuron in the middle of a connection has in common.
/// </summary>
/// <remarks>
/// The neuron replaces the connection, with one into it with a weight of 1, and one out of it with the weight the old one had. So to begin with it
/// passes on much the same.
/// </remarks>
public abstract class FormNeuronMutationBase<TNeuron>(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<ConnectionOrgan>(origin)
    where TNeuron : NeuronBase, IOrgan<TNeuron>
{
    /// <summary>
    /// The chance of any kind of neuron forming on a connection.
    /// </summary>
    protected const float AnyLikelihood = 0.003f;

    /// <summary>
    /// Whether anything ever comes from a connection. Passing on nothing through a neuron as well is still nothing.
    /// </summary>
    protected static bool IsUsed(MutationContext context) => GetSource(context).Constant != 0;

    /// <summary>
    /// What a connection comes from.
    /// </summary>
    protected static IReceptor GetSource(MutationContext context) => (IReceptor)context.Sabpole.Body.Find(((ConnectionOrgan)context.Organ).Source)!;

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(ConnectionOrgan connection, BodyBuilder builder)
    {
        var neuron = builder.AddOrgan<TNeuron>(Id.GetOrganId(), builder.Body);
        neuron.FormedOn = new(connection.Source, connection.Target, ((IReceptor)builder.Body.Find(connection.Source)!).Unsplit);

        builder.Connect(connection.Source, neuron.Id, 1);
        ConnectOutput(neuron, connection, builder);
    }

    /// <summary>
    /// Connects the new neuron to where the connection goes, and does whatever happens to that.
    /// </summary>
    protected virtual void ConnectOutput(TNeuron neuron, ConnectionOrgan connection, BodyBuilder builder)
    {
        builder.Connect(neuron.Id, connection.Target, connection.Weight.Value, connection.Plasticity.Value);
        builder.RemoveOrgan(connection, Undone);
    }
}
