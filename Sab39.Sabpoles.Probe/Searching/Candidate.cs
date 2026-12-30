using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// Settings being tried, and how the worlds with them have done.
/// </summary>
internal sealed class Candidate
{
    public enum Origin
    {
        /// <summary>
        /// Nothing changed, to compare the others with.
        /// </summary>
        Unchanged,

        Random,

        /// <summary>
        /// Like one that did well, or a mixture of two.
        /// </summary>
        Variation,

        /// <summary>
        /// One of the best of an earlier batch.
        /// </summary>
        Carried,

        /// <summary>
        /// A finalist with one of its changes put back, to see whether it needed it.
        /// </summary>
        PutBack,
    }

    public int Id { get; init; }

    public Origin From { get; init; }

    /// <summary>
    /// The candidates it was made from, if any.
    /// </summary>
    public int[] Parents { get; init; } = [];

    /// <summary>
    /// Which change was put back, if that's what this is.
    /// </summary>
    public string? PutBack { get; init; }

    /// <summary>
    /// The rules that aren't what the genesis has, by the names they have in a saved world.
    /// </summary>
    public Dictionary<string, float> Changes { get; init; } = [];

    public List<Trial> Trials { get; init; } = [];

    /// <summary>
    /// How many stages it's got through.
    /// </summary>
    public int StagesPassed { get; set; }

    /// <summary>
    /// Whether there's nothing more to try with it.
    /// </summary>
    public bool IsFinished { get; set; }

    public bool HasFailed => Trials.Any(trial => trial.Failure is not null);

    /// <summary>
    /// Whether it's one of those competing to be the best, rather than there to compare them with.
    /// </summary>
    public bool IsContender => From is not (Origin.Unchanged or Origin.PutBack);

    /// <summary>
    /// What its worlds are working towards now: how many hours in range, and how many of them.
    /// </summary>
    /// <remarks>
    /// Worlds with nothing changed go straight for the last stage, and carry on whether or not the others fail, since what's wanted
    /// is how they usually go.
    /// </remarks>
    public Stage Target(SearchSettings settings)
        => From switch
        {
            Origin.Unchanged => settings.Goals.Stages[^1],
            Origin.PutBack => settings.PutBack,
            _ => settings.Goals.Stages[int.Min(StagesPassed, settings.Goals.Stages.Length - 1)],
        };

    /// <summary>
    /// How well it's done: the average of its worlds, plus some for every stage they've all got through.
    /// </summary>
    public float Score(Goals goals)
    {
        List<Trial> tried = [.. Trials.Where(trial => trial.Seconds > 0)];
        return tried.Count == 0 ? 0 : tried.Average(trial => trial.Score(goals)) + (0.5f * StagesPassed);
    }
}

/// <summary>
/// Comes up with settings to try.
/// </summary>
internal sealed class Inventor
{
    private readonly SearchSettings settings;

    /// <summary>
    /// What each rule is before it's changed.
    /// </summary>
    private readonly Dictionary<RuleDescriptor, float> original;

    private readonly RuleDescriptor[] changeable;

    public Inventor(SearchSettings settings)
    {
        this.settings = settings;

        var world = settings.Create(seed: 0, new Dictionary<string, float>()).World;
        this.original = Settings.All.ToDictionary(rule => rule, rule => rule[world]);
        this.changeable = [.. Settings.All.Where(settings.CanChange)];
    }

    public float Original(RuleDescriptor rule) => this.original[rule];

    /// <summary>
    /// The genesis with a few things picked at random changed.
    /// </summary>
    public Dictionary<string, float> Random() => Tweak(new Dictionary<string, float>(), Pick(2, 10), this.settings.RandomSpread);

    /// <summary>
    /// Something like settings that did well.
    /// </summary>
    public Dictionary<string, float> Vary(IReadOnlyDictionary<string, float> changes) => Tweak(changes, Pick(1, 5), this.settings.VariationSpread);

    /// <summary>
    /// Each rule from one or the other of two that did well, with a change or two on top.
    /// </summary>
    public Dictionary<string, float> Mix(IReadOnlyDictionary<string, float> first, IReadOnlyDictionary<string, float> second)
    {
        Dictionary<string, float> mixed = [];
        foreach (var name in first.Keys.Union(second.Keys))
        {
            var from = Pick(0, 1) == 0 ? first : second;
            if (from.TryGetValue(name, out var value)) mixed[name] = value;
        }

        return Tweak(mixed, Pick(0, 2), this.settings.VariationSpread);
    }

    private Dictionary<string, float> Tweak(IReadOnlyDictionary<string, float> changes, int count, float spread)
    {
        Dictionary<string, float> tweaked = [with(changes)];

        foreach (var rule in System.Random.Shared.GetItems(this.changeable, count).Distinct())
        {
            var value = Tweak(rule, tweaked.GetValueOrDefault(rule.FileName, Original(rule)), spread);
            if (value == Original(rule)) tweaked.Remove(rule.FileName); else tweaked[rule.FileName] = value;
        }

        return tweaked;
    }

    private float Tweak(RuleDescriptor rule, float value, float spread)
    {
        if (rule.IsSwitch) return 1 - value;

        // Nothing times anything is still nothing, so what's at 0 has something added instead.
        var by = Gaussian() * spread;
        var tweaked = value == 0 ? by : value * float.Exp(by);

        if (rule.IsWhole)
        {
            // Or a small number would hardly ever change.
            tweaked = float.Round(tweaked);
            if (tweaked == value) tweaked += float.Sign(by);
        }

        var (least, most) = this.settings.LimitsOf(rule);
        return float.Clamp(tweaked, least, most);
    }

    private static int Pick(int least, int most) => System.Random.Shared.Next(least, most + 1);

    private static float Gaussian()
    {
        var random = System.Random.Shared;
        return float.Sqrt(-2 * float.Log(1 - random.NextSingle())) * float.Cos(float.Tau * random.NextSingle());
    }
}
