namespace Sab39.Sabpoles.Universe;

/// <summary>
/// The world that everything in one run exists in: its settings, where its random numbers come from, its ground and plants, and its water.
/// </summary>
/// <remarks>
/// Each run has its own, so any number of them can go at once in the same process, on the same thread
/// or on different ones, each with rules of its own and each repeatable from its seed.
///
/// It knows nothing about what lives in it, beyond where that is and what it looks like: see <see cref="IThing"/>.
/// </remarks>
public sealed class World
{
    /// <summary>
    /// A world with these values for some of its rules, by the names they have in a saved world, and the default for every other.
    /// </summary>
    /// <param name="catalog">Every rule it has.</param>
    /// <param name="rules">The values.</param>
    /// <exception cref="InvalidDataException">There's no rule by one of the names.</exception>
    public World(RuleCatalog catalog, params IEnumerable<KeyValuePair<string, float>> rules)
    {
        Catalog = catalog;
        this.settings = catalog.SettingsTypes.ToDictionary(type => type, type => Activator.CreateInstance(type)!);
        Rules = Get<WorldRules>();

        Change(rules);
        this.original = [.. catalog.All.Select(rule => rule[this])];
    }

    // Settings.

    /// <summary>
    /// Every rule it has.
    /// </summary>
    public RuleCatalog Catalog { get; }

    private readonly Dictionary<Type, object> settings;

    /// <summary>
    /// The same, by <see cref="Slot{T}.Index"/>, as each is asked for, since some are needed many times every tick.
    /// </summary>
    private object?[] slots = [];

    private static int slotCount;

    private static class Slot<T>
    {
        public static int Index { get; } = Interlocked.Increment(ref slotCount) - 1;
    }

    /// <summary>
    /// This world's settings of one kind, which have to be from a class marked with <see cref="SettingsAttribute"/>.
    /// </summary>
    public T Get<T>()
        where T : class
    {
        var index = Slot<T>.Index;
        if (index < this.slots.Length && this.slots[index] is T known) return known;

        var found = (T)Get(typeof(T));
        if (index >= this.slots.Length) Array.Resize(ref this.slots, index + 1);
        this.slots[index] = found;

        return found;
    }

    internal object Get(Type type)
        => this.settings.TryGetValue(type, out var found) ? found : throw new ArgumentException($"{type} isn't one of this world's kinds of settings.", nameof(type));

    /// <summary>
    /// The settings that are about the world itself.
    /// </summary>
    public WorldRules Rules { get; }

    /// <summary>
    /// What the rules were to begin with, in the order they're in in the catalog.
    /// </summary>
    private readonly float[] original;

    /// <summary>
    /// What a rule was to begin with: as the genesis or the saved world had it, whatever it's been changed
    /// to since.
    /// </summary>
    public float Original(RuleDescriptor rule) => this.original[Catalog.All.IndexOf(rule)];

    /// <summary>
    /// The rules that aren't what they were to begin with.
    /// </summary>
    public IEnumerable<RuleDescriptor> ChangedRules => Catalog.All.Where((rule, index) => rule[this] != this.original[index]);

    /// <summary>
    /// Changes these rules, by the names they have in a saved world, and leaves the rest.
    /// </summary>
    /// <exception cref="InvalidDataException">There's no rule by one of the names.</exception>
    internal void Change(IEnumerable<KeyValuePair<string, float>> rules)
    {
        foreach (var (name, value) in rules)
        {
            var rule = Catalog.Named(name) ?? throw new InvalidDataException($"This version has no rule called {name}.");
            rule[this] = value;
        }
    }

    /// <summary>
    /// Every rule's value now, by the name it has in a saved world.
    /// </summary>
    internal OrderedDictionary<string, float> RuleValues => [with(Catalog.All.Select(rule => KeyValuePair.Create(rule.FileName, rule[this])))];

    // What's in it.

    /// <summary>
    /// What its currents come from. Its random numbers start from it as well, for a new world.
    /// </summary>
    /// <remarks>
    /// It has to be set before <see cref="Currents"/> is first used.
    /// </remarks>
    public int Seed { get; set; }

    public Randomness Randomness { get; } = new();

    public Balancing Balancing { get; } = new();

    /// <summary>
    /// The world's squares: its plants, where the things in it are, and its nourishment.
    /// </summary>
    /// <remarks>
    /// Laid out when it's first asked for, since how big the squares are is one of the rules.
    /// </remarks>
    public WorldGrid Grid => field ??= new(this);

    /// <summary>
    /// How the water is moving.
    /// </summary>
    public Currents Currents => field ??= new(this, Grid, Seed);

    /// <summary>
    /// What's come off anything that's been hurt in the last moment.
    /// </summary>
    public Splashes Splashes { get; } = new();

    /// <summary>
    /// How many times as much energy eating plants gives just now: <see cref="WorldRules.EnergyMultiplier"/>, and whatever
    /// <see cref="Balancing"/> makes of it.
    /// </summary>
    /// <remarks>
    /// Only plants. What meat gives goes by the rule alone, so those that live on it are held back by how many others there are to die instead.
    /// </remarks>
    public float PlantEnergyMultiplier => Rules.EnergyMultiplier * Balancing.Plenty;
}
