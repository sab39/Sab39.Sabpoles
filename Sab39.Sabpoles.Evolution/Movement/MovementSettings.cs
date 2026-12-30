using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// How sabpoles swim, stop and turn, and what that costs them.
/// </summary>
[Settings]
public sealed class MovementSettings
{
    /// <summary>
    /// How fast founders and newborns start out moving, in world units per second.
    /// </summary>
    /// <remarks>
    /// Slow, so that a sabpole tends to stay in one area, which gives populations in different
    /// places the chance to drift apart.
    /// </remarks>
    [Rule("Swimming")]
    public float StartingSwimSpeed { get; set; } = 5;

    /// <summary>
    /// How hard full thrust accelerates a sabpole forward, in world units per second squared,
    /// whatever its size.
    /// </summary>
    [Rule("Swimming", Min = 0.001f)]
    public float MaxSwimAcceleration { get; set; } = 30;

    /// <summary>
    /// How hard fins can slow a sabpole to a stop, in world units per second squared, per unit of
    /// <see cref="FinsOrgan.Strength"/>. The tail does as much of it as it can first.
    /// </summary>
    [Rule("Swimming")]
    public float FinStopping { get; set; } = 7.5f;

    /// <summary>
    /// How hard a tail can slow a sabpole to a stop, in world units per second squared, per unit of
    /// <see cref="TailOrgan.Length"/>, as well as whatever its fins can do.
    /// </summary>
    /// <remarks>
    /// So the shortest a tail can be does as much as the smallest fins can.
    /// </remarks>
    [Rule("Swimming")]
    public float TailStopping { get; set; } = 1.25f;

    /// <summary>
    /// How fast a full turn output asks a sabpole to turn, in radians per second. The turn output
    /// sets the turning speed it aims for, not how hard it pushes.
    /// </summary>
    [Rule("Swimming")]
    public float MaxTurnSpeed { get; set; } = 3;

    /// <summary>
    /// How quickly a sabpole closes the gap between how fast it is turning and how fast it wants
    /// to, in seconds: it pushes as if to get there in this long, as far as its tail allows.
    /// </summary>
    [Rule("Swimming", Min = 0.001f)]
    public float TurnResponseTime { get; set; } = 0.1f;

    /// <summary>
    /// The hardest a sabpole can push its turning, in radians per second squared, per unit of
    /// <see cref="TailOrgan.Length"/>.
    /// </summary>
    [Rule("Swimming", Min = 0.001f)]
    public float MaxTurnAcceleration { get; set; } = 10;

    /// <summary>
    /// How strongly the tail's drag turns a sabpole to face the way it is moving, in radians per
    /// second squared per unit of sideways speed, per unit of <see cref="TailOrgan.Length"/>.
    /// </summary>
    /// <remarks>
    /// Sideways speed being speed times the sine of the angle between facing and moving, so a
    /// sabpole knocked side-on at full speed swings round hard, and one barely drifting barely
    /// turns.
    /// </remarks>
    [Rule("Swimming")]
    public float TailStabilityPerLength { get; set; } = 0.5f;

    /// <summary>
    /// How fast a sabpole has to be moving over the ground to sense it as 63% of as fast as can be, in world units a second.
    /// See <see cref="SpeedReceptor"/>.
    /// </summary>
    [Rule("Brains and learning", Min = 0.001f)]
    public float NoticeableSpeed { get; set; } = 10;

    /// <summary>
    /// How much energy swimming at full thrust costs, per unit of body area per second. Less thrust
    /// costs proportionally less.
    /// </summary>
    [Rule("Energy and aging")]
    public float SwimmingCostPerArea { get; set; } = 0.005f;

    /// <summary>
    /// How much energy turning costs, per unit of body area per second, when pushing at
    /// <see cref="MaxTurnAcceleration"/>. Pushing less hard costs proportionally less, so turning
    /// steadily costs only what holding the turn against the water takes.
    /// </summary>
    public float TurnCostPerArea => SwimmingCostPerArea / 8;

    /// <summary>
    /// About how strong muscles have to be for using them to get a lot dearer for how hard they push, in the same way as
    /// <see cref="SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepMuscles { get; set; } = 2;

    /// <summary>
    /// About how long a tail has to be for having it, and using it, to get a lot dearer, in the same way as <see cref="SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepTail { get; set; } = 2;

    /// <summary>
    /// What stopping with the tail costs, as a fraction of what the same push from the fins would. That costs
    /// what it does in swimming.
    /// </summary>
    [Rule("Energy and aging")]
    public float TailStoppingCostFraction { get; set; } = 0.5f;

    /// <summary>
    /// The least that trying to hold still costs, however little there is to stop, as a fraction of what stopping as
    /// hard as it's trying to would.
    /// </summary>
    /// <remarks>
    /// So that it's some effort even in calm water.
    /// </remarks>
    [Rule("Energy and aging", Max = 1)]
    public float LeastStoppingEffort { get; set; } = 0.1f;
}
