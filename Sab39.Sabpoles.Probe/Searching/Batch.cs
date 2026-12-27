using System.Diagnostics;

namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// A lot of candidates tried in one go, or in several, since a batch can be stopped and carried on with. Everything about it is in a
/// folder of its own.
/// </summary>
/// <remarks>
/// <code>
/// search.json    what it's looking for and what it can change
/// batch.json     every candidate and how it's done
/// report.md      what came of it
/// worlds         the latest save of every world worth keeping
/// </code>
/// </remarks>
internal sealed class Batch
{
    private const string SettingsName = "search.json";
    private const string StateName = "batch.json";
    private const string ReportName = "report.md";

    /// <summary>
    /// How many worlds are run with nothing changed, to compare with.
    /// </summary>
    private const int UnchangedWorlds = 4;

    /// <summary>
    /// How many of the best are varied and mixed.
    /// </summary>
    private const int ParentCount = 10;

    /// <summary>
    /// How many candidates have to have been tried before any are varied, so that there's something to choose from.
    /// </summary>
    private const int TriedBeforeVarying = 20;

    private readonly string folder;

    /// <summary>
    /// Held for anything to do with <see cref="Candidates"/> or what's in them.
    /// </summary>
    private readonly Lock gate = new();

    private readonly TimeSpan timeBefore;
    private readonly Stopwatch realTime = Stopwatch.StartNew();

    private sealed record State(double RealSeconds, List<Candidate> Candidates);

    private Batch(string folder, SearchSettings settings, State state)
    {
        this.folder = folder;
        Candidates = state.Candidates;
        this.timeBefore = TimeSpan.FromSeconds(state.RealSeconds);
        Settings = settings;
        Inventor = new(settings);

        Directory.CreateDirectory(worldsFolder);
    }

    public SearchSettings Settings { get; }

    public List<Candidate> Candidates { get; }

    public Inventor Inventor { get; }

    public double RealSeconds => (this.timeBefore + this.realTime.Elapsed).TotalSeconds;

    public string ReportPath => Path.Combine(this.folder, ReportName);

    private string worldsFolder => WorldsIn(this.folder);

    public static string WorldsIn(string folder) => Path.Combine(folder, "worlds");

    /// <summary>
    /// The batch in a folder, as it was left.
    /// </summary>
    public static Batch Open(string folder)
    {
        var settings = SettingsIn(folder);
        settings.Check();

        return new(folder, settings, SearchFiles.ReadFile<State>(Path.Combine(folder, StateName)));
    }

    public static SearchSettings SettingsIn(string folder) => SearchFiles.ReadFile<SearchSettings>(Path.Combine(folder, SettingsName));

    public static bool IsIn(string folder) => File.Exists(Path.Combine(folder, StateName));

    /// <summary>
    /// A new batch.
    /// </summary>
    /// <param name="folder">Where to keep it.</param>
    /// <param name="settingsPath">What it's looking for and what it can change, which it takes a copy of.</param>
    /// <param name="earlier">Batches to start from the best of, as far as what they changed can still be changed.</param>
    public static Batch Create(string folder, string settingsPath, IEnumerable<string> earlier)
    {
        var settings = SearchFiles.ReadFile<SearchSettings>(settingsPath);
        settings.Check();

        Directory.CreateDirectory(folder);
        File.Copy(settingsPath, Path.Combine(folder, SettingsName), overwrite: true);

        Batch batch = new(folder, settings, new(0, []));
        batch.Add(Candidate.Origin.Unchanged, []);

        var best = earlier
            .Select(Open)
            .SelectMany(from => from.Best(int.MaxValue))
            .Where(candidate => candidate.Changes.Count > 0 && settings.Allows(candidate.Changes))
            .OrderByDescending(candidate => candidate.Score(settings.Goals))
            .Take(ParentCount);
        foreach (var candidate in best) batch.Add(Candidate.Origin.Carried, [with(candidate.Changes)]);

        batch.Save();
        return batch;
    }

