using Sab39.Core.Components;
using Sab39.Sabpoles.Engine.Saving;
using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Something that's added up from when the world started, or as far back as its history goes.
/// </summary>
public enum Total
{
    /// <summary>
    /// Not counting founders.
    /// </summary>
    Born,

    /// <summary>
    /// Founders.
    /// </summary>
    Spawned,

    Died,

    // Each death counts as the first of these that it was.
    DiedInChildbirth,
    DiedInjured,
    DiedNewborn,
    DiedWornOut,
    DiedHungry,

    // Added up over every sabpole that's died.
    AgeAtDeath,
    MotheredByDeath,
    FatheredByDeath,

    // Times two met and at least one tried to mate, those where they made a pair, and those that worked.
    MatingTries,
    MatingPairs,
    Conceived,
}

/// <summary>
/// Something about the world as a whole at one moment.
/// </summary>
public enum Level
{
    /// <summary>
    /// Not counting bare trunks.
    /// </summary>
    Plants,

    /// <summary>
    /// How much area the plants had, a dying one counting for less the less fresh it was.
    /// </summary>
    PlantArea,

    /// <summary>
    /// How much there was in all of the ground.
    /// </summary>
    Nourishment,

    // What learning had come to since birth, on average: see Brain.Progress. All 0 if that wasn't recorded.
    LearnedMovement,
    UnlearnedMovement,
    ShareBeyondChance,

    /// <summary>
    /// How genetically different any two were on average, or 0 if it hadn't been worked out yet.
    /// </summary>
    GeneticDistance,

    /// <summary>
    /// How many genetically separate groups there were, or 0 if it hadn't been worked out yet.
    /// </summary>
    GeneticGroups,

    /// <summary>
    /// How many times as plentiful as usual <see cref="Balancing"/> was making energy, or 0 if that wasn't recorded.
    /// </summary>
    Plenty,

    /// <summary>
    /// The part of that which builds up slowly.
    /// </summary>
    StandingPlenty,

    /// <summary>
    /// How many separate clusters of plants there were with sabpoles living in them: see <see cref="Engine.Clusters"/>. 0 if that wasn't recorded, too.
    /// </summary>
    Clusters,

    /// <summary>
    /// The share of sabpoles, from 0 to 1, that had fins, a tail, an eye and at least three connected neurons. 0 if that wasn't recorded, too.
    /// </summary>
    HaveEverything,

    /// <summary>
    /// The same, but whether or not they had an eye.
    /// </summary>
    HaveFinsTailAndBrain,

    /// <summary>
    /// How many plants had trunks, those with nothing else left included. 0 if that wasn't recorded, too.
    /// </summary>
    Trunks,

    /// <summary>
    /// How many of those had nothing else left.
    /// </summary>
    BareTrunks,

    Corpses,

    /// <summary>
    /// How much of all the energy that those alive have got from eating in their lives was from meat, from 0 to 1.
    /// </summary>
    MeatShare,

    /// <summary>
    /// The share of sabpoles, from 0 to 1, that had a stomach that worked.
    /// </summary>
    HaveStomach,

    /// <summary>
    /// The share that had any claws.
    /// </summary>
    HaveClaws,

    /// <summary>
    /// The share that had both.
    /// </summary>
    HaveStomachAndClaws,

    /// <summary>
    /// The share that had a stomach too small to work. 0 if that wasn't recorded, too.
    /// </summary>
    HaveDormantStomach,
}

/// <summary>
/// What a population was like at one moment.
/// </summary>
public sealed class Sample
{
    /// <summary>
    /// How much of what a sabpole can hold each step of <see cref="Spread.Energy"/> is.
    /// </summary>
    public const float EnergyStep = 0.05f;

    /// <summary>
    /// Which step of <see cref="EnergyStep"/> a fraction is in, all of it being in the last.
    /// </summary>
    internal static int StepOf(float fraction) => int.Clamp((int)(fraction / EnergyStep), 0, (int)float.Round(1 / EnergyStep) - 1);

    private readonly Tally[] spreads;
    private readonly double[] totals;
    private readonly double[] spent;
    private readonly float[] levels;

