using System.Diagnostics;

namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// Runs a <see cref="Trial"/> in a process of its own, from both ends.
/// </summary>
/// <remarks>
/// Any number of worlds can run in one process, but they allocate so much that they hold each other up: 24 at once get through
/// about three times as much in a process each.
///
/// The job goes to the process as a line of JSON, and back comes another with how the trial is doing whenever that's worth writing
/// down. Another line to it, or the process that started it going away, tells it to stop.
/// </remarks>
internal static class TrialProcess
{
    /// <param name="Trial">The trial as it is so far.</param>
    /// <param name="Changes">The rules that aren't what the genesis has.</param>
    /// <param name="Hours">How long it has to last in range.</param>
    /// <param name="Name">What to call the world when it's saved.</param>
    public sealed record Job(Trial Trial, Dictionary<string, float> Changes, float Hours, string Name);

    /// <summary>
    /// Starts the process and waits until it's done.
    /// </summary>
    /// <param name="folder">The batch's folder.</param>
    /// <param name="job">What to run.</param>
    /// <param name="mustStop">Asked a few times a second.</param>
    /// <param name="update">Given the trial as it is now, whenever it's been saved or has failed.</param>
    public static void Run(string folder, Job job, Func<bool> mustStop, Action<Trial> update)
    {
        ProcessStartInfo start = new(Environment.ProcessPath!, ["trial", folder])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        using var process = Process.Start(start) ?? throw new InvalidOperationException("The process didn't start.");
        var errors = process.StandardError.ReadToEndAsync();
        process.StandardInput.WriteLine(SearchFiles.Write(job));

        var isTold = false;
        while (true)
        {
            var next = process.StandardOutput.ReadLineAsync();
            while (!next.Wait(250))
            {
                if (isTold || !mustStop()) continue;

                process.StandardInput.WriteLine("stop");
                isTold = true;
            }

            if (next.Result is not { } line) break;

            update(SearchFiles.Read<Trial>(line));
        }

        process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException($"Its process failed: {errors.Result}");
    }

    /// <summary>
    /// What that process does.
    /// </summary>
    public static void Work(string folder)
    {
        // Ctrl+C goes to every process there is, but it's for the one that started this to say when to stop.
        Console.CancelKeyPress += (_, press) => press.Cancel = true;

        var job = SearchFiles.Read<Job>(Console.ReadLine() ?? throw new InvalidOperationException("There was no job."));

        // Finishes on a line, or on there being no more to come.
        var stop = Task.Run(Console.ReadLine);
        void report() => Console.WriteLine(SearchFiles.Write(job.Trial));

        TrialRun run = new(Batch.SettingsIn(folder), job.Trial, job.Changes, Batch.WorldsIn(folder));
        run.Run(job.Hours, job.Name, () => stop.IsCompleted, report);

        if (job.Trial.Failure is not null) report();
    }
}