    /// <summary>
    /// The candidates that have done best, best first.
    /// </summary>
    public List<Candidate> Best(int count)
        => [.. Candidates
            .Where(candidate => candidate.IsContender && candidate.Trials.Any(trial => trial.Seconds > 0))
            .OrderByDescending(candidate => candidate.Score(Settings.Goals))
            .Take(count)];

    private Candidate Add(Candidate.Origin from, Dictionary<string, float> changes, int[]? parents = null, string? putBack = null)
    {
        Candidate candidate = new() { Id = Candidates.Count, From = from, Changes = changes, Parents = parents ?? [], PutBack = putBack };
        Candidates.Add(candidate);

        return candidate;
    }

    private void Save() => SearchFiles.WriteSafely(Path.Combine(this.folder, StateName), SearchFiles.Write(new State(RealSeconds, Candidates)));

    /// <summary>
    /// Runs worlds, this many at once, until it's told to stop. Any still going then are saved, to be carried on with.
    /// </summary>
    public void Run(int jobs, CancellationToken stop)
    {
        List<Thread> threads = [];
        for (var i = 0; i < jobs; i++)
        {
            Thread thread = new(() => Work(stop)) { Name = $"World {i}" };
            threads.Add(thread);
            thread.Start();
        }

        foreach (var thread in threads) thread.Join();

        lock (this.gate)
        {
            Save();
        }

        WriteReport();
    }

