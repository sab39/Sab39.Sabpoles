using Sab39.Core.Components;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// How a run's population has changed since it started or was loaded, for watching. Nothing in the
/// simulation reads it, and it isn't saved.
/// </summary>
/// <remarks>
/// It takes stock once a simulated second. Not all of that is kept: whenever there gets to be too much of it, it
/// forgets every other sample and keeps them half as often from then on. So it always goes all the way back, and
/// never gets any bigger.
/// </remarks>
public sealed class PopulationHistory : IChangeNotifier
{
    /// <summary>
    /// What the population was like at one moment.
    /// </summary>
    /// <param name="Seconds">How long the world had been running, in simulated seconds.</param>
    /// <param name="Generations">How many were of each generation.</param>
    /// <param name="Ages">How many were of each age, on the scale of <see cref="AgeScale"/>.</param>
    /// <param name="Neurons">How many had each number of hidden neurons.</param>
    /// <param name="Eyes">How many had each number of eyes, leaving out those with none.</param>
    /// <param name="PlantArea">How much area the plants had, a dying one counting for less the less fresh it was.</param>
    /// <param name="Born">How many had been born by then since the run started or was loaded, not counting founders.</param>
    /// <param name="Died">How many had died by then.</param>
    /// <param name="Spawned">How many founders had appeared by then.</param>
    public sealed record Sample(
        float Seconds,
        Tally Generations,
        Tally Ages,
        Tally Neurons,
        Tally Eyes,
        int WithFins,
        int WithTail,
        Fullness Fullness,
        int Pregnant,
        int Plants,
        float PlantArea,
        int Born,
        int Died,
        int Spawned)
    {
        public int Population => Generations.Total;
    }

    /// <summary>
    /// How many were how full of energy: under 20%, under 50%, up to 80%, and over that.
    /// </summary>
    public readonly record struct Fullness(int Starving, int Hungry, int Comfortable, int Full);

    private const int MostSamples = 1200;

    private readonly List<Sample> samples = [];

    /// <summary>
    /// Every sample there is, oldest first.
    /// </summary>
    public IReadOnlyList<Sample> Samples => this.samples;

    /// <summary>
    /// How things were when it last took stock, which might be since the last sample. Null before the first tick.
    /// </summary>
    public Sample? Latest { get; private set; }

    // The most there's been at any time, which might not be in any sample that's still there.

    public int MostSabpoles { get; private set; }
    public int HighestGeneration { get; private set; }
    public int MostNeurons { get; private set; }
    public int MostEyes { get; private set; }

    /// <summary>
    /// How many sabpoles have been each age, on the scale of <see cref="AgeScale"/>, added up over every time it's
    /// taken stock.
    /// </summary>
    private readonly List<long> ages = [];

    /// <summary>
    /// The age, on the scale of <see cref="AgeScale"/>, that this share of all the sabpoles there have been at any
    /// time were younger than.
    /// </summary>
    public float AgePercentile(float share)
    {
        var left = share * this.ages.Sum();
        foreach (var (step, count) in this.ages.Index())
        {
            if (count > 0 && left <= count) return step + (float)(left / count);

            left -= count;
        }

        return this.ages.Count;
    }

    /// <summary>
    /// Raised at the end of a tick in which it took stock.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// How often it takes stock, in simulated milliseconds.
    /// </summary>
    private const long StockInterval = 1000;

    private long nextStock = long.MinValue;

    private long sampleInterval = StockInterval;
    private long nextSample = long.MinValue;

    /// <summary>
    /// Takes stock if it's time to.
    /// </summary>
    internal void Update(SabpolesSpace space, long millis)
    {
        if (millis < this.nextStock) return;

        this.nextStock = millis + StockInterval;

        var latest = TakeStock(space, millis);
        Latest = latest;

        MostSabpoles = int.Max(MostSabpoles, latest.Population);
        HighestGeneration = int.Max(HighestGeneration, latest.Generations.Highest);
        MostNeurons = int.Max(MostNeurons, latest.Neurons.Highest);
        MostEyes = int.Max(MostEyes, latest.Eyes.Highest);

        while (this.ages.Count <= latest.Ages.Highest) this.ages.Add(0);
        for (var step = latest.Ages.Lowest; step <= latest.Ages.Highest; step++) this.ages[step] += latest.Ages[step];

        if (millis >= this.nextSample) Keep(latest, millis);

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Keep(Sample sample, long millis)
    {
        this.nextSample = millis + this.sampleInterval;
        this.samples.Add(sample);
        if (this.samples.Count < MostSamples) return;

        List<Sample> kept = [.. this.samples.Where((_, index) => index % 2 == 0)];
        this.samples.Clear();
        this.samples.AddRange(kept);
        this.sampleInterval *= 2;
    }

    private static Sample TakeStock(SabpolesSpace space, long millis)
    {
        List<Sabpole> sabpoles = [.. space.GameObjects.OfType<Sabpole>()];

        Tally tally(Func<Sabpole, int> valueOf) => Tally.Of([.. sabpoles.Select(valueOf)]);
        int fuller(float than) => sabpoles.Count(sabpole => sabpole.EnergyFraction >= than);

        // Exactly 80% is still only comfortable, but it's never exactly anything.
        var (fed, comfortable, full) = (fuller(0.2f), fuller(0.5f), fuller(0.8f));

        return new(
            millis / 1000f,
            tally(sabpole => sabpole.Genome.Generation),
            tally(sabpole => AgeScale.StepAt(sabpole.Age)),
            tally(sabpole => sabpole.Genome.Brain.Hidden.Length),
            Tally.Of([.. sabpoles.Select(sabpole => sabpole.Genome.Brain.Eyes.Length).Where(eyes => eyes > 0)]),
            sabpoles.Count(sabpole => sabpole.Genome.MuscleStrength > 0),
            sabpoles.Count(sabpole => sabpole.Genome.TailLength > 0),
            new(sabpoles.Count - fed, fed - comfortable, comfortable - full, full),
            sabpoles.Count(sabpole => sabpole.Pregnancy is not null),
            space.Grid.PlantCount,
            space.Grid.Squares.Sum(square => square.Plants.Sum(plant => plant.FreshArea)),
            space.Births,
            space.Deaths,
            space.FoundersSpawned);
    }
}

/// <summary>
/// The scale ages are counted on: in steps that get longer the older it is, each about 5% longer than the last, so
/// that a few hundred are enough for anything from a second to days.
/// </summary>
public static class AgeScale
{
    private const float Ratio = 1.05f;

    /// <summary>
    /// The step that an age, in seconds, is in.
    /// </summary>
    public static int StepAt(float seconds) => (int)float.Log(1 + seconds, Ratio);

    /// <summary>
    /// The age, in seconds, at a point on the scale, which can be partway through a step.
    /// </summary>
    public static float SecondsAt(float point) => float.Pow(Ratio, point) - 1;
}
