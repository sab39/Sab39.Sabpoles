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
public sealed class FixedForNow
{
    /// <summary>
    /// How long after trying to father a sabpole has to wait before it can try to father again, in
    /// seconds.
    /// </summary>
    [Rule("Mating")]
    public float FatheringCooldown { get; set; } = 5;

    /// <summary>
    /// How long after giving birth a sabpole has to wait before it can try to mate again in either
    /// role, in seconds.
    /// </summary>
    [Rule("Mating")]
    public float CooldownAfterBirth { get; set; } = 15;

    /// <summary>
    /// How long after deciding whether to mate a sabpole has to wait before it can decide again, in seconds,
    /// whether it tried or not. Longer for fathering if it tried that: see <see cref="FatheringCooldown"/>.
    /// </summary>
    [Rule("Mating")]
    public float MatingDecisionInterval { get; set; } = 1;

    /// <summary>
    /// How long how a sabpole feels about its last try at mating takes to fade, in seconds: the time constant
    /// of an exponential decay. See <see cref="Evolution.Reproduction.MatingReceptor"/>.
    /// </summary>
    [Rule("Mating", Min = 0.001f)]
    public float MatingFeelingMemory { get; set; } = 1;

    /// <summary>
    /// How near its adult size a sabpole has to be, as a fraction of it, to count as full grown and
    /// be able to mate.
    /// </summary>
    [Rule("Mating", Max = 0.99f)]
    public float AdulthoodFraction { get; set; } = 0.95f;


    /// <summary>
    /// How many times a second a brain steps.
    /// </summary>
    [Rule("Brains and learning", Min = 1, Max = 250)]
    public float BrainStepsPerSecond { get; set; } = 20;

    /// <summary>
    /// How long the average that a neuron going by change compares with takes to catch up, in seconds: the
    /// time constant of an exponential moving average.
    /// </summary>
    [Rule("Brains and learning", Min = 0.001f)]
    public float ChangeMemory { get; set; } = 2;

    /// <summary>
    /// The standard deviation of the change a mutation makes to each brain weight.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float BrainMutationSize { get; set; } = 0.05f;

    /// <summary>
    /// The standard deviation of the change a mutation makes to each connection's plasticity.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float PlasticityMutationSize { get; set; } = 0.01f;

    /// <summary>
    /// The standard deviation of the random nudge each weight gets every brain step, for learning to try out. Each fades
    /// away over <see cref="NudgeMemory"/>, except for what learning keeps.
    /// </summary>
    [Rule("Brains and learning")]
    public float LearningNoiseSize { get; set; } = 0.01f;

    /// <summary>
    /// How long a random nudge to a weight takes to fade, in seconds: the time constant of an exponential decay. Also how
    /// far back learning gives credit, since what it learns from is whatever hasn't faded yet.
    /// </summary>
    [Rule("Brains and learning", Min = 0.001f)]
    public float NudgeMemory { get; set; } = 1;

    /// <summary>
    /// How much of each random nudge to a weight stays for good, whether or not it did any good, as a fraction. This is
    /// what makes weights drift at random.
    /// </summary>
    [Rule("Brains and learning", Max = 1)]
    public float KeptNudgeFraction { get; set; } = 0.1f;

    /// <summary>
    /// How strongly sabpoles learn: how many times over a random nudge to a weight is kept if it feels as good as can be, or
    /// reversed if it feels as bad. Learning doesn't cost anything.
    /// </summary>
    [Rule("Brains and learning")]
    public float LearningStrength { get; set; } = 5;

    /// <summary>
    /// How plastic a founder's connection or a newly formed one is, as a fraction of its weight's
    /// size: how far the weight can drift from its birth value before learning that would take it
    /// further away starts being damped. On top of <see cref="DriftDampingFloor"/>.
    /// </summary>
    /// <remarks>
    /// So a weight that starts near zero is likely to stay near zero, and one that starts large has
    /// more room to learn. After that plasticity is inherited: see
    /// <see cref="Evolution.Brain.ConnectionOrgan.Plasticity"/>.
    /// </remarks>
    [Rule(RuleAttribute.Unused)]
    public float DriftDampingFraction { get; set; } = 0.25f;

    /// <summary>
    /// How plastic even a founder's or a newly formed connection with a weight of zero is.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float DriftDampingFloor { get; set; } = 0.05f;

