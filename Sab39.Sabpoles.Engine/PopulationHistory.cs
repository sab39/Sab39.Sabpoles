using Sab39.Core.Components;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// How a run's population has changed since it started or was loaded, for watching. Nothing in the
/// simulation reads it, and it isn't saved.
/// </summary>
/// <remarks>
/// It starts out a second apart, and whenever there gets to be too much of it, it forgets every other sample
/// and takes them half as often from then on. So it always goes all the way back, and never gets any bigger.
/// </remarks>
public sealed class PopulationHistory : IChangeNotifier
{
    /// <summary>
    /// What the population was like at one moment. With nobody alive, the generations are all 0.
    /// </summary>
    /// <param name="Seconds">How long the world had been running, in simulated seconds.</param>
    /// <param name="Born">How many had been born by then since the run started or was loaded, not counting founders.</param>
    /// <param name="Died">How many had died by then.</param>
    /// <param name="Spawned">How many founders had appeared by then.</param>
    public sealed record Sample(float Seconds, int Population, int Plants, int LowestGeneration, int MedianGeneration, int HighestGeneration, int Born, int Died, int Spawned);

    private const int MostSamples = 1200;

    private readonly List<Sample> samples = [];

    /// <summary>
    /// Every sample there is, oldest first.
    /// </summary>
    public IReadOnlyList<Sample> Samples => this.samples;

    /// <summary>
    /// Raised at the end of a tick in which there was a new sample.
    /// </summary>
    public event EventHandler? Changed;

    private long interval = 1000;
    private long nextDue = long.MinValue;

    /// <summary>
    /// Takes a sample if it's time for one.
    /// </summary>
    internal void Update(SabpolesSpace space, long millis)
    {
        if (millis < this.nextDue) return;

        this.nextDue = millis + this.interval;

        List<int> generations = [.. space.GameObjects.OfType<Sabpole>().Select(sabpole => sabpole.Genome.Generation).Order()];
        this.samples.Add(new(
            millis / 1000f,
            generations.Count,
            space.Grid.PlantCount,
            generations.FirstOrDefault(),
            generations.ElementAtOrDefault(generations.Count / 2),
            generations.LastOrDefault(),
            space.Births,
            space.Deaths,
            space.FoundersSpawned));

        if (this.samples.Count >= MostSamples)
        {
            List<Sample> kept = [.. this.samples.Where((_, index) => index % 2 == 0)];
            this.samples.Clear();
            this.samples.AddRange(kept);
            this.interval *= 2;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
