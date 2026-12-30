using System.Numerics;

using Sab39.Core.Components;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Food: a disc that grows until it can't, then slowly dies, and shrinks as it is eaten.
/// </summary>
/// <remarks>
/// Not a game object: just data, kept in the grid square its centre is in. Nothing ever moves a
/// plant, and a sabpole swims through one rather than bumping into it, eating as it goes if it wants
/// to.
///
/// Announces being eaten for itself, so that what's drawn of a plant being eaten can keep up with
/// it; everything else about it is announced through its square, which can be drawn less often.
/// </remarks>
public sealed class Plant(World world, Vector2 position, float radius) : IThing, IChangeNotifier
{
    private readonly World world = world;

    /// <summary>
    /// Raised at the end of a tick in which it was eaten, for redrawing it. Growing, dying, and
    /// being added or removed are announced through its square instead.
    /// </summary>
    public event EventHandler? Changed;

    internal bool IsDirty { get; set; }

    internal void RaiseChanged()
    {
        IsDirty = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public Vector2 Position { get; } = position;

    /// <summary>
    /// The square it's in, once it's in the world.
    /// </summary>
    internal GridSquare Square
    {
        get => field ?? throw new InvalidOperationException("It isn't in the world yet.");
        private set;
    }

    /// <summary>
    /// Where it is in its square, from the square's top left corner.
    /// </summary>
    internal Vector2 PositionInSquare { get; private set; }

    /// <summary>
    /// Says which square it's in. Only for <see cref="WorldGrid"/>.
    /// </summary>
    internal void PlaceIn(GridSquare square) => (Square, PositionInSquare) = (square, Position - square.Corner);

    public float Radius { get; private set; } = radius;

    public float Area => Circle.Area(Radius);

    /// <summary>
    /// The hue it is while it's fresh: see <see cref="WorldRules.PlantHue"/>.
    /// </summary>
    public float Hue => this.world.Rules.PlantHue;

    /// <summary>
    /// How fresh it is, from 1 while it's alive down to 0 as it dies. What it's worth to eat, how
    /// green it looks and how strongly eyes see it all go with this.
    /// </summary>
    public float Freshness { get; private set; } = 1;

    float IThing.Saturation => Freshness;

    /// <summary>
    /// How big it could be before it touched any other plant, as far as that matters for how much it could grow this step. Only for working that out.
    /// </summary>
    internal float Room { get; set; }

    /// <summary>
    /// Whether it is still growing. Once it stops it never starts again: it starts dying instead.
    /// </summary>
    public bool IsGrowing { get; private set; } = true;

    public bool IsDying => !IsGrowing;

    /// <summary>
    /// Its area, discounted by how far it has died: what it counts for as food.
    /// </summary>
    public float FreshArea => Area * Freshness;

    /// <summary>
    /// How big it was when it last grew, to tell whether it is being eaten faster than it grows.
    /// </summary>
    internal float AreaAfterGrowing { get; private set; } = Circle.Area(radius);

    /// <summary>
    /// Puts back how it was when it was saved.
    /// </summary>
    internal void Restore(float freshness, bool isGrowing, float areaAfterGrowing)
        => (Freshness, IsGrowing, AreaAfterGrowing) = (freshness, isGrowing, areaAfterGrowing);

    /// <summary>
    /// How big it would be after growing for <paramref name="seconds"/> with room to.
    /// </summary>
    public float RadiusAfterGrowing(float seconds) => float.Sqrt((Area + (this.world.Rules.PlantGrowthPerSecond * seconds)) / float.Pi);

    /// <summary>
    /// Grows by <see cref="WorldRules.PlantGrowthPerSecond"/> of area for every second, but never
    /// past <paramref name="room"/>, the radius at which it would touch its nearest neighbour.
    /// </summary>
    /// <remarks>
    /// Stops growing for good when it reaches a neighbour, or when it's being eaten faster than it
    /// grows: when even after this growth it would be smaller than it was after the last.
    /// </remarks>
    /// <returns>How much area it gained.</returns>
    public float Grow(float seconds, float room)
    {
        if (!IsGrowing) return 0;

        var before = Area;
        var grownArea = before + (this.world.Rules.PlantGrowthPerSecond * seconds);
        if (grownArea < AreaAfterGrowing || Radius >= room)
        {
            StopGrowing();
            return 0;
        }

        var grown = RadiusAfterGrowing(seconds);
        if (grown >= room)
        {
            grown = room;
            StopGrowing();
        }

        Radius = grown;
        AreaAfterGrowing = Area;

        return Area - before;
    }

    /// <summary>
    /// Stops it growing for good, which starts it dying.
    /// </summary>
    public void StopGrowing() => IsGrowing = false;

    /// <summary>
    /// Dies a little more, for <paramref name="seconds"/>, if it is dying.
    /// </summary>
    /// <returns>How much freshness it lost.</returns>
    public float Wither(float seconds)
    {
        if (IsGrowing) return 0;

        var before = Freshness;
        Freshness = float.Max(0, Freshness - (seconds / this.world.Rules.PlantDyingTime));

        return before - Freshness;
    }

    /// <summary>
    /// Takes up to <paramref name="area"/> off the plant, returning how much it actually gave.
    /// </summary>
    public float Shrink(float area)
    {
        var taken = float.Min(area, Area);
        Radius = float.Sqrt((Area - taken) / float.Pi);
        return taken;
    }

    /// <summary>
    /// Whether there's nothing left of it worth keeping in the world: eaten down to almost nothing,
    /// or dead.
    /// </summary>
    public bool IsGone => Radius < this.world.Rules.SeedlingRadius / 2 || Freshness <= 0;
}
