namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// How a world has been doing at staying in range, kept up to date as it runs, and saved so that it can carry on.
/// </summary>
/// <remarks>
/// It's allowed one peak and one dip on its way to settling. Once it's been in range for as long as the first stage, it's
/// settled, and isn't allowed to leave again. In range is within <see cref="Goals.Leeway"/> of it, except to begin with. Even in range, it isn't allowed to
/// boom or crash: see <see cref="Goals.MostSwing"/>.
/// </remarks>
internal sealed class Progress
{
    public enum Whereabouts { NotThereYet, InRange, Above, Below }

    public Whereabouts Where { get; set; }

    /// <summary>
    /// When it got to where it is, in simulated seconds from the start of the world, as every time here is.
    /// </summary>
    public float Since { get; set; }

    public bool HasPeaked { get; set; }

    public bool HasDipped { get; set; }

    /// <summary>
    /// When there were first enough sabpoles for it to be past founding.
    /// </summary>
    public float? PastFoundingAt { get; set; }

    /// <summary>
    /// The most sabpoles there have been, as an average.
    /// </summary>
    public float Highest { get; set; }

    /// <summary>
    /// The longest it's been in range for without a break, in hours.
    /// </summary>
    public float LongestInRange { get; set; }

    /// <summary>
    /// How long it's been in range for now, in hours, or 0 if it isn't.
    /// </summary>
    public float HoursInRange(float seconds) => Where is Whereabouts.InRange ? (seconds - Since) / 3600 : 0;

    // What the average is of: when there were how many.
    public List<float> RecentTimes { get; set; } = [];
    public List<int> RecentPopulations { get; set; } = [];

    // What that average was, about once a minute for as long as swings are judged over, since it's had time to settle.
    public List<float> SwingTimes { get; set; } = [];
    public List<float> SwingAverages { get; set; } = [];

    /// <summary>
    /// Takes note of how many sabpoles there are now.
    /// </summary>
    /// <returns>What's wrong, if this world has failed, or null.</returns>
    public string? Note(Goals goals, float seconds, int population)
    {
        RecentTimes.Add(seconds);
        RecentPopulations.Add(population);

        var old = RecentTimes.TakeWhile(time => time <= seconds - goals.AverageSeconds).Count();
        RecentTimes.RemoveRange(0, old);
        RecentPopulations.RemoveRange(0, old);

        var average = (float)RecentPopulations.Average();
        Highest = float.Max(Highest, average);
        if (average >= goals.FoundingSabpoles) PastFoundingAt ??= seconds;

        if (average > goals.TooManySabpoles) return Failures.TooMany;

        if (Where is Whereabouts.NotThereYet)
        {
            if (average >= goals.LeastSabpoles) Move(Whereabouts.InRange, seconds);
            return Where is Whereabouts.NotThereYet && seconds > goals.MinutesToReach * 60 ? Failures.NeverReached : null;
        }

        if (average < goals.FoundingSabpoles) return Failures.BackToFounding;

        var isTooLong = seconds - Since > goals.MinutesOutside * 60;

        switch (Where)
        {
            case Whereabouts.Above:
                if (average > goals.MostSabpoles * goals.Leeway) return isTooLong ? Failures.StayedAbove : null;

                Move(Whereabouts.InRange, seconds);
                return null;

            case Whereabouts.Below:
                if (average < goals.LeastSabpoles / goals.Leeway) return isTooLong ? Failures.StayedBelow : null;

                Move(Whereabouts.InRange, seconds);
                return null;

            default:
                LongestInRange = float.Max(LongestInRange, HoursInRange(seconds));
                return NoteInRange(goals, seconds, average);
        }
    }

    private string? NoteInRange(Goals goals, float seconds, float average)
    {
        var isAbove = average > goals.MostSabpoles * goals.Leeway;
        var isBelow = average < goals.LeastSabpoles / goals.Leeway;
        if (!isAbove && !isBelow) return NoteSwing(goals, seconds, average);

        if (HoursInRange(seconds) >= goals.Stages[0].Hours) return isAbove ? Failures.SettledThenRose : Failures.SettledThenFell;
        if (isAbove ? HasPeaked : HasDipped) return isAbove ? Failures.SecondPeak : Failures.SecondDip;

        if (isAbove) HasPeaked = true; else HasDipped = true;
        Move(isAbove ? Whereabouts.Above : Whereabouts.Below, seconds);

        return null;
    }

    private string? NoteSwing(Goals goals, float seconds, float average)
    {
        if (HoursInRange(seconds) * 60 < goals.SwingMinutes) return null;
        if (SwingTimes is [.., var last] && seconds - last < 60) return null;

        SwingTimes.Add(seconds);
        SwingAverages.Add(average);

        var old = SwingTimes.TakeWhile(time => time < seconds - (goals.SwingMinutes * 60)).Count();
        SwingTimes.RemoveRange(0, old);
        SwingAverages.RemoveRange(0, old);

        if (average > SwingAverages.Min() * goals.MostSwing) return Failures.Boomed;
        return average < SwingAverages.Max() / goals.MostSwing ? Failures.DiedOff : null;
    }

    private void Move(Whereabouts to, float seconds)
    {
        (Where, Since) = (to, seconds);
        SwingTimes.Clear();
        SwingAverages.Clear();
    }
}

/// <summary>
/// Every way for a world to fail, as the report says it.
/// </summary>
internal static class Failures
{
    public const string NeverReached = "never got into range";
    public const string TooMany = "grew out of control";
    public const string StayedAbove = "stayed above the range too long";
    public const string StayedBelow = "stayed below the range too long";
    public const string BackToFounding = "fell back to founding";
    public const string SecondPeak = "peaked a second time";
    public const string SecondDip = "dipped a second time";
    public const string Boomed = "settled, then boomed";
    public const string DiedOff = "settled, then crashed";
    public const string SettledThenRose = "settled, then grew out of range";
    public const string SettledThenFell = "settled, then shrank out of range";
    public const string NotStraight = "generations didn't rise in a straight line";
    public const string TooFewClustersOrSpecies = "too few separate clusters or species";
    public const string TooFewAble = "too few with fins, a tail and a brain";
    public const string SimplerBrains = "brains got simpler";
    public const string TooSlow = "too slow to simulate";
    public const string Crashed = "the simulation threw an error";
}
