using System.Diagnostics;

using Sab39.Sabpoles.Engine;

namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// Searching for settings that make good worlds: what the probe does when its first argument is <c>search</c>,
/// <c>report</c> or <c>judge</c>. Utils/Search-GoodSettings.ps1 is the easy way to run it.
/// </summary>
/// <remarks>
/// <code>
/// search FOLDER [--settings FILE] [--from FOLDER]... [--hours H] [--jobs N]
/// report FOLDER
/// judge WORLD... [--settings FILE]
/// </code>
/// <c>search</c> starts a batch in FOLDER, or carries on with the one that's there. It stops after H real hours, or on Ctrl+C, or
/// when there's a file called <c>stop</c> in FOLDER. <c>report</c> writes a batch's report again. <c>judge</c> says how
/// saved worlds measure up to the goals, going by the history saved with them.
/// </remarks>
internal static class SearchCommand
{
    /// <returns>Whether the arguments were for this.</returns>
    public static bool Run(string[] args)
    {
        switch (args)
        {
            case ["search" or "trial", ..] when !SabpolesSession.CanSave:
                throw new ArgumentException("Worlds can't be saved for now, so searching doesn't work.");

            case ["search", var folder, .. var options]:
                Search(folder, options);
                return true;

            case ["trial", var folder]:
                TrialProcess.Work(folder);
                return true;

            case ["report", var folder]:
                var batch = Batch.Open(folder);
                batch.WriteReport();
                Console.WriteLine(batch.ReportPath);
                return true;

            case ["judge", .. var options]:
                Judge(options);
                return true;

            default: return false;
        }
    }

    private static IEnumerable<string> OptionsCalled(string name, string[] options)
        => options.Zip(options.Skip(1)).Where(pair => pair.First == name).Select(pair => pair.Second);

    private static float Number(string name, string[] options, float fallback)
        => OptionsCalled(name, options).Select(float.Parse).LastOrDefault(fallback);

    private static void Search(string folder, string[] options)
    {
        var batch = Batch.IsIn(folder)
            ? Batch.Open(folder)
            : Batch.Create(folder, OptionsCalled("--settings", options).LastOrDefault() ?? throw new ArgumentException("A new batch needs --settings."), OptionsCalled("--from", options));

        // Leaving some of the machine for whatever else it's being used for.
        var jobs = (int)Number("--jobs", options, int.Max(1, Environment.ProcessorCount * 3 / 4));
        var hours = Number("--hours", options, float.PositiveInfinity);
        using var process = Process.GetCurrentProcess();
        process.PriorityClass = ProcessPriorityClass.BelowNormal;

        using CancellationTokenSource stop = new();
        if (float.IsFinite(hours)) stop.CancelAfter(TimeSpan.FromHours(hours));

        Console.CancelKeyPress += (_, press) =>
        {
            // The first time, stop tidily. The second, just stop.
            press.Cancel = !stop.IsCancellationRequested;
            if (press.Cancel) Console.WriteLine("Saving every world, to carry on from later...");
            stop.Cancel();
        };

        var stopPath = Path.Combine(folder, "stop");
        File.Delete(stopPath);
        using Timer timer = new(_ =>
        {
            if (File.Exists(stopPath)) stop.Cancel();
        }, null, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));

        Console.WriteLine($"{jobs} worlds at once{(float.IsFinite(hours) ? $", for {hours:0.##} h" : "")}. The report will be {batch.ReportPath}");
        batch.Run(jobs, stop.Token);
        Console.WriteLine($"Stopped. The report is {batch.ReportPath}");
    }

    private static void Judge(string[] options)
    {
        var settingsPath = OptionsCalled("--settings", options).LastOrDefault();
        var goals = settingsPath is null ? new() : SearchFiles.ReadFile<SearchSettings>(settingsPath).Goals;

        foreach (var path in options.TakeWhile(option => !option.StartsWith("--", StringComparison.Ordinal)))
        {
            using var file = File.OpenRead(path);
            var history = SabpolesSession.Load(file).History;

            Console.WriteLine($"{Path.GetFileName(path)}:");
            Judge(goals, history);
        }
    }

    private static void Judge(Goals goals, PopulationHistory history)
    {
        Progress progress = new();
        var where = progress.Where;

        foreach (var sample in history.Samples)
        {
            var hoursInRange = progress.HoursInRange(sample.Seconds);
            var failure = progress.Note(goals, sample.Seconds, sample.Population);

            if (progress.Where != where)
            {
                Console.WriteLine($"  {Time(sample.Seconds)}: {progress.Where}, at {sample.Population} sabpoles{(hoursInRange > 0 ? $", after {hoursInRange:F2} h in range" : "")}");
                where = progress.Where;
            }

            if (failure is null) continue;

            Console.WriteLine($"  {Time(sample.Seconds)}: {failure}, at {sample.Population} sabpoles");
            break;
        }

        Console.WriteLine($"  Longest in range {progress.LongestInRange:F2} h, most sabpoles {progress.Highest:F0}");

        // The whole of its history, even if it failed partway.
        if (Measures.Of(history, progress) is { } measures) Console.WriteLine($"  {SearchFiles.Write(measures)}");
    }

    private static string Time(float seconds) => $"{TimeSpan.FromSeconds(seconds):h\\:mm\\:ss}";
}
