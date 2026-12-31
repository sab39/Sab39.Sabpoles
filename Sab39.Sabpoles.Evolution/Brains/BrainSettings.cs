using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// How brains work and learn, what they cost, and what new connections are like.
/// </summary>
[Settings]
public sealed class BrainSettings
{
    /// <summary>
    /// How much energy each hidden neuron costs a full-grown sabpole a second, however big that is and whatever the
    /// neuron is doing, while there are few of them. The more there are, the more each costs: see <see cref="SteepNeurons"/>. One that's
    /// still growing pays less, in proportion to how much of its full-grown area it has.
    /// </summary>
    /// <remarks>
    /// So the same brain takes the same share of what it can hold all its life, but a bigger share for a
    /// kind that's small when it's full grown than for one that's big.
    /// </remarks>
    [Rule("Energy and aging")]
    public float NeuronCost { get; set; } = 0.0001f;

    /// <summary>
    /// How much energy each connection in its brain costs a sabpole a second, in the same way as <see cref="NeuronCost"/>.
    /// The more there are, the more each costs: see <see cref="SteepConnections"/>.
    /// </summary>
    [Rule("Energy and aging")]
    public float ConnectionCost { get; set; } = 0.00003f;

    /// <summary>
    /// About how many hidden neurons it takes for more of them to get a lot dearer. With this many they cost 1.7 times what they
    /// would if each cost the same, with twice as many 3.2 times and with three times as many 6.4 times.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepNeurons { get; set; } = 20;

    /// <summary>
    /// About how many connections it takes for more of them to get a lot dearer, in the same way as <see cref="SteepNeurons"/>.
    /// </summary>
    [Rule("Energy and aging", Min = 0.1f)]
    public float SteepConnections { get; set; } = 100;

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
    /// The standard deviation of each random nudge that a weight gets, for learning to try out. There are always several at once: see <see cref="NudgeInterval"/>.
    /// </summary>
    [Rule("Brains and learning")]
    public float NudgeSize { get; set; } = 0.02f;

    /// <summary>
    /// How long there is between one random nudge to a weight and the next, in seconds.
    /// </summary>
    [Rule("Brains and learning", Min = 0.01f)]
    public float NudgeInterval { get; set; } = 0.25f;

    /// <summary>
    /// How long each random nudge to a weight stays before it's judged at all, in seconds, so that it's had time to make a difference to how things feel.
    /// </summary>
    [Rule("Brains and learning")]
    public float NudgeHold { get; set; } = 2;

    /// <summary>
    /// How long each random nudge to a weight takes to fade away after that, in seconds. How things feel over that time is what it's judged by: how much of it is kept, or reversed.
    /// </summary>
    [Rule("Brains and learning", Min = 0.001f)]
    public float NudgeFade { get; set; } = 1;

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
    /// <see cref="ConnectionOrgan.Plasticity"/>.
    /// </remarks>
    [Rule("Inheritance and mutation")]
    public float DriftDampingFraction { get; set; } = 0.25f;

    /// <summary>
    /// How plastic even a founder's or a newly formed connection with a weight of zero is.
    /// </summary>
    [Rule("Inheritance and mutation")]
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
    /// Where between a parent's birth weights (0) and the weights it has learned (1) the weights it
    /// passes on to a child fall.
    /// </summary>
    [Rule("Inheritance and mutation", Max = 1)]
    public float LearnedInheritance { get; set; } = 0.5f;

    /// <summary>
    /// The standard deviation of the change a mutation makes to each brain weight.
    /// </summary>
    [Rule("Inheritance and mutation")]
    public float BrainMutationSize { get; set; } = 0.05f;

    /// <summary>
    /// The standard deviation of the change a mutation makes to each connection's plasticity.
    /// </summary>
    [Rule("Inheritance and mutation")]
    public float PlasticityMutationSize { get; set; } = 0.01f;

    /// <summary>
    /// The standard deviation of a new connection's weight.
    /// </summary>
    [Rule("Inheritance and mutation")]
    public float NewConnectionWeightSize { get; set; } = 0.1f;