    private void Work(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            Candidate candidate;
            Trial trial;
            Stage target;

            lock (this.gate)
            {
                (candidate, trial) = Next();
                trial.IsRunning = true;
                target = candidate.Target(Settings);
            }

            // Another of its worlds failing means there's nothing left to find out from this one.
            bool isPointless() => candidate.From is not Candidate.Origin.Unchanged && candidate.HasFailed;

            try
            {
                TrialProcess.Job job = new(trial, candidate.Changes, target.Hours, $"{candidate.Id}-{candidate.Trials.IndexOf(trial)}");
                TrialProcess.Run(this.folder, job, () => stop.IsCancellationRequested || isPointless(), since => Update(trial, since));
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                // Some settings might break the simulation, which is no reason to stop trying others.
                Console.WriteLine($"#{candidate.Id}: {e.Message}");
                lock (this.gate)
                {
                    trial.Failure = Failures.Crashed;
                }
            }

            Finished(candidate, trial, target, stop.IsCancellationRequested);
        }
    }

    /// <summary>
    /// Writes down where a world has got to, and only then deletes the save before it.
    /// </summary>
    private void Update(Trial trial, Trial since)
    {
        var before = trial.Save;

        lock (this.gate)
        {
            trial.Update(since);
            Save();
        }

        if (before is not null && before != since.Save) File.Delete(Path.Combine(worldsFolder, before));
    }

    /// <summary>
    /// The next world to run: one for whichever candidate has got furthest, or for a new candidate if every world there is to run
    /// already is.
    /// </summary>
    private (Candidate Candidate, Trial Trial) Next()
    {
        var unfinished = Candidates
            .Where(candidate => !candidate.IsFinished)
            .OrderByDescending(candidate => candidate.From is Candidate.Origin.Unchanged)
            .ThenByDescending(candidate => candidate.StagesPassed)
            .ThenByDescending(candidate => candidate.Score(Settings.Goals));

        foreach (var candidate in unfinished)
        {
            if (WorldFor(candidate) is { } trial) return (candidate, trial);
        }

        var invented = Invent();
        return (invented, WorldFor(invented)!);
    }

    private Trial? WorldFor(Candidate candidate)
    {
        var target = candidate.Target(Settings);
        var ready = candidate.Trials.FirstOrDefault(trial => !trial.IsRunning && trial.Failure is null && !trial.HasLasted(target.Hours));
        if (ready is not null) return ready;

        var worlds = candidate.From is Candidate.Origin.Unchanged ? UnchangedWorlds : target.Worlds;
        if (candidate.Trials.Count >= worlds) return null;

        Trial trial = new() { Seed = Random.Shared.Next() };
        candidate.Trials.Add(trial);

        return trial;
    }

    private Candidate Invent()
    {
        var parents = Best(ParentCount);
        var tried = Candidates.Count(candidate => candidate.IsContender && candidate.IsFinished);
        var kind = Random.Shared.NextDouble();

        if (tried < TriedBeforeVarying || kind < 0.3) return Add(Candidate.Origin.Random, Inventor.Random());

        // The better of two picked at random, so that the best are likelier.
        Candidate pick() => parents[int.Min(Random.Shared.Next(parents.Count), Random.Shared.Next(parents.Count))];

        var first = pick();
        if (kind < 0.8) return Add(Candidate.Origin.Variation, Inventor.Vary(first.Changes), [first.Id]);

        var second = pick();
        return Add(Candidate.Origin.Variation, Inventor.Mix(first.Changes, second.Changes), [first.Id, second.Id]);
    }

    private void Finished(Candidate candidate, Trial trial, Stage target, bool isStopping)
    {
        var isWorthReporting = false;

        lock (this.gate)
        {
            trial.IsRunning = false;

            if (candidate.From is Candidate.Origin.Unchanged)
            {
                candidate.IsFinished = candidate.Trials.Count >= UnchangedWorlds && candidate.Trials.All(each => each.Failure is not null || each.HasLasted(target.Hours));
            }
            else if (candidate.HasFailed)
            {
                candidate.IsFinished = true;
            }
            else if (candidate.Trials.Count(each => each.HasLasted(target.Hours)) >= target.Worlds)
            {
                candidate.StagesPassed++;
                candidate.IsFinished = candidate.From is Candidate.Origin.PutBack || candidate.StagesPassed == Settings.Goals.Stages.Length;
                isWorthReporting = true;

                if (candidate.IsFinished && candidate.IsContender) PutBackEachChange(candidate);
            }

            // Nothing to see in one that never lasted, and there are a lot of them.
            if (candidate is { IsFinished: true, IsContender: true, StagesPassed: 0 })
            {
                foreach (var each in candidate.Trials.Where(each => each.Save is not null))
                {
                    File.Delete(Path.Combine(worldsFolder, each.Save!));
                    each.Save = null;
                }
            }

            Save();

            if (!isStopping || trial.Failure is not null) Console.WriteLine(Describe(candidate, trial, target));
        }

        if (isWorthReporting) WriteReport();
    }

    private void PutBackEachChange(Candidate candidate)
    {
        // One with only one change would just be the unchanged one again.
        if (candidate.Changes.Count < 2) return;

        foreach (var name in candidate.Changes.Keys)
        {
            Dictionary<string, float> without = [with(candidate.Changes)];
            without.Remove(name);
            Add(Candidate.Origin.PutBack, without, [candidate.Id], name);
        }
    }

    private string Describe(Candidate candidate, Trial trial, Stage target)
    {
        var what = candidate.From switch
        {
            Candidate.Origin.Unchanged => "unchanged",
            Candidate.Origin.PutBack => $"#{candidate.Parents[0]} without {candidate.PutBack}",
            _ => $"{candidate.Changes.Count} changes",
        };
        var came = trial.Failure ?? (trial.HasLasted(target.Hours) ? $"LASTED {target.Hours:0.##} h" : "stopped, since another of its worlds failed");

        return $"{TimeSpan.FromSeconds(RealSeconds):d\\.hh\\:mm\\:ss} #{candidate.Id} ({what}), world {candidate.Trials.IndexOf(trial) + 1}: {came}. "
            + $"{trial.Seconds / 3600:F1} h in all, {trial.Progress.LongestInRange:F1} h in range, most {trial.Progress.Highest:F0} sabpoles, score {candidate.Score(Settings.Goals):F2}";
    }

    public void WriteReport()
    {
        string report;
        lock (this.gate)
        {
            report = Report.Of(this);
        }

        // Two might want to write it at once.
        lock (this.reporting)
        {
            SearchFiles.WriteSafely(ReportPath, report);
        }
    }

    private readonly Lock reporting = new();
}
