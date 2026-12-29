using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Forms a <see cref="ChangeNeuron"/> beside a connection.
/// </summary>
/// <remarks>
/// It can't pass on what the connection does, so it leaves that where it is, and starts with a weak connection of its own.
/// </remarks>
[Mutation]
public sealed class FormChangeNeuronMutation(MutationContext<ConnectionOrgan> context)
    : FormNeuronMutationBase<ChangeNeuron>(context), IMutation<FormChangeNeuronMutation>
{
    public static string Name => "form a change neuron";

    public static float Likelihood => AnyLikelihood * 0.25f;

    /// <remarks>
    /// Not on a connection from something that never changes.
    /// </remarks>
    public static FormChangeNeuronMutation? Create(MutationContext context)
        => IsUsed(context) && context.For<ConnectionOrgan>().Organ.Source != AlwaysOnReceptor.UniqueId ? new(context.For<ConnectionOrgan>()) : null;

    private readonly float weight = NewConnection.PickWeight(context.Random);

    protected override void ConnectOutput(ChangeNeuron neuron, ConnectionOrgan connection, BodyBuilder builder)
        => builder.Connect(neuron.Id, connection.Target, this.weight);
}