    /// <summary>
    /// How many times as likely as usual a hidden neuron is to form, or to split, in a brain with no more than <see cref="FullBoostNeurons"/> of them. The more it has past that, the
    /// nearer this is to 1: see <see cref="NeuronBoostHalving"/>.
    /// </summary>
    /// <remarks>
    /// Founders have only a few connections for one to form on, so otherwise it takes a long time for sabpoles to have any.
    /// </remarks>
    [Rule("Inheritance and mutation", Min = 1)]
    public float FirstNeuronBoost { get; set; } = 10;

    /// <summary>
    /// The most hidden neurons a brain can have for another to be as much likelier as <see cref="FirstNeuronBoost"/> says.
    /// </summary>
    /// <remarks>
    /// More than none, so that getting the first couple doesn't make the next much harder to get.
    /// </remarks>
    [Rule("Inheritance and mutation")]
    public int FullBoostNeurons { get; set; } = 2;

    /// <summary>
    /// How many hidden neurons past <see cref="FullBoostNeurons"/> it takes to halve how much likelier another is because there are so few.
    /// </summary>
    [Rule("Inheritance and mutation", Min = 0.1f)]
    public float NeuronBoostHalving { get; set; } = 2;

    /// <summary>
    /// How many times as likely as usual another connection is in a brain that has none, in the same way as <see cref="FirstNeuronBoost"/>.
    /// </summary>
    [Rule("Inheritance and mutation", Min = 1)]
    public float FirstConnectionBoost { get; set; } = 3;

    /// <summary>
    /// How many connections it takes to halve how much likelier another is because there are so few.
    /// </summary>
    [Rule("Inheritance and mutation", Min = 0.1f)]
    public float ConnectionBoostHalving { get; set; } = 5;

    /// <summary>
    /// How many <see cref="BlankWires"/> each new receptor or effector comes with, which is all it's connected by. An eye or a sense of smell has several receptors.
    /// </summary>
    [Rule("Inheritance and mutation")]
    public int BlankConnections { get; set; } = 4;

    /// <summary>
    /// How many <see cref="BlankWires"/> a new neuron comes with into it, and how many out of it.
    /// </summary>
    [Rule("Inheritance and mutation")]
    public int NeuronBlankConnections { get; set; } = 2;

    /// <summary>
    /// How plastic a blank connection is to begin with: see <see cref="ConnectionOrgan.Plasticity"/>.
    /// </summary>
    /// <remarks>
    /// Much more than others for the size of its weight, since that's zero and it's only there to be learned.
    /// </remarks>
    [Rule("Inheritance and mutation")]
    public float BlankPlasticity { get; set; } = 0.3f;

    /// <summary>
    /// How far from zero a blank connection's weight has to have got for it to be passed on. Any less, and children get it still blank. It has to be by more than luck, too: see
    /// <see cref="BlankKeptBeyondChance"/>.
    /// </summary>
    [Rule("Inheritance and mutation")]
    public float BlankKeptWeight { get; set; } = 0.1f;

    /// <summary>
    /// How many times as far as chance alone typically would learning has to have pushed a blank connection's weight for it to be passed on.
    /// </summary>
    /// <remarks>
    /// At 2, about one in 20 that haven't really learned anything still get that far, and at 3, about one in 400.
    /// </remarks>
    [Rule("Inheritance and mutation")]
    public float BlankKeptBeyondChance { get; set; } = 2;

    /// <summary>
    /// How likely a neuron is to form on a connection that's still blank, compared with any other.
    /// </summary>
    /// <remarks>
    /// Rare, since there are a lot of those, and each new neuron brings more. One that does passes nothing on until something's learned.
    /// </remarks>
    [Rule("Inheritance and mutation")]
    public float BlankNeuronChance { get; set; } = 0.1f;

    /// <summary>
    /// How many times as likely as others a connection that's still blank is to be lost.
    /// </summary>
    [Rule("Inheritance and mutation")]
    public float BlankLossBoost { get; set; } = 8;

    /// <summary>
    /// How close to zero a weight has to be for a mutation to be able to drop the connection.
    /// </summary>
    [Rule("Inheritance and mutation")]
    public float DroppableWeight { get; set; } = 0.05f;
}
