using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Forms a <see cref="MultiplyingNeuron"/> in the middle of a connection.
/// </summary>
[Mutation]
public sealed class FormMultiplyingNeuronMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : FormNeuronMutationBase<MultiplyingNeuron>(origin, undone), IMutation<FormMultiplyingNeuronMutation>, IUndoingMutation
{
    public static string Name => "form a multiplying neuron";

    public static float Likelihood => AnyLikelihood * 0.25f;

    public static float GetLikelihoodFactor(MutationContext context) => SmallBrains.GetNeuronFactor(context);

    public static FormMultiplyingNeuronMutation? Create(MutationContext context) => IsUsed(context) ? new(context.CreateOrigin(), context.AddedBy) : null;
}
