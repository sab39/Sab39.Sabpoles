using System.Globalization;

using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Evolution.Organs;


namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// One of the graphs that can be on the dashboard, and how to draw it: see <see cref="GraphView"/>.
/// </summary>
/// <param name="Id">What it's called in a saved layout.</param>
/// <param name="Title">What it's called on screen.</param>
public abstract record Graph(string Id, string Title)
{
    /// <summary>
    /// Anything more there is to say about it.
    /// </summary>
    public string? Note { get; init; }

    /// <summary>
    /// Every graph there is.
    /// </summary>
    public static IReadOnlyList<Graph> All { get; } =
    [
        new AgeBandsGraph("sabpolesByAge", "Sabpoles over time, by age"),
        .. OfSpread("generation", "Generations", new(Spread.Generation, IsWhole: true, Whole)),
        .. OfSpread("age", "Ages", new(Spread.Age, IsWhole: false, step => Time(AgeScale.SecondsAt(step))) { EndsAtPeak = true }),
        .. OfSpread("energy", "How full of energy", new(Spread.Energy, IsWhole: false, Percent) { Most = 20 }),
        .. OfSpread("bodySize", "Body sizes", new(Spread.BodySize, IsWhole: false, Tenths), "The radius each grows to."),
        .. OrganMeasure.All.SelectMany(measure => OfSpread(measure.Name, measure.Title, new(Spread.Of(measure), measure.IsWhole, measure.IsWhole ? Whole : Tenths), measure.Note)),
        new HuesOverTimeGraph("hueOverTime", "Hues over time") { Note = "How many sabpoles there have been of each hue, in that hue." },
        new HuesNowGraph("hueNow", "Hues now") { Note = "How many sabpoles there are of each hue, in that hue." },
        .. OfSpread("pregnancy", "Pregnancy lengths", new(Spread.PregnancyLength, IsWhole: false, seconds => Time(seconds)), "How long each one under way takes, if it doesn't have to wait for food."),
        new SeriesGraph(
            "comingAndGoing",
            "Births, deaths and founders, a minute",
            [
                new("born", "#53c556", (from, to) => PerMinute(from, to, Total.Born)),
                new("died", "#eb6263", (from, to) => PerMinute(from, to, Total.Died)),
                new("founders", "#9887ef", (from, to) => PerMinute(from, to, Total.Spawned)),
            ]),
        new SeriesGraph(
            "lifeExpectancy",
            "Life expectancy",
            [new("average age at death", Blue, (from, to) => AtDeath(from, to, Total.AgeAtDeath))])
        {
            Format = value => Time(value),
        },
        new SeriesGraph(
            "causesOfDeath",
            "Causes of death, a minute",
            [
                new("in childbirth", Blue, (from, to) => PerMinute(from, to, Total.DiedInChildbirth)),
                new("newborn", Orange, (from, to) => PerMinute(from, to, Total.DiedNewborn)),
                new("old age", Aqua, (from, to) => PerMinute(from, to, Total.DiedWornOut)),
                new("hungry", Yellow, (from, to) => PerMinute(from, to, Total.DiedHungry)),
            ])
        {
            IsStacked = true,
            Note = "Newborn is within a second of being born. Old age is being worn out enough that even a well-fed one starts to die of it. Hungry is any other.",
        },
        new SeriesGraph(
            "mating",
            "Tries at mating, a minute",
            [
                new("tries", Blue, (from, to) => PerMinute(from, to, Total.MatingTries)),
                new("reciprocated", Orange, (from, to) => PerMinute(from, to, Total.MatingPairs)),
                new("conceived", Aqua, (from, to) => PerMinute(from, to, Total.Conceived)),
            ])
        {
            Note = "Times that two met and either tried, that one tried to father and the other to mother, and that it worked.",
        },
        new SeriesGraph(
            "children",
            "Children in a lifetime",
            [
                new("mothered", Blue, (from, to) => AtDeath(from, to, Total.MotheredByDeath)),
                new("fathered", Orange, (from, to) => AtDeath(from, to, Total.FatheredByDeath)),
            ])
        {
            Note = "The average for those that died about then. Fathered counts any conceived, born or not.",
        },
        new SeriesGraph(
            "energySpent",
            "What energy is spent on",
            [.. EnergyUses.All.GroupBy(use => use.Label).Select((same, i) => new Series(same.Key, palette[i % palette.Length], (from, to) => ShareSpent(from, to, [.. same])))])
        {
            IsStacked = true,
            Most = 100,
            Format = value => $"{Number(value)}%",
            Note = "Not counting what a mother gives her child to start with.",
        },
        new SeriesGraph("balancing", "How hard energy is balancing the population", [new("the whole push", Blue, (_, to) => KnownOnly(to[Level.Plenty])), new("the part that builds up", Orange, (_, to) => KnownOnly(to[Level.StandingPlenty]))])
        {
            IsRatio = true,
            Format = Ratio,
            Note = "How many times as plentiful as usual it's making energy. Above the middle, it's helping the population up, and below, holding it down. In the middle, it isn't doing anything, which is always so unless it's turned on in the settings. If both stay level and together, that's how plentiful energy has to be for this world to be stable.",
        },
        new SeriesGraph("plants", "Plants", [new("plants", Green, (_, to) => to[Level.Plants])]),
        new SeriesGraph("plantArea", "Plant area", [new("area", Green, (_, to) => to[Level.PlantArea])]) { Note = "A dying plant counts for less the less fresh it is." },
        new SeriesGraph("trunks", "Trunks", [new("plants with trunks", Green, (_, to) => to[Level.Trunks]), new("bare trunks", Orange, (_, to) => to[Level.BareTrunks])])
        {
            Note = "How many plants have trunks, and how many of those have nothing else left, having been eaten or died back.",
        },
        new SeriesGraph(
            "haveEverything",
            "Fins, tail and brain",
            [new("fins, tail and brain", Blue, (_, to) => 100 * to[Level.HaveFinsTailAndBrain]), new("and eyes", Orange, (_, to) => 100 * to[Level.HaveEverything])])
        {
            Format = value => $"{Number(value)}%",
            Note = "How many have fins, a tail and at least three hidden neurons all at once, and how many of those have an eye too.",
        },
        new SeriesGraph("clusters", "Clusters", [new("clusters", Green, (_, to) => to[Level.Clusters])]) { Note = "How many separate clusters of plants there are with at least 10 sabpoles living in them." },
        new SeriesGraph("nourishment", "Nourishment in the ground", [new("nourishment", Orange, (_, to) => to[Level.Nourishment])]),
        new SeriesGraph(
            "learning",
            "Learning against random drift",
            [
                new("moved by learning", Blue, (_, to) => to[Level.LearnedDrift]),
                new("moved at random", Orange, (_, to) => to[Level.RandomDrift]),
            ])
        {
            Note = "How far each connection's weight has moved since birth, on average. Learning has to be a good part of it to mean much.",
        },
        .. OfSpread("learnedShare", "How much of drift is learning", new(Spread.LearnedShare, IsWhole: false, Percent) { Most = 20 }, "The share of how far each one's weights have moved since birth that's from learning rather than at random."),
        new SeriesGraph("geneticDistance", "Genetic diversity", [new("average difference", Blue, (_, to) => KnownOnly(to[Level.GeneticDistance]))]) { Note = "How genetically different any two are, among 30 at a time." },
        new SeriesGraph("geneticGroups", "Genetic groups", [new("groups", Blue, (_, to) => KnownOnly(to[Level.GeneticGroups]))])
        {
            Note = "How many separate groups they're in: at least twice as different from each other as within themselves. More than one that lasts might be species.",
        },
    ];

