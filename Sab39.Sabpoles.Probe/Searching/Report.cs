using System.Text;

using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// What came of a batch, in Markdown: the best settings beside what they started from, with enough about their worlds to tell
/// whether they're any good or only cheating, and what went wrong with the rest.
/// </summary>
internal sealed class Report
{
    private const int MostShown = 5;

    private readonly Batch batch;
    private readonly Goals goals;
    private readonly StringBuilder text = new();

    private Report(Batch batch)
    {
        this.batch = batch;
        this.goals = batch.Settings.Goals;
    }

    public static string Of(Batch batch)
    {
        Report report = new(batch);
        report.Write();

        return $"{report.text}";
    }

    private void Line(string line = "") => this.text.AppendLine(line);

    private void Table(string[] headings, IEnumerable<string[]> rows)
    {
        Line($"| {string.Join(" | ", headings)} |");
        Line($"|{string.Concat(headings.Select(_ => "---|"))}");
        foreach (var row in rows) Line($"| {string.Join(" | ", row)} |");
        Line();
    }

    private void Write()
    {
        var contenders = this.batch.Candidates.Where(candidate => candidate.IsContender).ToList();
        var trials = this.batch.Candidates.SelectMany(candidate => candidate.Trials).ToList();

        Line("# What the search found");
        Line();
        Line($"{contenders.Count(candidate => candidate.IsFinished)} lots of settings tried, and {contenders.Count(candidate => !candidate.IsFinished)} still being tried, "
            + $"in {trials.Count} worlds. That's {trials.Sum(trial => trial.Seconds) / 3600:N0} simulated hours in {this.batch.RealSeconds / 3600:N1} real ones.");
        Line();

        Table(
            ["Got through", "Lots of settings"],
            this.goals.Stages.Select((stage, index) => new[] { $"{stage.Hours:0.##} h in range, {stage.Worlds} world{(stage.Worlds == 1 ? "" : "s")}", $"{contenders.Count(candidate => candidate.StagesPassed > index)}" }));

        WriteFailures(contenders);

        var best = this.batch.Best(MostShown);
        var unchanged = this.batch.Candidates.FirstOrDefault(candidate => candidate.From is Candidate.Origin.Unchanged);
        if (unchanged is not null) WriteCandidate(unchanged);
        foreach (var candidate in best) WriteCandidate(candidate);
    }

    private void WriteFailures(List<Candidate> contenders)
    {
        var failures = contenders.SelectMany(candidate => candidate.Trials).Where(trial => trial.Failure is not null).GroupBy(trial => trial.Failure!).OrderByDescending(group => group.Count()).ToList();
        if (failures.Count == 0) return;

        Line("## How worlds failed");
        Line();
        Table(
            ["", "Worlds", "Longest in range, on average"],
            failures.Select(group => new[] { group.Key, $"{group.Count()}", $"{group.Average(trial => trial.Progress.LongestInRange):F1} h" }));
    }

    private void WriteCandidate(Candidate candidate)
    {
        var name = candidate.From is Candidate.Origin.Unchanged ? $"Nothing changed from {this.batch.Settings.Genesis}, to compare with" : $"#{candidate.Id}";
        var stages = this.goals.Stages.Length;
        var came = candidate.IsContender ? $": {(candidate.StagesPassed == stages ? "**got through everything**" : $"got through {candidate.StagesPassed} of {stages}")}, score {candidate.Score(this.goals):F2}" : "";

        Line($"## {name}{came}");
        Line();

        WriteChanges(candidate);
        WriteWorlds(candidate);
        WriteBenefits(candidate);
    }

    /// <summary>
    /// What it changed, biggest changes first, and what happened without each if that's been tried.
    /// </summary>
    private void WriteChanges(Candidate candidate)
    {
        if (candidate.Changes.Count == 0) return;

        var changes = candidate.Changes
            .Select(change => (Rule: Settings.Named(change.Key)!, change.Value))
            .Select(change => (change.Rule, Was: this.batch.Inventor.Original(change.Rule), change.Value))
            .OrderByDescending(change => SizeOf(change.Was, change.Value))
            .ToList();

        var putBack = this.batch.Candidates.Where(other => other.From is Candidate.Origin.PutBack && other.Parents.Contains(candidate.Id)).ToDictionary(other => other.PutBack!);

        string[] headings = ["Setting", "Was", "Now", "Times"];
        if (putBack.Count > 0) headings = [.. headings, "Without this change"];

        Table(headings, changes.Select(change =>
        {
            var times = change.Rule.IsSwitch || change.Was == 0 ? "" : $"{change.Value / change.Was:0.00}";
            string[] row = [$"`{change.Rule.FileName}`", $"{change.Was:G4}", $"{change.Value:G4}", times];

            return putBack.Count == 0 ? row : [.. row, putBack.TryGetValue(change.Rule.FileName, out var without) ? Without(without) : ""];
        }));
    }

    private static float SizeOf(float was, float value) => was > 0 && value > 0 ? float.Abs(float.Log(value / was)) : float.PositiveInfinity;

