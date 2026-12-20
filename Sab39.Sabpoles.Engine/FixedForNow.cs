namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Values that are fixed for now but might become genes later.
/// </summary>
/// <remarks>
/// Its only job is to hold those values, so turning one into a gene starts with finding it here.
/// The planning doc's "Fixed now, maybe a gene later" list is the same list.
/// </remarks>
public static class FixedForNow
{
    /// <summary>
    /// How long after trying to mate a sabpole has to wait before it can try again, in seconds.
    /// </summary>
    public const float MatingCooldown = 5;

    /// <summary>
    /// How many times a second a brain steps.
    /// </summary>
    public const float BrainStepsPerSecond = 20;

    /// <summary>
    /// The standard deviation of the change a mutation makes to each brain bias and weight.
    /// </summary>
    public const float BrainMutationSize = 0.05f;

    /// <summary>
    /// The standard deviation of the random change learning makes to each weight every brain step.
    /// </summary>
    public const float LearningNoiseSize = 0.01f;

    /// <summary>
    /// How far a weight can drift from its birth value before learning that would take it further
    /// away starts being damped.
    /// </summary>
    public const float DriftDampingStart = 0.25f;

    /// <summary>
    /// How steeply learning that takes a weight further away is damped past
    /// <see cref="DriftDampingStart"/>: the change is scaled by e to the minus this times how far
    /// past it the weight already is.
    /// </summary>
    public const float DriftDampingSteepness = 4;

    /// <summary>
    /// How long the running average of satisfaction takes to catch up with a change, in seconds:
    /// the time constant of an exponential moving average.
    /// </summary>
    public const float SatisfactionMemory = 10;

    /// <summary>
    /// How much energy learning costs per unit of raw satisfaction away from neutral, per unit of
    /// body area per second.
    /// </summary>
    /// <remarks>
    /// At full satisfaction or dissatisfaction, as much again as staying alive costs.
    /// </remarks>
    public const float LearningCostPerArea = WorldRules.MetabolismPerArea;

    /// <summary>
    /// Where between a parent's birth weights (0) and the weights it has learned (1) the weights it
    /// passes on to a child fall.
    /// </summary>
    public const float LearnedInheritance = 0.5f;

    /// <summary>
    /// How strongly the tail's drag turns a sabpole to face the way it is moving, in radians per
    /// second squared per unit of sideways speed.
    /// </summary>
    /// <remarks>
    /// Sideways speed being speed times the sine of the angle between facing and moving, so a
    /// sabpole knocked side-on at full speed swings round hard, and one barely drifting barely
    /// turns. As a gene, it would be tail length.
    /// </remarks>
    public const float TailStability = 0.5f;

    /// <summary>
    /// How wide each eye's field of view is, in radians.
    /// </summary>
    public const float EyeFieldOfView = float.Pi / 2;

    /// <summary>
    /// How far each eye's field of view is turned off straight ahead, to its own side, in radians.
    /// </summary>
    /// <remarks>
    /// A quarter of the field of view, so the two fields overlap by half of each.
    /// </remarks>
    public const float EyeAngle = EyeFieldOfView / 4;

    /// <summary>
    /// How far a sabpole can see, centre to centre, in world units.
    /// </summary>
    public const float SightRange = 40;
}
