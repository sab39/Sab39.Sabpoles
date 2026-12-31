using System.Diagnostics;
using System.Text.Json.Serialization;

using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// One world being tried with a candidate's settings, from a seed of its own.
/// </summary>
internal sealed class Trial
{
    public int Seed { get; init; }

    /// <summary>
    /// The world as it was last saved, by its name in the batch's folder of worlds, or null if it hasn't been yet.
    /// </summary>
    public string? Save { get; set; }

    /// <summary>
    /// How it was doing when it was last saved, or when it failed.
    /// </summary>
    public Progress Progress { get; set; } = new();

    /// <inheritdoc cref="Progress"/>
    public BenefitTally Benefits { get; set; } = new();

    /// <summary>
    /// How long the world has lasted, in simulated seconds.
    /// </summary>
    public float Seconds { get; set; }

    /// <summary>
    /// How long all of that took to simulate, in real seconds.
    /// </summary>
    public double RealSeconds { get; set; }

    public string? Failure { get; set; }

    public Measures? Measures { get; set; }

    [JsonIgnore]
    public bool IsRunning { get; set; }

    /// <summary>
    /// Takes in how the same trial has done since, in the process that's running it.
    /// </summary>
    public void Update(Trial since)
        => (Save, Progress, Benefits, Seconds, RealSeconds, Failure, Measures) = (since.Save, since.Progress, since.Benefits, since.Seconds, since.RealSeconds, since.Failure, since.Measures);

    public bool HasLasted(float hours) => Failure is null && Progress.HoursInRange(Seconds) >= hours;

    /// <summary>
    /// How well it did, for telling which settings are worth trying more like: mostly by how long it stayed in range, and by how near
    /// it got if it never did. A world twice as long in range isn't twice as good.
    /// </summary>
    public float Score(Goals goals)
    {
        var reached = float.Min(1, Progress.Highest / goals.LeastSabpoles);
        if (reached < 1 || Progress.Where is Progress.Whereabouts.NotThereYet) return reached;

        var extra = Measures is { } measures ? ((measures.AbleProgress(goals) + measures.GenerationStraightness + measures.SeparationProgress(goals) + (measures.Closeness(goals) / 2)) / 3.5f) + measures.ShareWithEverything : 0;
        return 1 + (2 * float.Log2(1 + Progress.LongestInRange)) + extra;
    }
}

/// <summary>
/// How those with fins, a tail or eyes did in life compared with those without, counting only what died once the world was
/// past founding.
/// </summary>
internal sealed class BenefitTally
{
    /// <summary>
    /// How many died, how old they were between them, and how many children they had.
    /// </summary>
    public sealed class Lives
    {
        public int Count { get; set; }
        public double Seconds { get; set; }
        public double Children { get; set; }

        public void Add(Sabpole sabpole)
        {
            Count++;
            Seconds += sabpole.Age;
            Children += sabpole.Mothered + sabpole.Fathered;
        }
    }

    public Lives WithFins { get; set; } = new();
    public Lives WithoutFins { get; set; } = new();
    public Lives WithTail { get; set; } = new();
    public Lives WithoutTail { get; set; } = new();
    public Lives WithEyes { get; set; } = new();
    public Lives WithoutEyes { get; set; } = new();

    public void Add(Sabpole sabpole)
    {
        (sabpole.Body.GetOrgan<FinsOrgan>() is not null ? WithFins : WithoutFins).Add(sabpole);
        (sabpole.Body.GetOrgan<TailOrgan>() is not null ? WithTail : WithoutTail).Add(sabpole);
        (sabpole.Body.GetOrgans<EyeOrgan>().Any() ? WithEyes : WithoutEyes).Add(sabpole);
    }
}

/// <summary>
/// Runs a <see cref="Trial"/>'s world. Done in a process of its own: see <see cref="TrialProcess"/>.
/// </summary>
internal sealed class TrialRun(SearchSettings settings, Trial trial, IReadOnlyDictionary<string, float> rules, string worldsFolder)
{
    private const long TickMillis = 4;
    private const int TicksPerSecond = 250;

    private readonly SearchSettings settings = settings;
    private readonly Trial trial = trial;
    private readonly IReadOnlyDictionary<string, float> rules = rules;
    private readonly string worldsFolder = worldsFolder;

    /// <summary>
    /// Runs it until it's been in range for this many hours, or it fails, or it's told to stop, and leaves the trial
    /// saying how it did.
    /// </summary>
    /// <param name="hours">How many hours it has to last in range.</param>
    /// <param name="name">What to call the world when it's saved.</param>
    /// <param name="mustStop">Asked once a simulated second.</param>
    /// <param name="saved">
    /// Called whenever it's been saved, having updated the trial.
    /// </param>
    /// <returns>Whether it stopped because it was told to.</returns>
    public bool Run(float hours, string name, Func<bool> mustStop, Action saved)
    {
        var goals = this.settings.Goals;
        var session = Open();
        session.Init();

        var progress = this.trial.Progress;
        var benefits = this.trial.Benefits;
        session.CurrentSpace.Died += (_, sabpole) =>
        {
            if (progress.PastFoundingAt is not null) benefits.Add(sabpole);
        };

        var realBefore = this.trial.RealSeconds;
        var realTime = Stopwatch.StartNew();
        var lastMinute = Stopwatch.StartNew();
        var elapsed = 0L;
        var nextSave = session.TotalMillis + (long)(this.settings.SaveEveryMinutes * 60_000);

        while (true)
        {
            for (var i = 0; i < TicksPerSecond; i++) session.Tick(elapsed += TickMillis);

            var seconds = session.TotalMillis / 1000f;
            var failure = progress.Note(goals, seconds, session.CurrentSpace.Population);

            if (elapsed % 60_000 == 0)
            {
                if (lastMinute.Elapsed.TotalSeconds > 60 * this.settings.SlowestTimesRealTime) failure ??= Failures.TooSlow;
                lastMinute.Restart();
            }

            var hasLasted = failure is null && progress.HoursInRange(seconds) >= hours;
            if (failure is not null || hasLasted)
            {
                var measures = Measures.Of(session.History, progress);
                if (hasLasted) failure = measures is null ? Failures.NotStraight : measures.Failure(goals, hours);

                this.trial.Measures = measures;
                this.trial.Failure = failure;
                note(seconds);

                if (failure is not null) return false;
            }

            var isStopping = !hasLasted && mustStop();
            if (hasLasted || isStopping || session.TotalMillis >= nextSave)
            {
                this.trial.Save = SaveAs(session, $"{name}.t{session.TotalMillis / 1000}.sabpoles");
                note(seconds);
                saved();
                nextSave = session.TotalMillis + (long)(this.settings.SaveEveryMinutes * 60_000);
            }

            if (hasLasted || isStopping) return isStopping;
        }

        void note(float seconds)
        {
            this.trial.Progress = progress;
            this.trial.Benefits = benefits;
            this.trial.Seconds = seconds;
            this.trial.RealSeconds = realBefore + realTime.Elapsed.TotalSeconds;
        }
    }

    private SabpolesSession Open()
    {
        if (this.trial.Save is not { } save) return this.settings.Create(this.trial.Seed, this.rules);

        using var file = File.OpenRead(Path.Combine(this.worldsFolder, save));
        return SabpolesSession.Load(file);
    }

    private string SaveAs(SabpolesSession session, string name)
    {
        SearchFiles.WriteSafely(Path.Combine(this.worldsFolder, name), session.Save);
        return name;
    }
}
