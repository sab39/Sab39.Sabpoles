using System.Numerics;

using Sab39.Sabric.Engine;
using Sab39.Sabric.Engine.Aether;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// The arena: a pacman-unbounded topological donut, where leaving through any edge brings you back
/// in through the opposite one.
/// </summary>
public sealed class SabpolesSpace(GameSessionBase session) : AetherSpace(session)
{
    /// <summary>
    /// How big the arena is, with (0,0) at its top left corner and Y increasing downwards.
    /// </summary>
    /// <remarks>
    /// The UI takes its viewBox from here rather than the two of them agreeing by coincidence.
    /// </remarks>
    public static Vector2 WorldSize => new(300, 200);

    private const int StartingPopulation = 20;

    /// <summary>
    /// How fast every sabpole swims, in world units per second.
    /// </summary>
    private const float SwimSpeed = 15;

    /// <summary>
    /// Fills the arena with sabpoles at random places, facing random ways.
    /// </summary>
    public void Populate()
    {
        for (var i = 0; i < StartingPopulation; i++) Add(NewSabpole());
    }

    /// <remarks>
    /// Swimming is nothing more than the velocity it starts with: there is no drag, so it keeps it.
    /// </remarks>
    private static Sabpole NewSabpole()
    {
        var heading = Random.Shared.NextSingle() * float.Tau;
        var (sin, cos) = float.SinCos(heading);

        return new()
        {
            Position = new Vector2(Random.Shared.NextSingle(), Random.Shared.NextSingle()) * WorldSize,
            Rotation = heading,
            Velocity = new Vector2(cos, sin) * SwimSpeed,
            Hue = Random.Shared.NextSingle() * 360,
        };
    }

    /// <remarks>
    /// After base, which is where the world steps and the objects are synced back out of it, so the
    /// wrap works on settled positions and is pushed to the bodies at the start of the next advance.
    /// </remarks>
    protected override void OnAdvance(long delta)
    {
        base.OnAdvance(delta);

        foreach (var obj in GameObjects) obj.Position = Wrap(obj.Position);
    }

    private static Vector2 Wrap(Vector2 position)
        => new(Wrap(position.X, WorldSize.X), Wrap(position.Y, WorldSize.Y));

    // Modulo that comes out non-negative, since C#'s % takes the sign of the dividend.
    private static float Wrap(float value, float size) => ((value % size) + size) % size;
}
