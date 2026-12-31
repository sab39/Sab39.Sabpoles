using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Forms a <see cref="HighestNeuron"/> in the middle of a connection.
/// </summary>
[Mutation]
public sealed class FormHighestNeuronMutation(MutationOrigin origin, ImmutableArray<MutationId> undone, BlankWires? wires = null) : FormNeuronMutationBase<HighestNeuron>(origin, undone, wires), IMutation<FormHighestNeuronMutation>, IUndoingMutation
{
    public static string Name => "form a highest neuron";

    public static float Likelihood => AnyLikelihood * 0.1f;

    public static float GetLikelihoodFactor(MutationContext context) => SmallBrains.GetNeuronFactor(context);

    public static FormHighestNeuronMutation? Create(MutationContext context) => IsUsed(context) ? new(context.CreateOrigin(), context.AddedBy, BlankWires.PickFor(context, noticesZero: true)) : null;
}
