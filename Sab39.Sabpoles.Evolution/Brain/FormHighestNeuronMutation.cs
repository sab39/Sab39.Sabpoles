using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Forms a <see cref="HighestNeuron"/> in the middle of a connection.
/// </summary>
[Mutation]
public sealed class FormHighestNeuronMutation(MutationContext<ConnectionOrgan> context) : FormNeuronMutationBase<HighestNeuron>(context), IMutation<FormHighestNeuronMutation>
{
    public static string Name => "form a highest neuron";

    public static float Likelihood => AnyLikelihood * 0.1f;

    public static FormHighestNeuronMutation? Create(MutationContext context) => IsUsed(context) ? new(context.For<ConnectionOrgan>()) : null;
}
