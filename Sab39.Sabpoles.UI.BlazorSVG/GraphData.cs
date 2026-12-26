using Sab39.Sabpoles.Engine;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// What every graph on the dashboard draws from, worked out once for all of them.
/// </summary>
public sealed class GraphData
{
    /// <param name="history">What to show, which has to have taken stock at least once.</param>
    public GraphData(PopulationHistory history)
    {
        History = history;
        Now = history.Latest ?? throw new ArgumentException("There's nothing in it yet.", nameof(history));

        // Up to now, which might be since the last sample that was kept.
        List<Sample> samples = [.. history.Samples];
        if (samples is not [.., var newest] || newest != Now) samples.Add(Now);

        Samples = samples;
        Points = Thinned(MostPoints);
        Hovers = Thinned(MostHovers);
    }

    public PopulationHistory History { get; }

    public Sample Now { get; }

    /// <summary>
    /// Every sample there is, up to now.
    /// </summary>
    public IReadOnlyList<Sample> Samples { get; }

    /// <summary>
    /// The samples lines are drawn through.
    /// </summary>
    public IReadOnlyList<Sample> Points { get; }

    /// <summary>
    /// The samples there are places along a graph for, that say what was there when they're pointed at.
    /// </summary>
    public IReadOnlyList<Sample> Hovers { get; }

    public float First => Samples[0].Seconds;
    public float Last => Now.Seconds;

    private const int MostPoints = 300;
    private const int MostHovers = 100;

    /// <summary>
    /// Evenly spread samples, no more than <paramref name="most"/> or so, always with the last.
    /// </summary>
    private List<Sample> Thinned(int most)
    {
        var step = ((Samples.Count - 1) / most) + 1;
        return [.. Samples.Where((_, index) => (Samples.Count - 1 - index) % step == 0)];
    }

    /// <summary>
    /// The last sample from at least this long before a time, or the first if none is.
    /// </summary>
    public Sample Before(float seconds, float by)
    {
        var (low, high) = (0, Samples.Count - 1);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (Samples[middle].Seconds <= seconds - by) low = middle; else high = middle - 1;
        }

        return Samples[low];
    }

    /// <summary>
    /// How long, in seconds, what happens is counted over to say how often it does: a minute, or more once there's
    /// enough history that a minute wouldn't show.
    /// </summary>
    public float Window => float.Max(60, (Last - First) / 40);
}