    internal Sample(float seconds, Tally[] spreads, double[] totals, double[] spent, float[] levels)
    {
        Seconds = seconds;
        this.spreads = spreads;
        this.totals = totals;
        this.spent = spent;
        this.levels = levels;
    }

    /// <summary>
    /// How long the world had been running, in simulated seconds.
    /// </summary>
    public float Seconds { get; }

    public int Population => this[Spread.Generation].Total;

    public Tally this[Spread spread] => this.spreads[spread.Index];

    public double this[Total total] => this.totals[(int)total];

    public float this[Level level] => this.levels[(int)level];

    /// <summary>
    /// How much energy had been spent on something by then, by every sabpole there had been.
    /// </summary>
    public double Spent(EnergyUse use) => this.spent[EnergyUses.IndexOf(use)];

    internal SampleFile ToFile()
        => new(
            Seconds,
            [with(Spread.All.Select(spread => KeyValuePair.Create(spread.Name, this[spread].ToNumbers())))],
            [with(Enum.GetValues<Total>().Select(total => KeyValuePair.Create(Files.Name($"{total}"), this[total])))],
            [with(EnergyUses.All.Select(use => KeyValuePair.Create(Files.Name(use.Name), Spent(use))))],
            [with(Enum.GetValues<Level>().Select(level => KeyValuePair.Create(Files.Name($"{level}"), this[level])))]);

    /// <remarks>
    /// Anything that wasn't recorded when it was saved counts as nothing.
    /// </remarks>
    internal static Sample FromFile(SampleFile file)
        => new(
            file.Seconds,
            [.. Spread.All.Select(spread => Tally.FromNumbers(file.Spreads.GetValueOrDefault(spread.Name) ?? []))],
            [.. Enum.GetNames<Total>().Select(name => file.Totals.GetValueOrDefault(Files.Name(name)))],
            [.. EnergyUses.All.Select(use => file.Spent.GetValueOrDefault(Files.Name(use.Name)))],
            [.. Enum.GetNames<Level>().Select(name => file.Levels.GetValueOrDefault(Files.Name(name)))]);
}

/// <summary>
/// How a world's population has changed since it started, for watching. Nothing in the simulation reads it. It's saved
/// with the world, and goes on from there when it's loaded.
/// </summary>
/// <remarks>
/// It takes stock once a simulated second. Not all of that is kept: whenever there gets to be too much of it, it
/// forgets every other sample and keeps them half as often from then on. So it always goes all the way back, and
/// never gets any bigger.
/// </remarks>
public sealed class PopulationHistory : IChangeNotifier
{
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

    private readonly int[] peaks = new int[Spread.All.Length];

    /// <summary>
    /// The most of something any sabpole has had at any time.
    /// </summary>
    public int Peak(Spread spread) => this.peaks[spread.Index];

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

    // Things that happen between one time it takes stock and the next.

    private readonly double[] totals = new double[Enum.GetValues<Total>().Length];

    /// <summary>
    /// How much energy those that have died had spent on each thing. What the living have is added when it takes stock.
    /// </summary>
    private readonly double[] spentByDead = new double[EnergyUses.All.Length];

    // How many there had been in the space, which starts again from 0 when a world is loaded, when it last took stock.
    private (int Births, int Founders) noted;

    /// <summary>
    /// The space this is the history of, once it's watching it.
    /// </summary>
    private SabpolesSpace? space;

    /// <summary>
    /// How many have been born since it last took stock.
    /// </summary>
    private int newlyBorn => (this.space?.Births ?? 0) - this.noted.Births;

    /// <summary>
    /// How many founders have been spawned since it last took stock.
    /// </summary>
    private int newlySpawned => (this.space?.FoundersSpawned ?? 0) - this.noted.Founders;

    /// <summary>
    /// Starts taking note of what happens in the space this is the history of.
    /// </summary>
    internal void Watch(SabpolesSpace space)
    {
        this.space = space;
        space.Died += (_, sabpole) => NoteDeath(sabpole);
        space.Collided += (_, collision) => NoteMeeting(collision.Outcome);
    }

