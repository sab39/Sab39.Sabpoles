using System.Numerics;

namespace Sab39.Sabpoles.Evolution.Reproduction;

/// <summary>
/// A sign of trying to mate, shown inside the sabpole that holds it: kept only to be shown, not for
/// anything the rules need.
/// </summary>
public sealed class MatingSignal(float localAngle, float hue)
{
    /// <summary>
    /// The side of the body it shows on, as the direction of the partner relative to the way this
    /// sabpole was facing, in radians - so it can be drawn turning with the body.
    /// </summary>
    public float LocalAngle { get; } = localAngle;

    /// <summary>
    /// The colour of whoever sent it, which for a father's signal is not the sabpole showing it.
    /// </summary>
    public float Hue { get; } = hue;

    /// <summary>
    /// How long ago it happened, in seconds of simulation time.
    /// </summary>
    public float Age { get; private set; }

    public void Advance(float seconds) => Age += seconds;
}

/// <summary>
/// A try at fathering that found no partner willing to mother, shown loose in the world rather than
/// inside anybody.
/// </summary>
public sealed class UnpairedFatheringSignal(Vector2 origin, Vector2 direction, float senderRadius)
{
    /// <summary>
    /// Just inside the edge of the father's body, on the side facing the partner.
    /// </summary>
    public Vector2 Origin { get; } = origin;

    /// <summary>
    /// The direction of the partner, as a unit vector.
    /// </summary>
    public Vector2 Direction { get; } = direction;

    /// <summary>
    /// How big the father was, so the signal can be drawn at the same scale as a paired one.
    /// </summary>
    public float SenderRadius { get; } = senderRadius;

    /// <inheritdoc cref="MatingSignal.Age"/>
    public float Age { get; private set; }

    public void Advance(float seconds) => Age += seconds;
}
