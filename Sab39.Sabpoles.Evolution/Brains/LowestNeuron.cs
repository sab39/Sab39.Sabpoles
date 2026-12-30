using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Takes only the lowest of what comes in.
/// </summary>
/// <remarks>
/// What comes from halves of the same thing is added up first, since each only passes on half as much. A connection from
/// <see cref="AlwaysOffReceptor"/> as well stops it going above 0.
/// </remarks>
[Organ]
public sealed class LowestNeuron(OrganContext context) : NeuronBase(context), IOrgan<LowestNeuron>
{
    public static string Name => "lowest neuron";

    public static LowestNeuron Create(OrganContext context) => new(context);

    public override bool NoticesZero => true;

    public override float Combine(ReadOnlySpan<NeuronInput> inputs, World world) => Choose(inputs, float.Min);
}