    private void Add(Total total, double amount = 1) => this.totals[(int)total] += amount;

    /// <summary>
    /// How worn out a sabpole has to be when it dies to count as having died of that: about where even a well-fed one
    /// starts to.
    /// </summary>
    private const float WornOut = 2;

    /// <summary>
    /// How young, in seconds, one that dies has to be to count as having died newborn.
    /// </summary>
    private const float Newborn = 1;

    private void NoteDeath(Sabpole sabpole)
    {
        Add(Total.Died);
        Add(sabpole switch
        {
            { DiedGivingBirth: true } => Total.DiedInChildbirth,
            { Health: <= 0 } => Total.DiedInjured,
            { Age: < Newborn } => Total.DiedNewborn,
            { Wear: >= WornOut } => Total.DiedWornOut,
            _ => Total.DiedHungry,
        });

        Add(Total.AgeAtDeath, sabpole.Age);
        Add(Total.MotheredByDeath, sabpole.Mothered);
        Add(Total.FatheredByDeath, sabpole.Fathered);

        foreach (var (i, use) in EnergyUses.All.Index()) this.spentByDead[i] += sabpole.GetSpent(use);
    }

    private void NoteMeeting(Mating.Outcome outcome)
    {
        if (outcome is Mating.Outcome.NeitherTried) return;

        Add(Total.MatingTries);
        if (outcome is Mating.Outcome.Infertile or Mating.Outcome.Conceived) Add(Total.MatingPairs);
        if (outcome is Mating.Outcome.Conceived) Add(Total.Conceived);
    }

    // Taking stock.

    /// <summary>
    /// How often it takes stock, in simulated milliseconds.
    /// </summary>
    private const long StockInterval = 1000;

    private long nextStock = long.MinValue;

    private long sampleInterval = StockInterval;
    private long nextSample = long.MinValue;

    private readonly GeneticSurvey genetics = new();

