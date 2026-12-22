namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Values that are fixed for now but might become genes later.
/// </summary>
/// <remarks>
/// Its only job is to hold those values, so turning one into a gene starts with finding it here.
/// The planning doc's "Fixed now, maybe a gene later" list is the same list.
///
/// Settable, as <see cref="WorldRules"/> are and for the same reason.
/// </remarks>
public static class FixedForNow
{
    /// <summary>
    /// How long after trying to father a sabpole has to wait before it can try to father again, in
    /// seconds.
    /// </summary>
    public static float FatheringCooldown { get; set; } = 5;

    /// <summary>
    /// How long after giving birth a sabpole has to wait before it can try to mate again in either
    /// role, in seconds.
    /// </summary>
    public static float CooldownAfterBirth { get; set; } = 15;

    /// <summary>
    /// How long after trying to mother without conceiving a sabpole has to wait before it can try to
    /// mother again, in seconds.
    /// </summary>
    public static float FailedMotheringCooldown { get; set; } = 1;

    /// <summary>
    /// How near its adult size a sabpole has to be, as a fraction of it, to count as full grown and
    /// be able to mate.
    /// </summary>
    public static float AdulthoodFraction { get; set; } = 0.95f;

    /// <summary>
    /// How fast a fetus grows, as a fraction of how fast it would grow along its own growth curve
    /// once born. Slower makes pregnancies longer, for the same size of newborn.
    /// </summary>
    public static float FetusGrowthFraction { get; set; } = 0.28f;

    /// <summary>
    /// How many times a second a brain steps.
    /// </summary>
    public static float BrainStepsPerSecond { get; set; } = 20;

    /// <summary>
    /// The standard deviation of the change a mutation makes to each brain bias and weight.
    /// </summary>
    public static float BrainMutationSize { get; set; } = 0.05f;

    /// <summary>
    /// The standard deviation of the random change learning makes to each weight every brain step.
    /// </summary>
    public static float LearningNoiseSize { get; set; } = 0.01f;

    /// <summary>
    /// How far a weight can drift from its birth value before learning that would take it further
    /// away starts being damped, as a fraction of the birth value's size. On top of
    /// <see cref="DriftDampingFloor"/>.
    /// </summary>
    /// <remarks>
    /// So a weight born near zero is likely to stay near zero, and one born large has more room to
    /// learn.
    /// </remarks>
    public static float DriftDampingFraction { get; set; } = 0.25f;

    /// <summary>
    /// How far even a weight born at zero can drift before learning starts being damped.
    /// </summary>
    public static float DriftDampingFloor { get; set; } = 0.05f;

    /// <summary>
    /// How steeply learning that takes a weight further away is damped past where damping starts:
    /// the change is scaled by e to the minus this times how far past it the weight already is, as
    /// a multiple of how far that start is from the birth value.
    /// </summary>
    /// <remarks>
    /// Relative to the start, like the start itself, so every weight is held as tightly for its
    /// own size.
    /// </remarks>
    public static float DriftDampingSteepness { get; set; } = 4;

    /// <summary>
    /// How long the running average of satisfaction takes to catch up with a change, in seconds:
    /// the time constant of an exponential moving average.
    /// </summary>
    public static float SatisfactionMemory { get; set; } = 10;

    /// <summary>
    /// How much energy learning costs per unit of raw satisfaction away from neutral, per unit of
    /// body area per second.
    /// </summary>
    /// <remarks>
    /// At full satisfaction or dissatisfaction, as much again as staying alive costs.
    /// </remarks>
    public static float LearningCostPerArea => WorldRules.MetabolismPerArea;

    /// <summary>
    /// Where between a parent's birth weights (0) and the weights it has learned (1) the weights it
    /// passes on to a child fall.
    /// </summary>
    public static float LearnedInheritance { get; set; } = 0.5f;

    /// <summary>
    /// How long aging takes to multiply every cost by e and divide every effect by it, in seconds.
    /// </summary>
    /// <remarks>
    /// Exponential, so it's barely noticeable for a while and then gets steep.
    /// </remarks>
    public static float AgingTimescale { get; set; } = 125;

    /// <summary>
    /// The chance that a child has one of its hidden nodes, picked at random, split in two.
    /// </summary>
    public static float NeuronSplitChance { get; set; } = 0.02f;

    /// <summary>
    /// The chance that a child has one of its eyes, picked at random, split in two.
    /// </summary>
    public static float EyeSplitChance { get; set; } = 0.01f;

    /// <summary>
    /// The chance that a child keeps a split that only one of its parents has, rather than having
    /// the two halves merged back into one.
    /// </summary>
    public static float OneSidedSplitKeptChance { get; set; } = 0.5f;
}
