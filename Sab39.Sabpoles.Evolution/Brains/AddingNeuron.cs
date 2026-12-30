using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Adds up everything that comes in. The ordinary kind.
/// </summary>
[Organ]
public sealed class AddingNeuron(OrganContext context) : NeuronBase(context), IOrgan<AddingNeuron>
{
    public static string Name => "adding neuron";

    public static AddingNeuron Create(OrganContext context) => new(context);

    public override float Combine(ReadOnlySpan<NeuronInput> inputs, World world) => Add(inputs);
}
