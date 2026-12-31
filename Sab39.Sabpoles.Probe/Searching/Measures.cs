using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// What a world has been like, worked out from its history: what the goals are judged by, and what might show that it's
/// only meeting them by cheating.
/// </summary>
/// <remarks>
/// Since it was last out of range, or if it isn't in range, since it got past founding. "Now" is the last quarter of that.
/// </remarks>
internal sealed record Measures
{
    /// <summary>
    /// How much time this covers.
    /// </summary>
    public float Hours { get; init; }

    public float Population { get; init; }

    // Now.
    public float FinShare { get; init; }
    public float TailShare { get; init; }
    public float EyeShare { get; init; }
    public float Neurons { get; init; }
    public float Connections { get; init; }

    /// <summary>
    /// The share that have fins, a tail and at least three connected neurons.
    /// </summary>
    public float AbleShare { get; init; }

    /// <summary>
    /// The share that have all that and an eye as well. Nothing needs any, but the more the better.
    /// </summary>
    public float ShareWithEverything { get; init; }

    /// <summary>
    /// The median number of hidden neurons.
    /// </summary>
    public float MedianNeurons { get; init; }

    /// <summary>
    /// How many separate clusters of plants there are with sabpoles living in them.
    /// </summary>
    public float Clusters { get; init; }

    /// <summary>
    /// How many genetically separate groups of sabpoles there are, which might be species.
    /// </summary>
    public float Species { get; init; }

    // Now, compared with the first quarter.
    public float NeuronGrowth { get; init; }
    public float ConnectionGrowth { get; init; }

    /// <summary>
    /// How well a straight line fits the median generation since the world got past founding, up to 1. 0 if it isn't rising.
    /// </summary>
    public float GenerationStraightness { get; init; }

    public float GenerationsPerHour { get; init; }
    public int MedianGeneration { get; init; }

    public float BirthsPerHour { get; init; }
    public float DeathsPerHour { get; init; }
    public float FoundersPerHour { get; init; }

    /// <summary>
    /// How old they were when they died, on average, in seconds.
    /// </summary>
    public float LifeExpectancy { get; init; }

    /// <summary>
    /// The share of deaths that were from each cause.
    /// </summary>
    public Dictionary<string, float> Deaths { get; init; } = [];

    /// <summary>
    /// The share of energy that was spent on each thing.
    /// </summary>
    public Dictionary<string, float> Spent { get; init; } = [];

    /// <summary>
    /// How near the range it's meant to be in the population is: 1 anywhere in it, down to 0 as far outside it as <see cref="Goals.Leeway"/> allows.
    /// </summary>
    public float Closeness(Goals goals)
    {
        var timesOutside = float.Max(1, float.Max(Population / goals.MostSabpoles, goals.LeastSabpoles / float.Max(1, Population)));
        return float.Max(0, 1 - ((timesOutside - 1) / (goals.Leeway - 1)));
    }

    /// <summary>
    /// How near enough of them having fins, a tail and a brain it is, from 0 to 1.
    /// </summary>
    public float AbleProgress(Goals goals) => Towards(goals.AbleShare, AbleShare);

    /// <summary>
    /// How near having separate species, or failing that the ideal number of clusters, it is, from 0 to 1.
    /// </summary>
    public float SeparationProgress(Goals goals) => float.Max(Towards(goals.LeastClustersOrSpecies, Species), Towards(goals.IdealClusters, Clusters));

    private static float Towards(float goal, float value) => value >= goal ? 1 : value / goal;

    /// <summary>
    /// What's wrong with it after this many hours in range, going by everything but its population, or null.
    /// </summary>
    public string? Failure(Goals goals, float hours)
    {
        if (hours >= goals.StraightAfterHours && GenerationStraightness < goals.GenerationStraightness) return Failures.NotStraight;
        if (float.Max(Clusters, Species) < goals.LeastClustersOrSpecies) return Failures.TooFewClustersOrSpecies;
        if (hours >= goals.AbleAfterHours && AbleShare <= goals.AbleShare) return Failures.TooFewAble;
        if (hours < goals.BrainGrowthAfterHours) return null;


        var hasBrains = NeuronGrowth >= goals.BrainGrowth && ConnectionGrowth >= goals.BrainGrowth;

        return hasBrains ? null : Failures.SimplerBrains;
    }

