using System.Text.Json;

using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What everything in one world has in common: its settings, which are its rules and what a founder is, and
/// where its random numbers come from.
/// </summary>
/// <remarks>
/// Each world has its own, so any number of them can run at once in the same process, on the same thread
/// or on different ones, each with rules of its own and each repeatable from its seed.
/// </remarks>
public sealed class World
{
    /// <summary>
    /// A world with these rules, by the names they have in a saved world, and the default for every other.
    /// </summary>
    /// <exception cref="InvalidDataException">There's no rule by one of the names.</exception>
    public World(params IEnumerable<KeyValuePair<string, float>> rules)
    {
        Change(rules);
        this.original = [.. RuleDescriptor.All.Select(rule => rule[this])];
    }

    public WorldRules Rules { get; } = new();

    public FixedForNow FixedForNow { get; } = new();

    public Randomness Randomness { get; } = new();

    public Balancing Balancing { get; } = new();

    /// <summary>
    /// How many times less everything costs just now: <see cref="WorldRules.EnergyMultiplier"/>, and whatever
    /// <see cref="Balancing"/> makes of it.
    /// </summary>
    public float EnergyMultiplier => Rules.EnergyMultiplier * Balancing.Plenty;

    /// <summary>
    /// What a founder is, with ranges to pick from for whatever varies between them.
    /// </summary>
    internal GenomeFile Founder { get; set; } = Genesis.DefaultFounder;

    /// <summary>
    /// Whether founders are the same in another world as in this one.
    /// </summary>
    public bool HasSameFounderAs(World other) => FounderText(this) == FounderText(other);

    private static string FounderText(World world) => JsonSerializer.Serialize(world.Founder, FilesContext.Default.GenomeFile);

    /// <summary>
    /// What the rules were to begin with, in the order of <see cref="RuleDescriptor.All"/>.
    /// </summary>
    private readonly float[] original;

    /// <summary>
    /// What a rule was to begin with: as the genesis or the saved world had it, whatever it's been changed
    /// to since.
    /// </summary>
    public float Original(RuleDescriptor rule) => this.original[RuleDescriptor.All.IndexOf(rule)];

    /// <summary>
    /// The rules that aren't what they were to begin with.
    /// </summary>
    public IEnumerable<RuleDescriptor> ChangedRules => RuleDescriptor.All.Where((rule, index) => rule[this] != this.original[index]);

    /// <summary>
    /// Changes these rules, by the names they have in a saved world, and leaves the rest.
    /// </summary>
    /// <exception cref="InvalidDataException">There's no rule by one of the names.</exception>
    internal void Change(IEnumerable<KeyValuePair<string, float>> rules)
    {
        foreach (var (name, value) in rules)
        {
            var rule = RuleDescriptor.Named(name) ?? throw new InvalidDataException($"This version has no rule called {name}.");
            rule[this] = value;
        }
    }

    /// <summary>
    /// Every rule's value now, by the name it has in a saved world.
    /// </summary>
    internal OrderedDictionary<string, float> RuleValues => [with(RuleDescriptor.All.Select(rule => KeyValuePair.Create(rule.FileName, rule[this])))];
}
