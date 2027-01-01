using Sab39.Sabpoles.Evolution.Vision;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Claws;

/// <summary>
/// How much harm claws do, what they cost, and what new ones are like.
/// </summary>
[Settings]
public sealed class ClawSettings
{
    /// <summary>
    /// How much health a second a claw of strength 1 held still at full reach would take from a sabpole that was all inside it, where 1 is all there is. It takes
    /// proportionally less from one that's only partly inside.
    /// </summary>
    [Rule("Claws")]
    public float ClawDamage { get; set; } = 80;

    /// <summary>
    /// How much faster than evenly the harm a claw does goes up with how far it's extended: it goes by that to the power of this, on top of reaching less far. At 2, half extended does a quarter as much.
    /// </summary>
    [Rule("Claws", Min = 1, Max = 10)]
    public float ClawExtensionExponent { get; set; } = 2;

    /// <summary>
    /// How much more harm extending a claw all the way does, as how many seconds of holding it still that's worth. Withdrawing one takes away as much as extending it adds, but it never does less than none.
    /// </summary>
    [Rule("Claws")]
    public float ClawLungeTime { get; set; } = 1;

    /// <summary>
    /// How old a sabpole has to be for claws to hurt it, in seconds, or for its own to hurt anybody else.
    /// </summary>
    /// <remarks>
    /// Since it's born touching its mother.
    /// </remarks>
    [Rule("Claws")]
    public float ClawlessTime { get; set; } = 1;

    /// <summary>
    /// How much a small claw that's fully extended adds to the cost of staying alive, for each of how strong it is and how far it reaches, as a fraction of what only being alive costs.
    /// </summary>
    /// <remarks>
    /// A new one that's half extended, as it is when nothing's telling it otherwise, costs a typical herbivore about a fifteenth of everything it spends.
    /// </remarks>
    [Rule("Energy and aging")]
    public float ClawUpkeep { get; set; } = 0.6f;

    /// <summary>
    /// How much of <see cref="ClawUpkeep"/> it costs with the claw fully withdrawn, as a fraction.
    /// </summary>
    [Rule("Energy and aging", Max = 1)]
    public float WithdrawnClawUpkeep { get; set; } = 0.25f;

    /// <summary>
    /// How much energy extending or withdrawing a claw all the way over a second costs, per unit of body area, for how strong it is. It goes by the square of how fast it moves, so doing that twice as fast costs twice as much altogether.
    /// </summary>
    [Rule("Energy and aging")]
    public float ClawSpeedCostPerArea { get; set; } = 0.0015f;

    /// <summary>
    /// How much energy it costs to take all the health from somebody, per unit of their body area.
    /// </summary>
    /// <remarks>
    /// Little compared with what eating them gives, but it's all loss for one that can't.
    /// </remarks>
    [Rule("Energy and aging")]
    public float ClawHarmCostPerArea { get; set; } = 0.05f;

    /// <summary>
    /// About how strong a claw has to be for having and moving it to get a lot dearer, in the same way as <see cref="Brains.BrainSettings.SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepClawStrength { get; set; } = 1;

    /// <summary>
    /// About how far a claw has to reach for having it to get a lot dearer, in the same way.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepClawReach { get; set; } = 1;

    /// <summary>
    /// How much rarer another claw is for each one a child has already, in the same way as <see cref="VisionSettings.EyeRarityExponent"/>.
    /// </summary>
    [Rule("Claws")]
    public float ClawRarityExponent { get; set; } = 1;

    /// <summary>
    /// How closely newly evolved claws keep to being <see cref="GainClawMutation.LikeliestAngle"/> degrees either side of straight ahead, in the same way as <see cref="VisionSettings.NewEyeFocus"/>.
    /// </summary>
    [Rule("Claws")]
    public float NewClawFocus { get; set; } = 3;

    /// <summary>
    /// The <see cref="ClawOrgan.Reach"/> of a newly evolved claw.
    /// </summary>
    [Rule("Claws")]
    public float NewClawReach { get; set; } = 0.3f;

    /// <summary>
    /// The <see cref="ClawOrgan.Strength"/> of a newly evolved claw.
    /// </summary>
    [Rule("Claws")]
    public float NewClawStrength { get; set; } = 0.3f;
}