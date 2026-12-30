using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Adds up everything that comes in and takes away the recent average of that, so it goes by how it's changing.
/// </summary>
[Organ]
public sealed class ChangeNeuron(OrganContext context) : NeuronBase(context), IOrgan<ChangeNeuron>
{
    public static string Name => "change neuron";

    public static ChangeNeuron Create(OrganContext context) => new(context);

    /// <summary>
    /// The recent average, or null before anything has come in.
    /// </summary>
    [State]
    public float? Average { get; private set; }

    public override void Reset() => Average = null;

    /// <remarks>
    /// It can't pass on what a connection does, so it leaves that where it is.
    /// </remarks>
    public override bool FormsBeside => true;

    public override float Combine(ReadOnlySpan<NeuronInput> inputs, World world)
    {
        var rules = world.Get<BrainSettings>();
        var averageStep = float.Min(1, 1 / (rules.ChangeMemory * rules.BrainStepsPerSecond));

        var total = Add(inputs);
        var difference = total - (Average ?? total);
        Average = (Average ?? total) + (difference * averageStep);

        return difference;
    }
}
