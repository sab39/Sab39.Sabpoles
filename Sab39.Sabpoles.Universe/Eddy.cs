using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// A short-lived swirl in the water among dense plants: all or part of a circle that the water flows round, spiralling in a little
/// towards the centre, that fades in, fades out and is gone.
/// </summary>
/// <param name="Centre">The middle of the circle.</param>
/// <param name="Radius">How big the circle is. The water flows fastest along it, and moves for some way either side.</param>
/// <param name="IsClockwise">Which way round it goes, as seen on screen.</param>
/// <param name="Start">Where on the circle the water starts from, in radians clockwise from the right.</param>
/// <param name="Sweep">How far round from there it flows, in radians: all the way for one that <paramref name="IsWhole"/>.</param>
/// <param name="IsWhole">Whether it's the whole circle, all the way in to the centre, rather than an arc of it.</param>
/// <param name="Vigour">How strong it is compared with others.</param>
/// <param name="Began">When it began, in milliseconds of the world's time.</param>
/// <param name="Life">How long it lasts, in seconds.</param>
public sealed record Eddy(Vector2 Centre, float Radius, bool IsClockwise, float Start, float Sweep, bool IsWhole, float Vigour, long Began, float Life)
{
    /// <summary>
    /// 1 if it's clockwise, or -1.
    /// </summary>
    public int Sense => IsClockwise ? 1 : -1;

    private float AgeAt(long millis) => (millis - Began) / 1000f;

    public bool IsOverAt(long millis) => AgeAt(millis) >= Life;

    /// <summary>
    /// Whether it's past its strongest.
    /// </summary>
    public bool IsFadingAt(long millis) => AgeAt(millis) >= Life / 2;

    /// <summary>
    /// How far it's faded in, from 0 as it begins up to 1 halfway through its life, and back to 0 as it ends.
    /// </summary>
    public float StrengthAt(long millis)
    {
        var sin = float.Sin(float.Pi * float.Clamp(AgeAt(millis) / Life, 0, 1));
        return sin * sin;
    }

    /// <summary>
    /// The same eddy already fading out, as strong as it is now. If it's fading out anyway, that's no different.
    /// </summary>
    public Eddy FadingFrom(long millis)
    {
        var left = Life - AgeAt(millis);
        return left <= Life / 2 ? this : this with { Began = millis - (long)(left * 1000) };
    }

    /// <summary>
    /// How near the centre the water in it moves, as a fraction of its radius.
    /// </summary>
    public float InnerEdge(WorldRules rules) => IsWhole ? 0 : 1 - rules.EddyBreadth;

    /// <summary>
    /// How far from the centre the water in one moves, as a fraction of its radius.
    /// </summary>
    public static float OuterEdge(WorldRules rules) => 1 + rules.EddyBreadth;

    /// <summary>
    /// Which way the water in it flows at this angle round the circle, as a unit vector.
    /// </summary>
    public static Vector2 DirectionAt(float angle, int sense, WorldRules rules)
    {
        var (sin, cos) = float.SinCos(angle);
        return DirectionAt(new Vector2(cos, sin), sense, rules);
    }

    /// <summary>
    /// The same for this way out from the centre, as a unit vector.
    /// </summary>
    private static Vector2 DirectionAt(Vector2 outwards, int sense, WorldRules rules)
        => Vector2.Normalize((new Vector2(-outwards.Y, outwards.X) * sense) - (outwards * rules.EddyInflow));

    /// <summary>
    /// How fast it moves the water at <paramref name="position"/>, in world units per second.
    /// </summary>
    /// <remarks>
    /// Nearly as fast for most of the way from the circle out to its edges, and none at them. Inside a whole one it's slower towards the centre, as
    /// if it all turned together. An arc eases in and out at its ends too.
    /// </remarks>
    public Vector2 FlowAt(Vector2 position, long millis, WorldRules rules) => FullFlowAt(position, rules) * StrengthAt(millis);

    /// <summary>
    /// How fast it moves the water at <paramref name="position"/> when it's at its strongest: see <see cref="FlowAt"/>.
    /// </summary>
    internal Vector2 FullFlowAt(Vector2 position, WorldRules rules) => FullFlow(Torus.Offset(Centre, position), rules);

    /// <param name="offset">The way there from the centre.</param>
    /// <param name="rules">The world's rules.</param>
    /// <inheritdoc cref="FullFlowAt"/>
    internal Vector2 FullFlow(Vector2 offset, WorldRules rules)
    {
        var distance = offset.Length();
        if (distance <= 0) return Vector2.Zero;

        var fromCircle = (distance / Radius) - 1;
        var aside = float.Abs(fromCircle) / rules.EddyBreadth;
        var isInside = IsWhole && fromCircle < 0;
        if (aside >= 1 && !isInside) return Vector2.Zero;

        var speed = rules.EddySpeed * Vigour * (isInside ? distance / Radius : 1 - (aside * aside * aside * aside));

        if (!IsWhole)
        {
            var angle = float.Atan2(offset.Y, offset.X);
            var along = Turned((angle - Start) * Sense) / Sweep;
            if (along >= 1) return Vector2.Zero;

            speed *= float.Min(1, 4 * float.Min(along, 1 - along));
        }

        return DirectionAt(offset / distance, Sense, rules) * speed;
    }

    /// <summary>
    /// Whether it could move the water anywhere in a square, going by how near its centre the square comes and, for an arc, which way it is from there.
    /// </summary>
    /// <remarks>
    /// It might say so of one that it only nearly reaches, but never misses any that it does.
    /// </remarks>
    /// <param name="corner">The square's top left corner.</param>
    /// <param name="size">How big the square is.</param>
    /// <param name="rules">The world's rules.</param>
    internal bool CouldReach(Vector2 corner, float size, WorldRules rules)
    {
        // Something at the very edge of a square shouldn't be missed because of rounding.
        const float leeway = 0.01f;

        Vector2 half = new((size / 2) + leeway);
        var offset = Torus.Offset(Centre, corner + new Vector2(size / 2));
        var aside = Vector2.Abs(offset);

        var nearest = Vector2.Max(Vector2.Zero, aside - half).Length();
        if (nearest >= Radius * OuterEdge(rules)) return false;
        if (IsWhole) return true;

        var furthest = (aside + half).Length();
        if (furthest <= Radius * InnerEdge(rules)) return false;

        // How far either side of its middle the square can be, as seen from the centre: as if it were a circle round its corners.
        var (distance, around) = (offset.Length(), half.Length());
        if (distance <= around) return true;

        var spread = float.Asin(around / distance);
        var along = Turned((float.Atan2(offset.Y, offset.X) - Start) * Sense);

        return along - spread <= Sweep || along + spread >= float.Tau;
    }

    /// <summary>
    /// An angle as from 0 up to a whole turn.
    /// </summary>
    /// <remarks>
    /// Finding a remainder is slow, and it's hardly ever more than a turn either way.
    /// </remarks>
    private static float Turned(float angle)
    {
        var turned = (float.Abs(angle) < float.Tau ? angle : angle % float.Tau) + float.Tau;

        // Never more than two turns, but it can round up to exactly that.
        if (turned >= float.Tau) turned -= float.Tau;
        return turned >= float.Tau ? turned - float.Tau : turned;
    }
}
