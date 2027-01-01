using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// A drop of something coming off a thing that's been hurt, for a moment.
/// </summary>
/// <param name="origin">Where it came off.</param>
/// <param name="reach">How far it gets, and which way.</param>
/// <param name="radius">How big it is.</param>
public sealed class Splash(Vector2 origin, Vector2 reach, float radius)
{
    /// <summary>
    /// How long each lasts, in seconds.
    /// </summary>
    public const float Duration = 0.7f;

    private readonly Vector2 origin = origin;
    private readonly Vector2 reach = reach;

    public float Radius { get; } = radius;

    /// <summary>
    /// How much of its time has gone by, from 0 to 1.
    /// </summary>
    public float Progress { get; private set; }

    /// <summary>
    /// Where it is now: fast to begin with, and slowing to a stop.
    /// </summary>
    public Vector2 Position => this.origin + (this.reach * (1 - ((1 - Progress) * (1 - Progress))));

    /// <returns>Whether there's any of its time left.</returns>
    internal bool Advance(float seconds)
    {
        Progress = float.Min(1, Progress + (seconds / Duration));
        return Progress < 1;
    }
}

/// <summary>
/// All the splashes there are in a world just now. Nothing in the simulation goes by them, and they aren't saved: they're for watching.
/// </summary>
public sealed class Splashes
{
    private readonly List<Splash> all = [];

    public IReadOnlyList<Splash> All => this.all;

    public void Add(Splash splash) => this.all.Add(splash);

    public void Advance(float seconds)
    {
        if (this.all.Count > 0) this.all.RemoveAll(splash => !splash.Advance(seconds));
    }
}
