using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Something in the world, as anything else there can tell from the outside.
/// </summary>
public interface IThing
{
    Vector2 Position { get; }

    float Radius { get; }

    /// <summary>
    /// What colour it is, in degrees round the colour wheel.
    /// </summary>
    float Hue { get; }

    /// <summary>
    /// How saturated that is, from 0 for grey to 1.
    /// </summary>
    float Saturation { get; }
}
