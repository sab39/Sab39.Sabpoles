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

/// <summary>
/// A thing that can move from one square of the grid to another: see <see cref="WorldGrid.Refile"/>.
/// </summary>
public interface IMover : IThing
{
    /// <summary>
    /// Its place in the order things came into the world, which is the order those in the same square are gone through in. So that doesn't depend on when each got there.
    /// </summary>
    long Serial { get; }

    /// <summary>
    /// The square it was in when it was last filed, or null if it isn't in the world. Only for <see cref="WorldGrid"/> to set.
    /// </summary>
    GridSquare? Square { get; set; }
}
