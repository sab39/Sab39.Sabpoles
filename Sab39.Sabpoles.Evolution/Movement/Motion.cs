using System.Numerics;

using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// How a sabpole is moving in one tick, for its organs to change.
/// </summary>
public sealed class Motion
{
    /// <summary>
    /// How long the tick is.
    /// </summary>
    public float Seconds { get; private set; }

    /// <summary>
    /// Which way it's facing, as a unit vector.
    /// </summary>
    /// <remarks>
    /// Only worked out if something wants it and it's turned since the last time, since many never do either.
    /// </remarks>
    public Vector2 Facing
    {
        get
        {
            if (this.facingFor != this.rotation) (this.facingFor, field) = (this.rotation, Sabpole.GetHeading(this.rotation));
            return field;
        }
    }

    private float rotation;
    private float facingFor = float.NaN;

    /// <summary>
    /// How fast the current would carry it along by itself.
    /// </summary>
    public Vector2 Drift { get; private set; }

    /// <summary>
    /// How hard everything together is pushing it along, in world units per second squared.
    /// </summary>
    public Vector2 Acceleration { get; set; }

    /// <summary>
    /// How it's moving over the ground, once it's been pushed and dragged.
    /// </summary>
    public Vector2 Velocity { get; set; }

    /// <summary>
    /// How hard everything together is turning it, in radians per second squared: positive is clockwise on screen.
    /// </summary>
    public float AngularAcceleration { get; set; }

    internal void Start(float seconds, float rotation, Vector2 drift)
        => (Seconds, this.rotation, Drift, Acceleration, AngularAcceleration) = (seconds, rotation, drift, Vector2.Zero, 0);
}

/// <summary>
/// An organ that has something to do with how its sabpole moves.
/// </summary>
/// <remarks>
/// All of a sabpole's organs do each of these before any does the next.
/// </remarks>
public interface IMovingOrgan : IOrgan
{
    /// <summary>
    /// Pushes it along, by adding to <see cref="Motion.Acceleration"/>.
    /// </summary>
    void Push(Sabpole sabpole, Motion motion) { }

    /// <summary>
    /// Slows it over the ground, by changing <see cref="Motion.Velocity"/>.
    /// </summary>
    void Brake(Sabpole sabpole, Motion motion) { }

    /// <summary>
    /// Turns it, by adding to <see cref="Motion.AngularAcceleration"/>. <see cref="Motion.Velocity"/> is what it's ended up as.
    /// </summary>
    void Steer(Sabpole sabpole, Motion motion) { }
}

/// <summary>
/// An organ that's some use for holding still. <see cref="ThrustEffector"/> decides how much of that each does.
/// </summary>
public interface IBrakingOrgan : IOrgan
{
    BrakingPower GetBrakingPower(World world);
}

/// <summary>
/// How much use an organ is for holding still.
/// </summary>
/// <param name="Strength">The hardest it can push, in world units per second squared.</param>
/// <param name="Cost">What it costs, as a multiple of what the same push from fins of the usual size would in swimming, as hard as they can. The cheapest does as much as it can first.</param>
/// <param name="CostFactor">How many times dearer than that it is for how big it is, which makes no difference to which goes first.</param>
public readonly record struct BrakingPower(float Strength, float Cost, float CostFactor);
