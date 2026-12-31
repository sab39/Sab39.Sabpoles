using System.Numerics;

using Sab39.Core.Components;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Food: a disc that grows until it can't, then slowly dies, and shrinks as it is eaten. One that gets big enough has a trunk, which it grows back from.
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

    // Its trunk.

    /// <summary>
    /// How far its trunk reaches, or 0 if it hasn't got one. It never shrinks.
    /// </summary>
    public float TrunkRadius { get; private set; }

    public bool HasTrunk => TrunkRadius > 0;

    /// <summary>
    /// How long there's been nothing of it but its trunk, in seconds, or null if there's more to it than that.
    /// </summary>
    internal float? BareFor { get; private set; }

    /// <summary>
    /// Whether there's nothing of it but its trunk, which can't be eaten.
    /// </summary>
    public bool IsBare => BareFor is not null;

    /// <summary>
    /// How far it reaches, trunk included: the ground it keeps for itself, and shelters.
    /// </summary>
    public float Extent => float.Max(Radius, TrunkRadius);

    /// <summary>
    /// Leaves nothing of it but its trunk.
    /// </summary>
    internal void DieBack() => (Radius, Freshness, IsGrowing, AreaAfterGrowing, BareFor, Starvation) = (0, 0, false, 0, 0, 0);

    /// <summary>
    /// How long a bare trunk has been starving, in seconds, each counting for more or less the barer the ground is: see <see cref="WorldRules.TrunkStarvingSpeed"/>.
    /// </summary>
    internal float Starvation { get; private set; }

    /// <summary>
    /// Passes the time for a bare trunk.
    /// </summary>
    /// <param name="seconds">How long.</param>
    /// <param name="nourishment">How much nourishment there is where it is.</param>
    internal void Wait(float seconds, float nourishment)
    {
        BareFor += seconds;
        if (!IsReadyToRegrow) return;

        var (rules, needed) = (this.world.Rules, this.world.Rules.RegrowthNourishment);
        if (nourishment < needed) Starvation += seconds * rules.TrunkStarvingSpeed * (1 - (nourishment / needed));
    }

    /// <summary>
    /// Whether a bare trunk has waited out <see cref="WorldRules.RegrowthCooldown"/>.
    /// </summary>
    internal bool IsReadyToRegrow => BareFor >= this.world.Rules.RegrowthCooldown;

    /// <summary>
    /// Whether a bare trunk has starved for so long that it's dead.
    /// </summary>
    internal bool HasTrunkStarved => Starvation >= this.world.Rules.TrunkStarvingTime;

    /// <summary>
    /// Grows back from a bare trunk, fresh and this big to start with.
    /// </summary>
    internal void Regrow(float radius) => (Radius, Freshness, IsGrowing, AreaAfterGrowing, BareFor, Starvation) = (radius, 1, true, Circle.Area(radius), null, 0);

    /// <summary>
    /// The hue it is while it's fresh: see <see cref="WorldRules.PlantHue"/>.
    /// </summary>
    public float Hue => this.world.Rules.PlantHue;

    /// <summary>
    /// How fresh it is, from 1 while it's alive down to 0 as it dies. What it's worth to eat, how
    /// green it looks and how strongly eyes see it all go with this.
    /// </summary>
    public float Freshness { get; private set; } = 1;

    /// <remarks>
    /// Bare trunks are as strong a colour as a fresh plant.
    /// </remarks>
    float IThing.Saturation => IsBare ? 1 : Freshness;

    /// <summary>
    /// How big it could be before it touched any other plant or its trunk, as far as that matters for how much it could grow this step. Only for working that out.
    /// </summary>
    internal float Room { get; set; }

    /// <summary>
    /// Whether it is still growing. Once it stops it never starts again, except from its trunk: it starts dying instead.
    /// </summary>
    public bool IsGrowing { get; private set; } = true;

    public bool IsDying => !IsGrowing && !IsBare;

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
    internal void Restore(float freshness, bool isGrowing, float areaAfterGrowing, float trunkRadius, float? bareFor, float starvation)
        => (Freshness, IsGrowing, AreaAfterGrowing, TrunkRadius, BareFor, Starvation) = (freshness, isGrowing, areaAfterGrowing, trunkRadius, bareFor, starvation);

    /// <summary>
    /// Whether it's as big as it's ever been, and big enough for a trunk, so that it grows as the rest does.
    /// </summary>
    internal bool IsGrowingTrunk => Radius >= this.world.Rules.TrunkFormingRadius && Radius * this.world.Rules.TrunkRadiusFraction >= TrunkRadius;

    /// <summary>
    /// How much area it gains a second: more until it's as big as it takes to have a trunk the size of its own, if it has any.
    /// </summary>
    private float growthPerSecond => this.world.Rules.PlantGrowthPerSecond * (Radius * this.world.Rules.TrunkRadiusFraction < TrunkRadius ? this.world.Rules.RegrowthSpeed : 1);

    /// <summary>
    /// How big it would be after growing for <paramref name="seconds"/> with room to.
    /// </summary>
    public float RadiusAfterGrowing(float seconds) => float.Sqrt((Area + (growthPerSecond * seconds)) / float.Pi);

    /// <summary>
    /// Grows by <see cref="WorldRules.PlantGrowthPerSecond"/> of area for every second, but never
    /// past <paramref name="room"/>, the radius at which it would touch its nearest neighbour. If it's big enough by then, its trunk grows with it.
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
        var grownArea = before + (growthPerSecond * seconds);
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
        if (Radius >= this.world.Rules.TrunkFormingRadius) TrunkRadius = float.Max(TrunkRadius, Radius * this.world.Rules.TrunkRadiusFraction);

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
    /// or dead. Any trunk it has isn't gone with it: see <see cref="WorldGrid.ClearAway"/>.
    /// </summary>
    public bool IsGone => !IsBare && (Radius < this.world.Rules.SeedlingRadius / 2 || Freshness <= 0);
}