    /// <summary>
    /// How steeply learning that takes a weight further away is damped past where damping starts:
    /// the change is scaled by e to the minus this times how far past it the weight already is, as
    /// a multiple of how far that start is from the birth value.
    /// </summary>
    /// <remarks>
    /// Relative to the start, like the start itself, so every weight is held as tightly for its
    /// own size.
    /// </remarks>
    [Rule("Brains and learning")]
    public float DriftDampingSteepness { get; set; } = 4;

    /// <summary>
    /// How long the running average of satisfaction takes to catch up with a change, in seconds:
    /// the time constant of an exponential moving average.
    /// </summary>
    [Rule("Brains and learning", Min = 0.001f)]
    public float SatisfactionMemory { get; set; } = 10;

    /// <summary>
    /// How long it takes for a brain to stop noticing that something happened, in seconds: the time constant of an exponential decay.
    /// For being bumped into, somebody else's failed try at mating with it, getting to where it could eat and giving birth. How mating went
    /// has <see cref="MatingFeelingMemory"/>.
    /// </summary>
    [Rule("Brains and learning", Min = 0.001f)]
    public float EventMemory { get; set; } = 1;

    /// <summary>
    /// How fast a sabpole has to be moving over the ground to sense it as 63% of as fast as can be, in world units a second.
    /// See <see cref="Evolution.Movement.SpeedReceptor"/>.
    /// </summary>
    [Rule("Brains and learning", Min = 0.001f)]
    public float NoticeableSpeed { get; set; } = 10;

    /// <summary>
    /// Where between a parent's birth weights (0) and the weights it has learned (1) the weights it
    /// passes on to a child fall.
    /// </summary>
    [Rule("Inheritance and mutation", Max = 1)]
    public float LearnedInheritance { get; set; } = 0.5f;

    /// <summary>
    /// How much energy a sabpole has to spend, per unit of its body area at the time, for aging to
    /// multiply every cost by e and divide every effect by it.
    /// </summary>
    /// <remarks>
    /// Exponential, so it's barely noticeable for a while and then gets steep.
    /// </remarks>
    [Rule("Energy and aging", Min = 0.001f)]
    public float AgingEnergy { get; set; } = 2.4f;

    /// <summary>
    /// How much a sabpole ages in an hour just by being alive, however little energy it spends, on top of
    /// what spending it does. At 1, every hour multiplies every cost by e and divides every effect by it. At
    /// 0, only spending energy ages it.
    /// </summary>
    /// <remarks>
    /// So that one that hardly exerts itself still grows old.
    /// </remarks>
    [Rule("Energy and aging")]
    public float AgingPerHour { get; set; }

    /// <summary>
    /// The chance that a child has one of its hidden neurons, picked at random, split in two.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float NeuronSplitChance { get; set; } = 0.02f;

    /// <summary>
    /// The chance that a child has one of its eyes, picked at random, split in two, before it's made rarer by how
    /// many eyes the child has already: see <see cref="EyeRarityExponent"/>.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float EyeSplitChance { get; set; } = 0.01f;

    /// <summary>
    /// The chance that a child has one of its eyes' cones, picked at random, split in two.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float ConeSplitChance { get; set; } = 0.01f;

    /// <summary>
    /// How much more a child gets, on average, than all of what the more complex of its parents has that the
    /// other doesn't, as a fraction of that.
    /// </summary>
    /// <remarks>
    /// Mutation adds a little to that as it is, so at 0 children still tend to be slightly more complex than
    /// either parent. Below 0 slows that down.
    /// </remarks>
    [Rule(RuleAttribute.Unused, Min = -1)]
    public float ComplexityGrowth { get; set; }

    /// <summary>
    /// The chance that a child loses any one of its hidden neurons.
    /// </summary>
    /// <remarks>
    /// For each, as <see cref="LossChance"/> is, so losing one is rarer than gaining one until there are about
    /// ten.
    /// </remarks>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float NeuronLossChance { get; set; } = 0.005f;

    /// <summary>
    /// The chance that a child has a new neuron form in the middle of one of its connections, picked
    /// at random.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float NeuronFormChance { get; set; } = 0.03f;

    /// <summary>
    /// The chance that a neuron that forms is a multiplying one.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float NewNeuronMultiplyChance { get; set; } = 0.25f;

    /// <summary>
    /// The chance that a neuron that forms goes by change.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float NewNeuronChangeChance { get; set; } = 0.25f;

    /// <summary>
    /// The chance that a neuron that forms takes only the highest of what comes in.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float NewNeuronHighestChance { get; set; } = 0.1f;

    /// <summary>
    /// The chance that a neuron that forms takes only the lowest of what comes in.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float NewNeuronLowestChance { get; set; } = 0.1f;

