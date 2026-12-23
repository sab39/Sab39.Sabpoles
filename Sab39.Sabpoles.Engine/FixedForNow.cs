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
    /// How long after deciding whether to mate a sabpole has to wait before it can decide again, in seconds,
    /// whether it tried or not. Longer for fathering if it tried that: see <see cref="FatheringCooldown"/>.
    /// </summary>
    public static float MatingDecisionInterval { get; set; } = 1;

    /// <summary>
    /// How long how a sabpole feels about its last try at mating takes to fade, in seconds: the time constant
    /// of an exponential decay. See <see cref="Brains.Inputs.Mating"/>.
    /// </summary>
    public static float MatingFeelingMemory { get; set; } = 1;

    /// <summary>
    /// How near its adult size a sabpole has to be, as a fraction of it, to count as full grown and
    /// be able to mate.
    /// </summary>
    public static float AdulthoodFraction { get; set; } = 0.95f;


    /// <summary>
    /// How many times a second a brain steps.
    /// </summary>
    public static float BrainStepsPerSecond { get; set; } = 20;

    /// <summary>
    /// How long the average that a neuron going by change compares with takes to catch up, in seconds: the
    /// time constant of an exponential moving average.
    /// </summary>
    public static float ChangeMemory { get; set; } = 2;

    /// <summary>
    /// The standard deviation of the change a mutation makes to each brain weight.
    /// </summary>
    public static float BrainMutationSize { get; set; } = 0.05f;

    /// <summary>
    /// The standard deviation of the change a mutation makes to each connection's plasticity.
    /// </summary>
    public static float PlasticityMutationSize { get; set; } = 0.01f;

    /// <summary>
    /// The standard deviation of the random change learning makes to each weight every brain step.
    /// </summary>
    public static float LearningNoiseSize { get; set; } = 0.01f;

    /// <summary>
    /// How plastic a founder's connection or a newly formed one is, as a fraction of its weight's
    /// size: how far the weight can drift from its birth value before learning that would take it
    /// further away starts being damped. On top of <see cref="DriftDampingFloor"/>.
    /// </summary>
    /// <remarks>
    /// So a weight that starts near zero is likely to stay near zero, and one that starts large has
    /// more room to learn. After that plasticity is inherited: see
    /// <see cref="Brains.ConnectionGene.Plasticity"/>.
    /// </remarks>
    public static float DriftDampingFraction { get; set; } = 0.25f;

    /// <summary>
    /// How plastic even a founder's or a newly formed connection with a weight of zero is.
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
    /// How much energy learning costs, per unit of body area, per unit that it changes a weight by.
    /// Only what learning does counts, not the random changes it learns from.
    /// </summary>
    public static float LearningCostPerArea { get; set; } = 0.005f;

    /// <summary>
    /// Where between a parent's birth weights (0) and the weights it has learned (1) the weights it
    /// passes on to a child fall.
    /// </summary>
    public static float LearnedInheritance { get; set; } = 0.5f;

    /// <summary>
    /// How much energy a sabpole has to spend, per unit of its body area at the time, for aging to
    /// multiply every cost by e and divide every effect by it.
    /// </summary>
    /// <remarks>
    /// Exponential, so it's barely noticeable for a while and then gets steep.
    /// </remarks>
    public static float AgingEnergy { get; set; } = 2.4f;

    /// <summary>
    /// The chance that a child has one of its hidden neurons, picked at random, split in two.
    /// </summary>
    public static float NeuronSplitChance { get; set; } = 0.02f;

    /// <summary>
    /// The chance that a child has one of its eyes, picked at random, split in two.
    /// </summary>
    public static float EyeSplitChance { get; set; } = 0.01f;

    /// <summary>
    /// The chance that a child has one of its eyes' cones, picked at random, split in two.
    /// </summary>
    public static float ConeSplitChance { get; set; } = 0.01f;

    /// <summary>
    /// How much more a child gets, on average, than all of what the more complex of its parents has that the
    /// other doesn't, as a fraction of that: see <see cref="Genome.Cross"/>.
    /// </summary>
    /// <remarks>
    /// Mutation adds a little to that as it is, so at 0 children still tend to be slightly more complex than
    /// either parent. Below 0 slows that down.
    /// </remarks>
    public static float ComplexityGrowth { get; set; }

    /// <summary>
    /// The chance that a child loses any one of its hidden neurons.
    /// </summary>
    /// <remarks>
    /// For each, as <see cref="LossChance"/> is, so losing one is rarer than gaining one until there are about
    /// ten.
    /// </remarks>
    public static float NeuronLossChance { get; set; } = 0.005f;

    /// <summary>
    /// The chance that a child has a new neuron form in the middle of one of its connections, picked
    /// at random.
    /// </summary>
    public static float NeuronFormChance { get; set; } = 0.03f;

    /// <summary>
    /// The chance that a neuron that forms is a multiplying one: see <see cref="Brains.NeuronOperator"/>.
    /// </summary>
    public static float NewNeuronMultiplyChance { get; set; } = 0.25f;

    /// <summary>
    /// The chance that a neuron that forms goes by change.
    /// </summary>
    public static float NewNeuronChangeChance { get; set; } = 0.25f;

    /// <summary>
    /// The chance that a child has a new connection, between two neurons picked at random that didn't
    /// have one.
    /// </summary>
    public static float AddConnectionChance { get; set; } = 0.3f;

    /// <summary>
    /// The standard deviation of a new connection's weight.
    /// </summary>
    public static float NewConnectionWeightSize { get; set; } = 0.1f;

    /// <summary>
    /// The chance that a child loses any one of its connections weaker than <see cref="DroppableWeight"/>. It
    /// only ever loses one, but the more it has the likelier that is.
    /// </summary>
    public static float DropConnectionChance { get; set; } = 0.05f;

    /// <summary>
    /// How close to zero a weight has to be for a mutation to be able to drop the connection.
    /// </summary>
    public static float DroppableWeight { get; set; } = 0.05f;

    /// <summary>
    /// The chance that a child without muscles gains some, and the same again for a tail, for a new eye,
    /// and for rods or a cone in one of the eyes it has.
    /// </summary>
    public static float GainChance { get; set; } = 0.04f;

    /// <summary>
    /// The chance that a child loses its muscles altogether, and the same again for its tail, for any one of
    /// its eyes, and for any one eye's rods or any one cone. It only ever loses one of each of those, but the
    /// more it has the likelier that is.
    /// </summary>
    /// <remarks>
    /// Less than <see cref="GainChance"/>, as losing anything should be while there isn't much of it: what
    /// isn't worth having can always be lost by those with it dying off, but gaining it takes a mutation.
    /// </remarks>
    public static float LossChance { get; set; } = 0.01f;

    /// <summary>
    /// The chance that what a new eye starts with, or an eye gains, is rods rather than a cone.
    /// </summary>
    public static float NewSensorRodsChance { get; set; } = 1f / 3;

    /// <summary>
    /// How strong newly evolved rods or a newly evolved cone are.
    /// </summary>
    /// <remarks>
    /// As strong as the classic founders', since it's their connection to the brain that starts weak.
    /// </remarks>
    public static float NewSensorStrength { get; set; } = 1;

    /// <summary>
    /// How closely newly evolved cones keep to being near the plants' green and absolute, or near the
    /// sabpole's own hue and relative.
    /// </summary>
    /// <remarks>
    /// How far off each is, out of the furthest it could be, is a number picked evenly from 0 to 1 to the
    /// power of this. So at 1 it could as easily be anything, and the higher the closer.
    /// </remarks>
    public static float NewConeFocus { get; set; } = 4;

    /// <summary>
    /// The <see cref="ConeGenes.HueWidth"/> of a newly evolved cone.
    /// </summary>
    public static float NewConeHueWidth { get; set; } = 40;

    /// <summary>
    /// How closely newly evolved eyes keep to looking straight ahead.
    /// </summary>
    /// <remarks>
    /// As <see cref="NewConeFocus"/> is for hues. At 3, half are within 23 degrees of straight ahead and
    /// about a fifth look more backwards than forwards.
    /// </remarks>
    public static float NewEyeFocus { get; set; } = 3;

    /// <summary>
    /// The <see cref="EyeGenes.FieldOfView"/> of a newly evolved eye.
    /// </summary>
    public static float NewEyeFieldOfView { get; set; } = 90;

    /// <summary>
    /// The <see cref="EyeGenes.Range"/> of a newly evolved eye.
    /// </summary>
    public static float NewEyeRange { get; set; } = 40;

    /// <summary>
    /// Every dimorphism gene of a newly evolved eye or cone.
    /// </summary>
    public static float NewDimorphism { get; set; } = 0.5f;

    /// <summary>
    /// How much a connection, eye or cone that only one of two sabpoles has counts towards the
    /// genetic distance between them, before what its strength counts for.
    /// </summary>
    public static float StructuralDifference { get; set; } = 0.1f;
}