    /// <summary>
    /// The graphs there are to start with.
    /// </summary>
    public static IReadOnlyList<Graph> Default { get; } = [.. All.Where(graph => graph.Id is "sabpolesByAge" or "generationOverTime" or "generationNow")];

    private static Graph[] OfSpread(string id, string title, SpreadScale scale, string? note = null)
        => [
            new SpreadOverTimeGraph($"{id}OverTime", $"{title} over time", scale) { Note = note },
            new SpreadNowGraph($"{id}Now", $"{title} now", scale) { Note = note },
        ];

    // Colours for telling things apart on a dark background, always given out in this order, which is what keeps any two
    // next to each other easy to tell apart.
    private const string Blue = "#338ced";
    private const string Orange = "#e76624";
    private const string Aqua = "#00a888";
    private const string Yellow = "#d28e05";
    private const string Magenta = "#e24d8b";
    private const string Green = "#0aac23";
    private const string Violet = "#9887ef";

    /// <summary>
    /// All of them, for things there could be any number of.
    /// </summary>
    private static string[] palette => [Blue, Orange, Aqua, Yellow, Magenta, Green, Violet];

    // Working things out between two samples. Null where there's nothing to go by.

    private static float? PerMinute(Sample from, Sample to, Total total)
        => to.Seconds > from.Seconds ? (float)((to[total] - from[total]) * 60 / (to.Seconds - from.Seconds)) : null;

    private static float? AtDeath(Sample from, Sample to, Total total)
        => to[Total.Died] > from[Total.Died] ? (float)((to[total] - from[total]) / (to[Total.Died] - from[Total.Died])) : null;

    private static float? ShareSpent(Sample from, Sample to, params EnergyUse[] uses)
    {
        double spent(IEnumerable<EnergyUse> on) => on.Sum(use => to.Spent(use) - from.Spent(use));

        var all = spent(EnergyUses.All);
        return all > 0 ? (float)(100 * spent(uses) / all) : null;
    }

    private static float? KnownOnly(float value) => value > 0 ? value : null;

