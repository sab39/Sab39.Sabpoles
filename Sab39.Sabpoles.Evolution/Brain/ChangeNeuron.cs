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
    /// How much of the way to the latest value the average goes in each step, which makes it an average over about two seconds.
    /// </summary>
    private const float AverageStep = 1f / 40;

    /// <summary>
    /// The recent average, or null before anything has come in.
    /// </summary>
    private float? average;

    public override float Combine(IReadOnlyList<NeuronInput> inputs)
    {
        var total = inputs.Sum(input => input.Signal);
        var difference = total - (this.average ?? total);
        this.average = (this.average ?? total) + (difference * AverageStep);

        return difference;
    }
}