    /// <summary>
    /// Takes stock if it's time to.
    /// </summary>
    internal void Update(SabpolesSpace space, long millis)
    {
        if (millis < this.nextStock) return;

        this.nextStock = millis + StockInterval;

        Add(Total.Born, newlyBorn);
        Add(Total.Spawned, newlySpawned);
        this.noted = (space.Births, space.FoundersSpawned);

        var latest = TakeStock(space, millis);
        Latest = latest;

        MostSabpoles = int.Max(MostSabpoles, latest.Population);
        foreach (var spread in Spread.All) this.peaks[spread.Index] = int.Max(Peak(spread), latest[spread].Highest);

        var agesNow = latest[Spread.Age];
        while (this.ages.Count <= agesNow.Highest) this.ages.Add(0);
        for (var step = agesNow.Lowest; step <= agesNow.Highest; step++) this.ages[step] += agesNow[step];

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

    private Sample TakeStock(SabpolesSpace space, long millis)
    {
        List<Sabpole> sabpoles = [.. space.Sabpoles];
        List<(float Learned, float NotLearned, float ShareBeyondChance)> progress = [.. sabpoles.Select(sabpole => sabpole.Brain.Progress).OfType<(float, float, float)>()];

        this.genetics.Advance(sabpoles);

        Tally[] spreads = [.. Spread.All.Select(spread => Tally.Of([.. sabpoles.Select(spread.GetStep).OfType<int>()]))];

        float average(Func<(float Learned, float NotLearned, float ShareBeyondChance), float> valueOf) => progress.Count > 0 ? progress.Average(valueOf) : 0;

        int countPlants(Func<Plant, bool> matches) => space.Grid.Squares.Sum(square => square.Plants.Count(matches));
        var bareTrunks = countPlants(plant => plant.IsBare);

        float[] levels =
        [
            space.Grid.PlantCount - bareTrunks,
            space.Grid.Squares.Sum(square => square.Plants.Sum(plant => plant.FreshArea)),
            space.Grid.Squares.Sum(square => square.Nourishment),
            average(brain => brain.Learned),
            average(brain => brain.NotLearned),
            average(brain => brain.ShareBeyondChance),
            this.genetics.Distance,
            this.genetics.Groups,
            space.World.Balancing.Plenty,
            space.World.Balancing.Standing,
            Clusters.Count(space.Grid, space.World.Rules),
            sabpoles.Count(Spread.HasEverything) / float.Max(1, sabpoles.Count),
            sabpoles.Count(Spread.HasFinsTailAndBrain) / float.Max(1, sabpoles.Count),
            countPlants(plant => plant.HasTrunk),
            bareTrunks,
            space.Grid.CorpseCount,
            sabpoles.Sum(sabpole => sabpole.EatenAsMeat) / float.Max(0.001f, sabpoles.Sum(sabpole => sabpole.Eaten)),
            sabpoles.Count(sabpole => sabpole.Body.Stomach is not null) / float.Max(1, sabpoles.Count),
            sabpoles.Count(Spread.HasClaws) / float.Max(1, sabpoles.Count),
            sabpoles.Count(sabpole => sabpole.Body.Stomach is not null && Spread.HasClaws(sabpole)) / float.Max(1, sabpoles.Count),
            sabpoles.Count(sabpole => sabpole.Body.Find(StomachOrgan.UniqueId) is { IsUseless: true }) / float.Max(1, sabpoles.Count),
        ];

        // Rounded, since there's no use in more and it all gets saved.
        double[] spent = [.. EnergyUses.All.Select((use, i) => Math.Round(this.spentByDead[i] + sabpoles.Sum(sabpole => (double)sabpole.GetSpent(use)), 1))];

        return new(millis / 1000f, spreads, [.. this.totals.Select(total => Math.Round(total, 1))], spent, levels);
    }

    // Saving.

    /// <remarks>
    /// The totals include what's happened since it last took stock, since the space it's loaded into starts counting from 0 again.
    /// </remarks>
    internal PopulationFile ToFile()
        => new(
            Files.Format,
            this.sampleInterval,
            this.nextSample,
            this.nextStock,
            MostSabpoles,
            [with(Spread.All.Select(spread => KeyValuePair.Create(spread.Name, Peak(spread))))],
            [.. this.ages],
            [with(Enum.GetValues<Total>().Select(total => KeyValuePair.Create(Files.Name($"{total}"), this.totals[(int)total] + NotYetAdded(total))))],
            [with(EnergyUses.All.Select((use, i) => KeyValuePair.Create(Files.Name(use.Name), this.spentByDead[i])))],
            [.. this.samples.Select(sample => sample.ToFile())]);

    private int NotYetAdded(Total total)
        => total switch
        {
            Total.Born => newlyBorn,
            Total.Spawned => newlySpawned,
            _ => 0,
        };

    /// <summary>
    /// The history a world was saved with.
    /// </summary>
    internal static PopulationHistory FromFile(PopulationFile file)
    {
        Files.CheckFormat(file.Format, Files.OldestSettingsFormat);
        if (file.Interval < StockInterval) throw new InvalidDataException("Its samples are too close together.");

        PopulationHistory history = new()
        {
            sampleInterval = file.Interval,
            nextSample = file.NextSample,
            nextStock = file.NextStock,
            MostSabpoles = file.MostSabpoles,
        };

        history.samples.AddRange(file.Samples.Select(Sample.FromFile));
        history.ages.AddRange(file.Ages);

        foreach (var spread in Spread.All) history.peaks[spread.Index] = file.Peaks.GetValueOrDefault(spread.Name);
        foreach (var total in Enum.GetValues<Total>()) history.totals[(int)total] = file.Totals.GetValueOrDefault(Files.Name($"{total}"));
        foreach (var (i, use) in EnergyUses.All.Index()) history.spentByDead[i] = file.SpentByDead.GetValueOrDefault(Files.Name(use.Name));

        // To go by until there's something newer.
        if (history.samples is [.., var last])
        {
            history.Latest = last;
            history.genetics.Distance = last[Level.GeneticDistance];
            history.genetics.Groups = (int)last[Level.GeneticGroups];
        }

        return history;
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
