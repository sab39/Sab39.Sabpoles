using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Forms a <see cref="LowestNeuron"/> in the middle of a connection.
/// </summary>
[Mutation]
public sealed class FormLowestNeuronMutation(MutationOrigin origin, ImmutableArray<MutationId> undone, BlankWires? wires = null) : FormNeuronMutationBase<LowestNeuron>(origin, undone, wires), IMutation<FormLowestNeuronMutation>, IUndoingMutation
{
    public static string Name => "form a lowest neuron";

    public static float Likelihood => AnyLikelihood * 0.1f;

    public static float GetLikelihoodFactor(MutationContext context) => SmallBrains.GetNeuronFactor(context);

    public static FormLowestNeuronMutation? Create(MutationContext context) => IsUsed(context) ? new(context.CreateOrigin(), context.AddedBy, BlankWires.PickFor(context, noticesZero: true)) : null;
}