    /// <summary>
    /// The chance that a child has a new connection, between two neurons picked at random that didn't
    /// have one.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float AddConnectionChance { get; set; } = 0.3f;

    /// <summary>
    /// The standard deviation of a new connection's weight.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float NewConnectionWeightSize { get; set; } = 0.1f;

    /// <summary>
    /// The chance that a child loses any one of its connections weaker than <see cref="DroppableWeight"/>. It
    /// only ever loses one, but the more it has the likelier that is.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float DropConnectionChance { get; set; } = 0.05f;

    /// <summary>
    /// How close to zero a weight has to be for a mutation to be able to drop the connection.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float DroppableWeight { get; set; } = 0.05f;

    /// <summary>
    /// The chance that a child without muscles gains some, and the same again for a tail, and for rods or a cone in
    /// one of the eyes it has.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float GainChance { get; set; } = 0.04f;

    /// <summary>
    /// The chance that a child without any eyes gains one. The more it has the rarer that is: see
    /// <see cref="EyeRarityExponent"/>.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float FirstEyeChance { get; set; } = 0.02f;

    /// <summary>
    /// How much rarer another eye is for each one a child has already, whether it's new or from one splitting: 2 to
    /// the power of this many times rarer. At 1, each halves the chance, and at 0, they make no difference.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float EyeRarityExponent { get; set; } = 1;

    /// <summary>
    /// The chance that a child loses its muscles altogether, and the same again for its tail, for any one of
    /// its eyes, and for any one eye's rods or any one cone. It only ever loses one of each of those, but the
    /// more it has the likelier that is.
    /// </summary>
    /// <remarks>
    /// Less than <see cref="GainChance"/>, as losing anything should be while there isn't much of it: what
    /// isn't worth having can always be lost by those with it dying off, but gaining it takes a mutation.
    /// </remarks>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float LossChance { get; set; } = 0.01f;

    /// <summary>
    /// The chance that what a new eye starts with, or an eye gains, is rods rather than a cone.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float NewSensorRodsChance { get; set; } = 1f / 3;

    /// <summary>
    /// How strong newly evolved rods or a newly evolved cone are.
    /// </summary>
    /// <remarks>
    /// As strong as the classic founders', since it's their connection to the brain that starts weak.
    /// </remarks>
    [Rule(RuleAttribute.Unused)]
    public float NewSensorStrength { get; set; } = 1;

    /// <summary>
    /// How closely newly evolved cones keep to being near the plants' green and absolute, or near the
    /// sabpole's own hue and relative.
    /// </summary>
    /// <remarks>
    /// How far off each is, out of the furthest it could be, is a number picked evenly from 0 to 1 to the
    /// power of this. So at 1 it could as easily be anything, and the higher the closer.
    /// </remarks>
    [Rule(RuleAttribute.Unused)]
    public float NewConeFocus { get; set; } = 4;

    /// <summary>
    /// The <see cref="Evolution.Vision.ConeOrgan.HueWidth"/> of a newly evolved cone.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float NewConeHueWidth { get; set; } = 40;

    /// <summary>
    /// How closely newly evolved eyes keep to looking straight ahead.
    /// </summary>
    /// <remarks>
    /// As <see cref="NewConeFocus"/> is for hues. At 3, half are within 23 degrees of straight ahead and
    /// about a fifth look more backwards than forwards.
    /// </remarks>
    [Rule(RuleAttribute.Unused)]
    public float NewEyeFocus { get; set; } = 3;

    /// <summary>
    /// The <see cref="Eye.FieldOfView"/> of a newly evolved eye.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float NewEyeFieldOfView { get; set; } = 90;

    /// <summary>
    /// The <see cref="Eye.Range"/> of a newly evolved eye.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float NewEyeRange { get; set; } = 40;

    /// <summary>
    /// Every dimorphism gene of a newly evolved eye or cone.
    /// </summary>
    [Rule(RuleAttribute.Unused, Max = 1)]
    public float NewDimorphism { get; set; } = 0.5f;

    /// <summary>
    /// How genetically different two sabpoles are for each mutation that only one of them has. How different they can be and still be fertile is
    /// a gene, which is 0.77 for founders.
    /// </summary>
    [Rule("Mating")]
    public float MutationDistance { get; set; } = 0.01f;

    /// <summary>
    /// How much a connection, eye or cone that only one of two sabpoles has counts towards the
    /// genetic distance between them, before what its strength counts for.
    /// </summary>
    [Rule(RuleAttribute.Unused)]
    public float StructuralDifference { get; set; } = 0.1f;
}