    private static string Without(Candidate candidate)
        => candidate switch
        {
            { StagesPassed: > 0 } => "still lasted",
            { HasFailed: true } => candidate.Trials.First(trial => trial.Failure is not null).Failure!,
            _ => "not finished",
        };

    /// <summary>
    /// How each of its worlds did, by the goals and by what might show that nothing's at stake there.
    /// </summary>
    private void WriteWorlds(Candidate candidate)
    {
        var trials = candidate.Trials.Where(trial => trial.Seconds > 0).ToList();
        if (trials.Count == 0) return;

        string[] row(string name, Func<Trial, string> valueOf) => [name, .. trials.Select(valueOf)];
        string[] measure(string name, Func<Measures, string> valueOf) => row(name, trial => trial.Measures is { } measures ? valueOf(measures) : "-");

        List<string[]> rows =
        [
            row("What came of it", trial => trial.Failure ?? $"fine for {trial.Progress.HoursInRange(trial.Seconds):F1} h so far"),
            row("Lasted", trial => $"{trial.Seconds / 3600:F1} h"),
            row("Longest in range", trial => $"{trial.Progress.LongestInRange:F1} h"),
            row("Most sabpoles", trial => $"{trial.Progress.Highest:F0}"),
            measure("Fins / tail / eyes", measures => $"{measures.FinShare:P0} / {measures.TailShare:P0} / {measures.EyeShare:P0}"),
            measure("Fins, tail and brain / and eyes", measures => $"{measures.AbleShare:P0} / {measures.ShareWithEverything:P0}"),
            measure("Hidden neurons", measures => $"{measures.Neurons:F1} (×{measures.NeuronGrowth:F2}), median {measures.MedianNeurons:F1}"),
            measure("Connections", measures => $"{measures.Connections:F1} (×{measures.ConnectionGrowth:F2})"),
            measure("Median generation", measures => $"{measures.MedianGeneration}"),
            measure("Generations an hour", measures => $"{measures.GenerationsPerHour:F0}"),
            measure("How straight a line they rose in", measures => $"{measures.GenerationStraightness:F3}"),
            measure("Separate clusters / species", measures => $"{measures.Clusters:F1} / {measures.Species:F1}"),
            measure("Births / deaths / founders an hour", measures => $"{measures.BirthsPerHour:F0} / {measures.DeathsPerHour:F0} / {measures.FoundersPerHour:F0}"),
            measure("Life expectancy", measures => Minutes(measures.LifeExpectancy)),
            measure("Died of", measures => Shares(measures.Deaths)),
            measure("Energy spent on", measures => Shares(measures.Spent)),
            row("Seed", trial => $"{trial.Seed}"),
            row("Saved", trial => trial.Save is { } save ? $"[world](worlds/{save})" : "-"),
        ];

        Table(["", .. trials.Select((_, index) => $"World {index + 1}")], rows);
    }

    /// <summary>
    /// Whether having fins, a tail or eyes made any difference, over all of its worlds.
    /// </summary>
    private void WriteBenefits(Candidate candidate)
    {
        List<(string Name, Func<BenefitTally, BenefitTally.Lives> With, Func<BenefitTally, BenefitTally.Lives> Without)> traits =
        [
            ("Fins", tally => tally.WithFins, tally => tally.WithoutFins),
            ("Tail", tally => tally.WithTail, tally => tally.WithoutTail),
            ("Eyes", tally => tally.WithEyes, tally => tally.WithoutEyes),
        ];

        string[] row(string name, Func<BenefitTally, BenefitTally.Lives> with, Func<BenefitTally, BenefitTally.Lives> without)
        {
            string both(Func<BenefitTally.Lives, string> valueOf) => $"{valueOf(Sum(candidate, with))} / {valueOf(Sum(candidate, without))}";

            return
            [
                name,
                both(lives => $"{lives.Count:N0}"),
                both(lives => lives.Count == 0 ? "-" : Minutes((float)(lives.Seconds / lives.Count))),
                both(lives => lives.Count == 0 ? "-" : $"{lives.Children / lives.Count:F2}"),
            ];
        }

        Table(["With / without", "Died", "Lived for", "Children"], traits.Select(trait => row(trait.Name, trait.With, trait.Without)));
    }

    private static BenefitTally.Lives Sum(Candidate candidate, Func<BenefitTally, BenefitTally.Lives> which)
    {
        var lives = candidate.Trials.Select(trial => which(trial.Benefits)).ToList();
        return new() { Count = lives.Sum(each => each.Count), Seconds = lives.Sum(each => each.Seconds), Children = lives.Sum(each => each.Children) };
    }

    private static string Minutes(float seconds) => $"{seconds / 60:F1} min";

    /// <summary>
    /// Whatever's at least a twentieth of it all, most first.
    /// </summary>
    private static string Shares(Dictionary<string, float> shares)
        => string.Join(", ", shares.Where(share => share.Value >= 0.05f).OrderByDescending(share => share.Value).Select(share => $"{share.Key} {share.Value:P0}"));
}
