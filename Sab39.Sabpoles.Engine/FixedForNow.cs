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
    /// away starts being damped, as a fraction of the birth value's size. On top of
    /// <see cref="DriftDampingFloor"/>.
    /// </summary>
    /// <remarks>
    /// So a weight born near zero is likely to stay near zero, and one born large has more room to
    /// learn.
    /// </remarks>
    public const float DriftDampingFraction = 0.25f;

    /// <summary>
    /// How far even a weight born at zero can drift before learning starts being damped.
    /// </summary>
    public const float DriftDampingFloor = 0.05f;

    /// <summary>
    /// How steeply learning that takes a weight further away is damped past where damping starts:
    /// the change is scaled by e to the minus this times how far past it the weight already is, as
    /// a multiple of how far that start is from the birth value.
    /// </summary>
    /// <remarks>
    /// Relative to the start, like the start itself, so every weight is held as tightly for its
    /// own size.
    /// </remarks>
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
    /// How long aging takes to multiply every cost by e and divide every effect by it, in seconds.
    /// </summary>
    /// <remarks>
    /// Exponential, so it's barely noticeable for a while and then gets steep.
    /// </remarks>
    public const float AgingTimescale = 300;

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
