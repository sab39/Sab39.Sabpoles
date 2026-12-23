using Sab39.Sabric.Engine;
using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One run of the simulation, from a seed or carrying on from a saved world: two runs with the same
/// seed, ticked the same way, come out exactly the same, and so does one that's saved and loaded
/// partway.
/// </summary>
public sealed class SabpolesSession(int seed) : GameSessionBase
{
    /// <summary>
    /// A run from a seed picked at random.
    /// </summary>
    public SabpolesSession()
        : this(Random.Shared.Next())
    {
    }

    public int Seed { get; } = seed;

    public override SabpolesSpace CurrentSpace => field ??= new(this);

    /// <summary>
    /// The world this run carries on from, if it isn't a new one.
    /// </summary>
    private SavedWorld? loaded;

    /// <summary>
    /// A run carrying on from a world saved by <see cref="Save"/>. Nothing outside it changes, rules
    /// and random numbers included, until <see cref="GameSessionBase.Init"/>.
    /// </summary>
    /// <exception cref="InvalidDataException">It isn't a saved world, or not one this version can load.</exception>
    public static SabpolesSession Load(Stream stream)
    {
        var saved = SavedWorld.Read(stream);
        return new(saved.World.Seed) { loaded = saved };
    }

    /// <summary>
    /// Saves the world as it is now, as a zip of JSON files. Has to be between ticks.
    /// </summary>
    public void Save(Stream stream) => CurrentSpace.ToSaved().Write(stream);

    /// <remarks>
    /// The rules first, since the size of the space's grid depends on them.
    /// </remarks>
    protected override void OnInit()
    {
        if (this.loaded is not { } saved)
        {
            Randomness.Seed(Seed);
            CurrentSpace.Populate();
            return;
        }

        Rules.Set(saved.World.Rules);
        Randomness.Restore(saved.World.Random.State);
        CurrentSpace.Restore(saved);
        Resume(saved.World.Ticks, saved.World.Millis);

        // It's all in the space now, and big enough not to want keeping twice.
        this.loaded = null;
    }
}
