using Sab39.Sabpoles.Evolution.Organs;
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
    /// How fast a sabpole has to be turning to sense it as as fast as can be, in radians per second. See <see cref="TurningSpeedReceptor"/>.
    /// </summary>
    [Rule("Brains and learning", Min = 0.001f)]
    public float NoticeableTurnSpeed { get; set; } = 3;

    /// <summary>
    /// How much energy swimming at full thrust costs, per unit of body area per second, with fins of the usual strength. Less thrust
    /// costs less: see <see cref="EffortCostExponent"/>.
    /// </summary>
    [Rule("Energy and aging")]
    public float SwimmingCostPerArea { get; set; } = 0.005f;

    /// <summary>
    /// How much energy turning costs, per unit of body area per second, when pushing at
    /// <see cref="MaxTurnAcceleration"/> with a tail of the usual length. Pushing less hard costs less: see <see cref="EffortCostExponent"/>.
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
    /// How much faster than evenly what fins and tails cost goes up with how big they are: it goes by their size to the power of this, on top of what
    /// <see cref="SteepMuscles"/> and <see cref="SteepTail"/> do. At 1, half the size costs half as much, and at 2, a quarter. It makes no difference to those of the usual size, 1.
    /// </summary>
    /// <remarks>
    /// So the smallest cost next to nothing, and can catch on before they're much use.
    /// </remarks>
    [Rule("Energy and aging", Min = 1, Max = 5)]
    public float SizeCostExponent { get; set; } = 2;

    /// <summary>
    /// How much faster than evenly what swimming, turning and holding still cost goes up with how hard a sabpole does them, in the same way. It makes no difference to doing
    /// them as hard as it can.
    /// </summary>
    [Rule("Energy and aging", Min = 1, Max = 5)]
    public float EffortCostExponent { get; set; } = 2;

    /// <summary>
    /// How many times as much something costs for being this big, or done this hard, as it would at 1.
    /// </summary>
    internal static float Raise(float amount, float exponent) => exponent == 2 ? amount * amount : exponent == 1 ? amount : float.Pow(amount, exponent);

    /// <summary>
    /// How much using fins or a tail of this size as hard as can be costs, where 1 is what the usual size would if it weren't for getting steeper.
    /// </summary>
    internal float GetSizeCost(float size, float steepAt) => SuperLinear.PerUse(size, steepAt) * Raise(size, SizeCostExponent);

    /// <summary>
    /// How much of a part fins or a tail of this size count as for pregnancy and birth: less if they're smaller than usual, but never more than one.
    /// </summary>
    internal float GetSizeComplexity(float size) => float.Min(1, Raise(size, SizeCostExponent));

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
