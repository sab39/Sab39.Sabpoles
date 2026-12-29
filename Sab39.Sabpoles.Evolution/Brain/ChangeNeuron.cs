using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Adds up everything that comes in and takes away the recent average of that, so it goes by how it's changing.
/// </summary>
[Organ]
public sealed class ChangeNeuron(OrganContext context) : NeuronBase(context), IOrgan<ChangeNeuron>
{
    public static string Name => "change neuron";

    public static ChangeNeuron Create(OrganContext context) => new(context);

    /// <summary>
    /// How much of the way to the latest value the average goes in each step. It starts out as an average over about two seconds, at 20 steps a second.
    /// </summary>
    public float AverageStep { get; set; } = 1f / 40;

    /// <summary>
    /// The recent average, or null before anything has come in.
    /// </summary>
    public float? Average { get; set; }

    public override float Combine(ReadOnlySpan<NeuronInput> inputs)
    {
        var total = Add(inputs);
        var difference = total - (Average ?? total);
        Average = (Average ?? total) + (difference * AverageStep);

        return difference;
    }
}
