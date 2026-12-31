using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Forms an <see cref="AddingNeuron"/> in the middle of a connection.
/// </summary>
[Mutation]
public sealed class FormAddingNeuronMutation(MutationOrigin origin, ImmutableArray<MutationId> undone, BlankWires? wires = null) : FormNeuronMutationBase<AddingNeuron>(origin, undone, wires), IMutation<FormAddingNeuronMutation>, IUndoingMutation
{
    public static string Name => "form an adding neuron";

    public static float Likelihood => AnyLikelihood * 0.3f;

    public static float GetLikelihoodFactor(MutationContext context) => SmallBrains.GetNeuronFactor(context);

    public static FormAddingNeuronMutation? Create(MutationContext context) => IsUsed(context) ? new(context.CreateOrigin(), context.AddedBy, BlankWires.PickFor(context)) : null;
}
