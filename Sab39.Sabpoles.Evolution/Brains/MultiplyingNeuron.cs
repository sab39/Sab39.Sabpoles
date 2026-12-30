using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Multiplies what comes from whatever it formed after by one plus everything else.
/// </summary>
/// <remarks>
/// So with nothing else coming in it's the same as an ordinary one, and a weak connection from something else only changes it a little. A
/// connection of -1 from <see cref="AlwaysOnReceptor"/> cancels the one, for multiplying by only what else comes in.
/// </remarks>
[Organ]
public sealed class MultiplyingNeuron(OrganContext context) : NeuronBase(context), IOrgan<MultiplyingNeuron>
{
    public static string Name => "multiplying neuron";

    public static MultiplyingNeuron Create(OrganContext context) => new(context);

    public override float Combine(ReadOnlySpan<NeuronInput> inputs, World world)
    {
        var (main, others) = (0f, 0f);
        foreach (var (source, signal) in inputs)
        {
            if (source.Unsplit == FormedOn?.UnsplitSource) main += signal; else others += signal;
        }

        return main * (1 + others);
    }
}