    // How to write things.

    private static string Whole(float step) => string.Create(CultureInfo.InvariantCulture, $"{step:0.#}");

    private static string Tenths(float step) => string.Create(CultureInfo.InvariantCulture, $"{step / 10:0.0}");

    private static string Percent(float step) => string.Create(CultureInfo.InvariantCulture, $"{100 * step * Sample.EnergyStep:0}%");

    /// <summary>
    /// A number with only as many decimal places as it needs to mean something.
    /// </summary>
    public static string Number(float value)
        => value.ToString(float.Abs(value) switch { >= 100 or 0 => "0", >= 1 => "0.#", >= 0.1f => "0.##", _ => "0.####" }, CultureInfo.InvariantCulture);

    /// <summary>
    /// How many times more or less than usual something is.
    /// </summary>
    private static string Ratio(float value)
    {
        var times = value.ToString("0.##", CultureInfo.InvariantCulture);
        if (times == "1") return "none";

        return value > 1 ? $"×{times}" : string.Create(CultureInfo.InvariantCulture, $"÷{1 / value:0.##}");
    }

    /// <summary>
    /// A time always down to the second, however long it is.
    /// </summary>
    public static string TimeToSecond(long seconds)
        => seconds >= 3600 ? $"{seconds / 3600}h {seconds / 60 % 60}m {seconds % 60}s"
            : seconds >= 60 ? $"{seconds / 60}m {seconds % 60}s"
            : $"{seconds}s";

    public static string Time(float seconds)
    {
        var time = TimeSpan.FromSeconds(seconds);
        if (time.TotalHours >= 1) return $"{(int)time.TotalHours}h {time.Minutes:00}m";

        return time.TotalMinutes >= 1 ? $"{time.Minutes}m {time.Seconds:00}s" : $"{time.Seconds}s";
    }
}

/// <summary>
/// How many sabpoles there have been, in bands of age.
/// </summary>
public sealed record AgeBandsGraph(string Id, string Title) : Graph(Id, Title);

/// <summary>
/// How many sabpoles there have been of each hue, in bands of that hue.
/// </summary>
public sealed record HuesOverTimeGraph(string Id, string Title) : Graph(Id, Title);

/// <summary>
/// How many sabpoles there are of each hue, in bars of that hue.
/// </summary>
public sealed record HuesNowGraph(string Id, string Title) : Graph(Id, Title);

/// <summary>
/// How many sabpoles there have been at each step of something, shaded by how many, with the median.
/// </summary>
public sealed record SpreadOverTimeGraph(string Id, string Title, SpreadScale Scale) : Graph(Id, Title);

/// <summary>
/// How many sabpoles there are at each step of something.
/// </summary>
public sealed record SpreadNowGraph(string Id, string Title, SpreadScale Scale) : Graph(Id, Title);

/// <summary>
/// Lines for one or more things over time, or if they're stacked, bands that add up.
/// </summary>
public sealed record SeriesGraph(string Id, string Title, IReadOnlyList<Series> Series) : Graph(Id, Title)
{
    public bool IsStacked { get; init; }

    /// <summary>
    /// Whether it's of how many times more or less than usual things are, all more than 0. Then 1 is in the middle, and twice as much is
    /// as far above it as half as much is below. Not for one that's stacked.
    /// </summary>
    public bool IsRatio { get; init; }

    /// <summary>
    /// What the top is always at, or null for whatever fits.
    /// </summary>
    public float? Most { get; init; }

    /// <summary>
    /// How to write a value.
    /// </summary>
    public Func<float, string> Format { get; init; } = Number;
}

/// <param name="Name">What it is.</param>
/// <param name="Colour">What it's drawn in.</param>
/// <param name="ValueOf">What it comes to between two samples, or at the second of them, or null if there's no telling.</param>
public sealed record Series(string Name, string Colour, Func<Sample, Sample, float?> ValueOf);

/// <summary>
/// How to show the steps something is counted in.
/// </summary>
/// <param name="Spread">What it is.</param>
/// <param name="IsWhole">Whether each step is a whole number of something, rather than a stretch from one amount to the next.</param>
/// <param name="Format">How to write where a step starts.</param>
public sealed record SpreadScale(Spread Spread, bool IsWhole, Func<float, string> Format)
{
    /// <summary>
    /// How many steps there always are, or null for as many as there have been any in.
    /// </summary>
    public int? Most { get; init; }

    /// <summary>
    /// Whether to go only as high as it's been, instead of up to the next round number of steps, for when steps aren't
    /// what's written.
    /// </summary>
    public bool EndsAtPeak { get; init; }

    /// <summary>
    /// What steps from one to another are called.
    /// </summary>
    public string Name(int first, int last)
        => IsWhole
            ? first == last ? Format(first) : $"{Format(first)}–{Format(last)}"
            : $"{Format(first)}–{Format(last + 1)}";
}
