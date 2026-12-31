using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Forms a <see cref="ChangeNeuron"/> beside a connection.
/// </summary>
/// <remarks>
/// It can't pass on what the connection does, so it leaves that where it is, and starts with a weak connection of its own.
/// </remarks>
[Mutation]
public sealed class FormChangeNeuronMutation(MutationOrigin origin, ImmutableArray<MutationId> undone, float weight, BlankWires? wires = null)
    : FormNeuronMutationBase<ChangeNeuron>(origin, undone, wires), IMutation<FormChangeNeuronMutation>
{
    public static string Name => "form a change neuron";

    public static float Likelihood => AnyLikelihood * 0.25f;

    public static float GetLikelihoodFactor(MutationContext context) => SmallBrains.GetNeuronFactor(context);

    /// <remarks>
    /// Not on a connection from something that never changes.
    /// </remarks>
    public static FormChangeNeuronMutation? Create(MutationContext context)
        => IsUsed(context) && GetSource(context).Constant is null ? new(context.CreateOrigin(), context.AddedBy, NewConnection.PickWeight(context.World, context.Random), BlankWires.PickFor(context)) : null;

    /// <summary>
    /// What the weight of the connection out of it starts as.
    /// </summary>
    public float Weight { get; } = weight;

    protected override void ConnectOutput(ChangeNeuron neuron, ConnectionOrgan connection, BodyBuilder builder)
        => builder.Connect(neuron.Id, connection.Target, Weight);
}
