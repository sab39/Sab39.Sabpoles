using System.Numerics;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// What's left of something that's died: meat, which shrinks as it decays or is eaten.
/// </summary>
/// <remarks>
/// Like a plant, it's only data, kept in the grid square its centre is in, and things swim through it rather than bumping into it. Unlike one, it drifts, though hardly at all.
/// </remarks>
/// <param name="world">The world it's in.</param>
/// <param name="position">Where its middle is.</param>
/// <param name="startingRadius">How big it was to begin with.</param>
/// <param name="richness">See <see cref="Richness"/>.</param>
public sealed class Corpse(World world, Vector2 position, float startingRadius, float richness) : IThing
{
    private readonly World world = world;

    public Vector2 Position { get; private set; } = position;

    /// <summary>
    /// The square it's in, or null if it isn't in the world. Only for <see cref="WorldGrid"/> to set.
    /// </summary>
    internal GridSquare? Square { get; set; }

    internal float StartingRadius { get; } = startingRadius;

    private float startingArea => Circle.Area(StartingRadius);

    public float Radius { get; internal set; } = startingRadius;

    public float Area => Circle.Area(Radius);

    /// <summary>
    /// How much energy there is in each unit of its area, compared with the corpse of a usual sabpole that starved. What something gets out of that is up to whatever eats it.
    /// </summary>
    public float Richness { get; } = richness;

    /// <summary>
    /// How much meat there is in all of what's left: its area, counting for more the richer it is.
    /// </summary>
    public float Meat => Area * Richness;

    public float Hue => this.world.Rules.CorpseHue;

    /// <summary>
    /// How strong its colour is, from 0 for grey to nearly 1: more the richer it is, so that what's worth eating can be told apart by eye.
    /// </summary>
    public float Saturation => GetSaturation(this.world, Richness);

    /// <summary>
    /// The same for meat this rich wherever it is, such as in a stomach.
    /// </summary>
    public static float GetSaturation(World world, float richness) => 1 - float.Exp2(-richness / world.Rules.HalfColourCorpseRichness);

    /// <summary>
    /// How little of what it was has to be left for it not to be worth keeping in the world.
    /// </summary>
    private const float LeastLeft = 0.01f;

    public bool IsGone => Area <= startingArea * LeastLeft;

    /// <summary>
    /// Takes up to <paramref name="area"/> off it, returning how much it actually gave.
    /// </summary>
    public float Shrink(float area)
    {
        var taken = float.Min(area, Area);
        Radius = float.Sqrt((Area - taken) / float.Pi);

        return taken;
    }

    /// <summary>
    /// Decays for <paramref name="seconds"/>, by as much area a second all along, returning how much it lost.
    /// </summary>
    internal float Decay(float seconds)
    {
        var lost = Shrink(startingArea * seconds / this.world.Rules.CorpseDecayTime);
        return IsGone ? lost + Shrink(Area) : lost;
    }

    /// <summary>
    /// Drifts for <paramref name="seconds"/> with the water, as something much heavier than it is would. That goes by how big it was to begin with, so it doesn't drift away as it shrinks.
    /// </summary>
    internal void Drift(Currents currents, float seconds)
        => Position = Torus.Wrap(Position + (currents.Drift(Position, startingArea * this.world.Rules.CorpseWeight) * seconds));
}