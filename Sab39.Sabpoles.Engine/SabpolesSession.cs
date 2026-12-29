using Sab39.Sabric.Engine;
using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One run of the simulation, carrying on from a saved world or starting a new one from a seed: two
/// runs that start the same, ticked the same way, come out exactly the same, and so does one that's
/// saved and loaded partway.
/// </summary>
public sealed class SabpolesSession : GameSessionBase
{
    /// <summary>
    /// The world this run carries on from, until it's in the space.
    /// </summary>
    private SavedWorld? saved;

    /// <summary>
    /// Whether the random numbers start from the seed, rather than from where the saved world's had
    /// got to.
    /// </summary>
    private readonly bool startsFromSeed;

    private SabpolesSession(SavedWorld saved, int? seed)
    {
        this.saved = saved;
        this.startsFromSeed = seed is not null || saved.File.Random is null;
        Seed = seed ?? saved.File.Seed ?? Random.Shared.Next();
        World = saved.World;
        History = saved.History ?? new();

        Ticked += (_, _) => History.Update(CurrentSpace, TotalMillis);
    }

    /// <summary>
    /// How its population has changed since the world started, or since it was loaded if it was saved without that.
    /// </summary>
    public PopulationHistory History { get; }

    /// <summary>
    /// What everything in this run has in common: its rules and random numbers. Its own, so changing the
    /// rules doesn't affect any other run.
    /// </summary>
    public World World { get; }

    /// <summary>
    /// Whether this rule can be changed now. They all can, even while the run is going, as long as it's
    /// between ticks, but not one the world has already been laid out by.
    /// </summary>
    public bool CanChange(RuleDescriptor rule) => !rule.IsFixedOnceBuilt || this.saved is { File.Nourishment: null };

    public int Seed { get; }

    public override SabpolesSpace CurrentSpace => field ??= new(this);

    /// <summary>
    /// A new world.
    /// </summary>
    /// <param name="seed">What its random numbers start from.</param>
    /// <param name="genesis">What it starts from: one of <see cref="Genesis.Names"/>.</param>
    /// <param name="rules">Rules to have instead of the genesis's, by the names they have in a saved world.</param>
    public static SabpolesSession Create(int seed, string genesis = Genesis.Default, IReadOnlyDictionary<string, float>? rules = null)
        => new(Genesis.Read(genesis, rules), seed);

    /// <summary>
    /// A run carrying on from a world saved by <see cref="Save"/>.
    /// </summary>
    /// <param name="stream">The file.</param>
    /// <param name="seed">
    /// A seed to have instead of the saved one, which starts the random numbers again from it rather
    /// than carrying them on: for a different run from the same start.
    /// </param>
    /// <param name="rules">Rules to have instead of the saved ones, by the names they have there.</param>
    /// <exception cref="InvalidDataException">It isn't a saved world, or not one this version can load.</exception>
    public static SabpolesSession Load(Stream stream, int? seed = null, IReadOnlyDictionary<string, float>? rules = null)
        => new(SavedWorld.Read(stream, rules), seed);

    /// <summary>
    /// Whether worlds can be saved. Not for now, since there's no way yet to save what a sabpole inherited. Settings can be.
    /// </summary>
    public static bool CanSave => false;

    /// <summary>
    /// Saves the world as it is now, as a zip of JSON files. Has to be between ticks.
    /// </summary>
    /// <exception cref="NotSupportedException">Always, for now: see <see cref="CanSave"/>.</exception>
    public void Save(Stream stream) => (CurrentSpace.ToSaved() with { History = History }).Write(stream);

    /// <summary>
    /// Saves only the settings, as they are now: its rules. That's a saved world with
    /// nothing in it yet, so it can be loaded as one, which makes it a genesis of its own.
    /// </summary>
    /// <remarks>
    /// Without a seed, so that a new world made from it gets one of its own.
    /// </remarks>
    public void SaveSettings(Stream stream) => new SavedWorld(new(Files.Format, Rules: World.RuleValues), World, []).Write(stream);

    /// <summary>
    /// Changes all the settings to what they are in a saved world, whether or not there's anything in it.
    /// Has to be between ticks.
    /// </summary>
    /// <returns>Any rules that are different there but can't be changed now: see <see cref="CanChange"/>.</returns>
    /// <exception cref="InvalidDataException">
    /// It isn't a saved world, or not one this version can load. Nothing has been changed.
    /// </exception>
    public IReadOnlyList<RuleDescriptor> LoadSettings(Stream stream)
    {
        var from = SavedWorld.ReadSettings(stream);
        List<RuleDescriptor> unchanged = [];

        foreach (var rule in RuleDescriptor.All)
        {
            if (rule[from] == rule[World]) continue;

            if (CanChange(rule)) rule[World] = rule[from]; else unchanged.Add(rule);
        }

        return unchanged;
    }

    /// <remarks>
    /// The space isn't made until now, since the size of its grid depends on the rules, which can be changed
    /// up to here.
    /// </remarks>
    protected override void OnInit()
    {
        var world = this.saved?.File ?? throw new InvalidOperationException("Already started.");

        if (this.startsFromSeed) World.Randomness.Seed(Seed); else World.Randomness.Restore(world.Random!.State);

        CurrentSpace.Restore(this.saved);
        History.Watch(CurrentSpace);
        Resume(world.Ticks, world.Millis);

        // It's all in the space now, and big enough not to want keeping twice.
        this.saved = null;
    }
}