    public static Measures? Of(PopulationHistory history, Progress progress)
    {
        List<Sample> samples = [.. history.Samples];
        if (history.Latest is { } latest && (samples is not [.., var last] || last.Seconds < latest.Seconds)) samples.Add(latest);

        // Founding is over when the average says so, so samples a little before that already count.
        var pastFounding = Since(samples, progress.PastFoundingAt ?? 0);
        var covered = progress.Where is Progress.Whereabouts.InRange ? Since(samples, progress.Since) : pastFounding;
        if (covered.Count < 2) return null;

        var (start, end) = (covered[0], covered[^1]);
        var hours = (end.Seconds - start.Seconds) / 3600;
        if (hours <= 0) return null;

        var early = covered.TakeWhile(sample => sample.Seconds <= start.Seconds + (hours * 900)).ToList();
        var now = Since(covered, end.Seconds - (hours * 900));

        double during(Total total) => end[total] - start[total];
        float perHour(Total total) => (float)during(total) / hours;
        double spent(EnergyUse use) => end.Spent(use) - start.Spent(use);

        var died = double.Max(1, during(Total.Died));
        var spentAltogether = double.Max(1, EnergyUses.All.Sum(spent));
        var (slope, straightness) = Line(pastFounding);
        var (neurons, connections) = (Mean(now, Spread.Neurons), Mean(now, Spread.Connections));

        return new()
        {
            Hours = hours,
            Population = (float)covered.Average(sample => sample.Population),
            FinShare = ShareWith(now, Spread.FinSize),
            TailShare = ShareWith(now, Spread.TailLength),
            EyeShare = ShareWith(now, Spread.Eyes),
            Neurons = neurons,
            Connections = connections,
            AbleShare = now.Average(sample => sample[Level.HaveFinsTailAndBrain]),
            ShareWithEverything = now.Average(sample => sample[Level.HaveEverything]),
            MedianNeurons = (float)now.Average(sample => sample[Spread.Neurons].Median),
            Species = now.Average(sample => sample[Level.GeneticGroups]),
            Clusters = now.Average(sample => sample[Level.Clusters]),
            NeuronGrowth = neurons / float.Max(0.01f, Mean(early, Spread.Neurons)),
            ConnectionGrowth = connections / float.Max(0.01f, Mean(early, Spread.Connections)),
            GenerationStraightness = straightness,
            GenerationsPerHour = slope,
            MedianGeneration = end[Spread.Generation].Median,
            BirthsPerHour = perHour(Total.Born),
            DeathsPerHour = perHour(Total.Died),
            FoundersPerHour = perHour(Total.Spawned),
            LifeExpectancy = (float)(during(Total.AgeAtDeath) / died),
            Deaths = new()
            {
                ["giving birth"] = (float)(during(Total.DiedInChildbirth) / died),
                ["injury"] = (float)(during(Total.DiedInjured) / died),
                ["newborn"] = (float)(during(Total.DiedNewborn) / died),
                ["old age"] = (float)(during(Total.DiedWornOut) / died),
                ["hunger"] = (float)(during(Total.DiedHungry) / died),
            },
            Spent = EnergyUses.All.ToDictionary(use => $"{use}", use => (float)(spent(use) / spentAltogether)),
        };
    }

    private static List<Sample> Since(List<Sample> samples, float seconds) => [.. samples.SkipWhile(sample => sample.Seconds < seconds)];

    private static float ShareWith(List<Sample> samples, Spread spread)
        => (float)samples.Sum(sample => (double)sample[spread].Total) / float.Max(1, samples.Sum(sample => (float)sample.Population));

    /// <summary>
    /// How much of something each sabpole has on average.
    /// </summary>
    private static float Mean(List<Sample> samples, Spread spread)
    {
        var (total, count) = (0.0, 0.0);
        foreach (var tally in samples.Select(sample => sample[spread]))
        {
            for (var value = tally.Lowest; value <= tally.Highest; value++) total += (double)value * tally[value];
            count += tally.Total;
        }

        return (float)(total / double.Max(1, count));
    }

    /// <summary>
    /// The line that best fits the median generation: how many generations it rises by an hour, and how well it fits, as
    /// the share of all the variation there is that it accounts for.
    /// </summary>
    private static (float PerHour, float Straightness) Line(List<Sample> samples)
    {
        if (samples.Count < 3) return (0, 0);

        List<(double X, double Y)> points = [.. samples.Select(sample => ((double)sample.Seconds / 3600, (double)sample[Spread.Generation].Median))];
        var (meanX, meanY) = (points.Average(point => point.X), points.Average(point => point.Y));

        var spreadX = points.Sum(point => (point.X - meanX) * (point.X - meanX));
        var spreadY = points.Sum(point => (point.Y - meanY) * (point.Y - meanY));
        var together = points.Sum(point => (point.X - meanX) * (point.Y - meanY));
        if (spreadX <= 0 || spreadY <= 0) return (0, 0);

        return ((float)(together / spreadX), together <= 0 ? 0 : (float)(together * together / (spreadX * spreadY)));
    }
}
