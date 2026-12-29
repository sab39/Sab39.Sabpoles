using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Forms a <see cref="LowestNeuron"/> in the middle of a connection.
/// </summary>
[Mutation]
public sealed class FormLowestNeuronMutation(MutationContext<ConnectionOrgan> context) : FormNeuronMutationBase<LowestNeuron>(context), IMutation<FormLowestNeuronMutation>
{
    public static string Name => "form a lowest neuron";

    public static float Likelihood => AnyLikelihood * 0.1f;

    public static FormLowestNeuronMutation? Create(MutationContext context) => IsUsed(context) ? new(context.For<ConnectionOrgan>()) : null;
}
