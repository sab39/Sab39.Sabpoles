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
        this.startsFromSeed = seed is not null || saved.World.Random is null;
        Seed = seed ?? saved.World.Seed ?? Random.Shared.Next();
    }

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
    /// A run carrying on from a world saved by <see cref="Save"/>. Nothing outside it changes, rules
    /// and random numbers included, until <see cref="GameSessionBase.Init"/>.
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
    /// Saves the world as it is now, as a zip of JSON files. Has to be between ticks.
    /// </summary>
    public void Save(Stream stream) => CurrentSpace.ToSaved().Write(stream);

    /// <remarks>
    /// The rules first, since the size of the space's grid depends on them.
    /// </remarks>
    protected override void OnInit()
    {
        var (world, _, _) = this.saved ?? throw new InvalidOperationException("Already started.");

        Rules.Set(world.Rules!);
        if (this.startsFromSeed) Randomness.Seed(Seed); else Randomness.Restore(world.Random!.State);

        CurrentSpace.Restore(this.saved);
        Resume(world.Ticks, world.Millis);

        // It's all in the space now, and big enough not to want keeping twice.
        this.saved = null;
    }
}
