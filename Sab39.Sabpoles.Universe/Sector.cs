using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Part of a circle, like a slice of a pie: everywhere within so far of its centre, and within so much either side of one way out from there.
/// </summary>
/// <remarks>
/// For ruling out what can't be in it without working out any angles. So it can say that something just outside it might be in it, but never the other
/// way round.
/// </remarks>
public readonly struct Sector
{
    /// <summary>
    /// How much further round it goes than it was asked to, in radians, so that rounding can't rule out anything at its edge.
    /// </summary>
    private const float Leeway = 0.002f;

    private readonly Vector2 facing;
    private readonly float reach;

    // Of how far it goes either side.
    private readonly float sin;
    private readonly float cos;
    private readonly bool isWhole;

    /// <param name="direction">Which way the middle of it is from its centre, in radians.</param>
    /// <param name="halfWidth">How far it goes either side of that, in radians.</param>
    /// <param name="reach">How far out it goes.</param>
    public Sector(float direction, float halfWidth, float reach)
    {
        var (sin, cos) = float.SinCos(direction);
        this.facing = new(cos, sin);
        this.reach = reach;

        (this.sin, this.cos) = float.SinCos(halfWidth + Leeway);
        this.isWhole = halfWidth + Leeway >= float.Pi;
    }

    /// <summary>
    /// Whether somewhere might be in it.
    /// </summary>
    /// <param name="offset">The way there from its centre.</param>
    /// <param name="distance">How far that is.</param>
    public bool MightContain(Vector2 offset, float distance)
        => distance < this.reach && (this.isWhole || Vector2.Dot(offset, this.facing) >= this.cos * distance);

    /// <summary>
    /// Whether any of a circle might be in it.
    /// </summary>
    /// <param name="offset">The way to the circle's middle from its centre.</param>
    /// <param name="radius">How big the circle is.</param>
    public bool MightTouch(Vector2 offset, float radius)
    {
        var squared = offset.LengthSquared();
        if (squared >= (this.reach + radius) * (this.reach + radius)) return false;
        if (this.isWhole || squared <= radius * radius) return true;

        var ahead = Vector2.Dot(offset, this.facing);
        var aside = float.Abs((offset.X * this.facing.Y) - (offset.Y * this.facing.X));

        // How far past the nearer edge the middle is, straight across from the edge.
        var past = (aside * this.cos) - (ahead * this.sin);
        if (past <= 0) return true;

        // More than a quarter turn past it, the nearest place in it is its centre, which is outside the circle.
        return past <= radius && (ahead * this.cos) + (aside * this.sin) > 0;
    }
}
