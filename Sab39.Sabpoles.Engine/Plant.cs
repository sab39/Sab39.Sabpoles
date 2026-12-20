using Sab39.Core.Components;

using nkast.Aether.Physics2D.Collision.Shapes;
using nkast.Aether.Physics2D.Dynamics;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Food: a disc that grows until it touches another plant or is eaten faster than it grows, never
/// to grow again, and shrinks as it is eaten.
/// </summary>
/// <remarks>
/// Static and a sensor: nothing can push a plant around, and a sabpole swims through one rather
/// than bumping into it, eating as it goes if it wants to.
///
/// Partial because the Accept override is generated. Nothing else is expected in the other part.
/// </remarks>
public sealed partial class Plant : SabpolesObjectBase
{
    public Plant(float radius)
    {
        BodyType = BodyType.Static;
        Radius = radius;
        this.areaAfterGrowing = Area;
    }

    /// <remarks>
    /// Pushed straight through to the fixture while attached. A static body's place in the broad
    /// phase isn't refreshed by stepping the way a moving body's is, so setting the transform again
    /// is what makes the new size count for touching.
    /// </remarks>
    public float Radius
    {
        get;
        private set
        {
            this.SetProperty(ref field, value);
            if (!IsAttached) return;

            Body.FixtureList[0].Shape.Radius = value;
            Body.SetTransform(Body.Position, Body.Rotation);
        }
    }

    public float Area => Growth.Area(Radius);

    public float Energy => WorldRules.PlantEnergyPerArea * Area;

    /// <summary>
    /// Whether it is still growing. Once it stops it never starts again.
    /// </summary>
    public bool IsGrowing { get; private set; } = true;

    /// <summary>
    /// How big it was when it last grew, to tell whether it is being eaten faster than it grows.
    /// </summary>
    private float areaAfterGrowing;

    /// <summary>
    /// Grows by <see cref="WorldRules.PlantGrowthPerSecond"/> of area for every second, but never
    /// past <paramref name="room"/>, the radius at which it would touch its nearest neighbour.
    /// </summary>
    /// <remarks>
    /// Stops growing for good when it reaches a neighbour, or when it's being eaten faster than it
    /// grows: when even after this growth it would be smaller than it was after the last.
    /// </remarks>
    public void Grow(float seconds, float room)
    {
        if (!IsGrowing) return;

        var grownArea = Area + (WorldRules.PlantGrowthPerSecond * seconds);
        if (grownArea < this.areaAfterGrowing || Radius >= room)
        {
            IsGrowing = false;
            return;
        }

        var grown = float.Sqrt(grownArea / float.Pi);
        if (grown >= room)
        {
            grown = room;
            IsGrowing = false;
        }

        Radius = grown;
        this.areaAfterGrowing = Area;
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
    /// Whether there's too little left of it to be worth keeping in the world.
    /// </summary>
    public bool IsEaten => Radius < WorldRules.SeedlingRadius / 2;

    protected override void InitializeBody() => Body.CreateFixture(new CircleShape(Radius, 1)).IsSensor = true;
}
