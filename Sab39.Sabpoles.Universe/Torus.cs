using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// The shape of the world: a pacman-unbounded topological donut, where leaving through any edge brings you back
/// in through the opposite one.
/// </summary>
public static class Torus
{
    /// <summary>
    /// How big the world is, with (0,0) at its top left corner and Y increasing downwards.
    /// </summary>
    /// <remarks>
    /// Much bigger than a screen. The UI looks at it through a camera that pans and zooms.
    /// </remarks>
    public static Vector2 Size => new(900, 600);

    /// <summary>
    /// The way from one point to another, the short way round the wrapping world on each axis.
    /// </summary>
    public static Vector2 Offset(Vector2 from, Vector2 to)
    {
        var offset = to - from;

        return new(
            float.Ieee754Remainder(offset.X, Size.X),
            float.Ieee754Remainder(offset.Y, Size.Y));
    }

    public static Vector2 Wrap(Vector2 position)
        => new(Wrap(position.X, Size.X), Wrap(position.Y, Size.Y));

    // Modulo that comes out non-negative, since C#'s % takes the sign of the dividend.
    private static float Wrap(float value, float size) => ((value % size) + size) % size;
}
