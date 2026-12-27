using System.Collections.Frozen;

using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// A running neural network: the weights it has now, and what every neuron last output.
/// </summary>
/// <remarks>
/// Built from a <see cref="BrainBlueprint"/>, and the copy that lifetime learning changes.
///
/// Every neuron reads its inputs' activations from the previous step rather than this one, so
/// nothing needs ordering into layers and a loop is just memory. The cost is a step's delay for
/// each neuron a signal passes through.
/// </remarks>
public sealed class Brain
{
    private readonly World world;
    private readonly BrainBlueprint blueprint;

    private readonly FrozenDictionary<NeuronId, int> indices;

    // One entry per connection in each.
    private readonly int[] sources;
    private readonly int[] targets;

    // Whether a connection goes to a multiplying neuron from anything but what it formed after, so that it
    // changes how much gets through rather than what does.
    private readonly bool[] isGain;

    // What each neuron does with what comes into it, one entry per neuron.
    private readonly NeuronOperator[] operators;

    // For neurons that take the highest or lowest of what comes in: which of the things there are to choose from each
    // connection is part of, or -1 for one to any other neuron, and which neuron each of those goes to.
    private readonly int[] choices;
    private readonly int[] choiceTargets;
    private readonly float[] choiceValues;

    // What's only there for satisfaction, one entry per connection, neuron and choice. While that's hardcoded, it might as
    // well not be there: see BrainBlueprint.Live. Known whether or not it is, since that can change at any time.
    private readonly bool[] isConnectionForSatisfaction;
    private readonly bool[] isNeuronForSatisfaction;
    private readonly bool[] isChoiceForSatisfaction;

    private bool ignoresSatisfaction => this.world.Rules.HardcodedSatisfaction;

    private readonly float[] weights;

    // What it's trying out: random changes to each weight, on top of it, that fade away unless learning keeps them.
    private readonly float[] nudges;

    // How far learning has moved each weight since birth. The rest of how far it's moved is random. Only for watching.
    private readonly float[] learned;

    // One entry per neuron in each, in the order the blueprint has them, so the inputs are first.
    private float[] activations;
    private float[] next;

    // What multiplying neurons multiply by, less one.
    private readonly float[] gains;

    // The recent average of what comes into each neuron that goes by change. NaN before it's had anything.
    private readonly float[] averages;

    public Brain(World world, BrainBlueprint blueprint)
    {
        this.world = world;
        this.blueprint = blueprint;

        this.indices = blueprint.Neurons.Index().ToFrozenDictionary(pair => pair.Item, pair => pair.Index);

        this.sources = [.. blueprint.Connections.Select(connection => this.indices[connection.From])];
        this.targets = [.. blueprint.Connections.Select(connection => this.indices[connection.To])];
        this.weights = [.. blueprint.Connections.Select(connection => connection.Weight)];
        this.nudges = new float[this.weights.Length];
        this.learned = new float[this.weights.Length];

        this.operators = [.. blueprint.Neurons.Select(neuron => neuron.Operator)];
        (this.choices, this.choiceTargets) = Choices(blueprint);
        this.choiceValues = new float[this.choiceTargets.Length];
        this.isGain = [.. blueprint.Connections.Select(connection => IsGain(connection.From, connection.To))];

        var others = blueprint.WithoutSatisfaction;
        var otherConnections = others.Connections.Select(connection => (connection.From, connection.To)).ToHashSet();
        this.isConnectionForSatisfaction = [.. blueprint.Connections.Select(connection => !otherConnections.Contains((connection.From, connection.To)))];
        this.isNeuronForSatisfaction = [.. blueprint.Neurons.Select(neuron => !others.Neurons.Contains(neuron))];

        this.isChoiceForSatisfaction = new bool[this.choiceTargets.Length];
        Array.Fill(this.isChoiceForSatisfaction, true);
        for (var i = 0; i < this.choices.Length; i++)
        {
            if (this.choices[i] >= 0 && !this.isConnectionForSatisfaction[i]) this.isChoiceForSatisfaction[this.choices[i]] = false;
        }

        this.activations = new float[blueprint.Neurons.Length];
        this.next = new float[blueprint.Neurons.Length];
        this.gains = new float[blueprint.Neurons.Length];
        this.averages = new float[blueprint.Neurons.Length];
        Array.Fill(this.averages, float.NaN);

        SetInput(Inputs.Fix, 1);

        // Straight away, so a newborn's outputs are what its brain says rather than all zero until
        // its first steps come round. Twice, because in the starting brain everything reaches an
        // output through one hidden neuron.
        Step();
        Step();

        // It hasn't sensed anything yet, so what it senses first isn't a change.
        Array.Fill(this.averages, float.NaN);
    }

    /// <remarks>
    /// By names with no splits in them, so that a half of what it formed after counts as that too.
    /// </remarks>
    private static bool IsGain(NeuronId from, NeuronId to)
        => to.Operator is NeuronOperator.Multiply && to.FormedOn is var (main, _) && from.Unsplit != main.Unsplit;

    /// <remarks>
    /// Halves of the same thing only add up to what it was together, so they're one choice between them. Otherwise a split
    /// would change which was highest.
    /// </remarks>
    private (int[] Choices, int[] Targets) Choices(BrainBlueprint blueprint)
    {
        Dictionary<(string From, int To), int> numbers = [];
        var choices = blueprint.Connections.Select(connection =>
        {
            if (connection.To.Operator is not (NeuronOperator.Highest or NeuronOperator.Lowest)) return -1;

            var choice = (connection.From.Unsplit, this.indices[connection.To]);
            numbers.TryAdd(choice, numbers.Count);

            return numbers[choice];
        }).ToArray();

        return (choices, [.. numbers.OrderBy(pair => pair.Value).Select(pair => pair.Key.To)]);
    }

    /// <summary>
    /// What a neuron last output, from -1 to 1, or for an input what it last read.
    /// </summary>
    public float this[NeuronId id] => this.activations[this.indices[id]];

    /// <summary>
    /// Sets what an input reads, for the next step to see.
    /// </summary>
    public void SetInput(NeuronId id, float value) => this.activations[this.indices[id]] = value;

    /// <summary>
    /// Every connection that's <see cref="BrainBlueprint.Live"/>, with the weight it has now, leaving out what it's only trying out.
    /// </summary>
    public IEnumerable<(NeuronId From, NeuronId To, float Weight)> Connections
        => this.blueprint.Connections
            .Select((connection, i) => (connection.From, connection.To, this.weights[i]))
            .Where((_, i) => !ignoresSatisfaction || !this.isConnectionForSatisfaction[i]);

    /// <summary>
    /// One step for every neuron at once.
    /// </summary>
    public void Step()
    {
        var inputCount = this.blueprint.InputCount;
        var ignores = ignoresSatisfaction;

        Array.Clear(this.next);
        Array.Clear(this.gains);
        Array.Clear(this.choiceValues);
        for (var i = 0; i < this.weights.Length; i++)
        {
            if (ignores && this.isConnectionForSatisfaction[i]) continue;

            var value = (this.weights[i] + this.nudges[i]) * this.activations[this.sources[i]];
            if (this.choices[i] >= 0)
            {
                this.choiceValues[this.choices[i]] += value;
                continue;
            }

            var into = this.isGain[i] ? this.gains : this.next;
            into[this.targets[i]] += value;
        }

        Choose();

        // An input holds whatever it was last set to; everything else is squashed.
        Array.Copy(this.activations, this.next, inputCount);
        for (var i = inputCount; i < this.next.Length; i++)
        {
            // Left as it was, to carry on from if satisfaction stops being hardcoded.
            if (ignores && this.isNeuronForSatisfaction[i])
            {
                this.next[i] = this.activations[i];
                continue;
            }

            this.next[i] = float.Tanh(this.operators[i] switch
            {
                NeuronOperator.Multiply => this.next[i] * (1 + this.gains[i]),
                NeuronOperator.Change => FromAverage(i, this.next[i]),
                _ => this.next[i],
            });
        }

        (this.activations, this.next) = (this.next, this.activations);
    }

    /// <summary>
    /// Gives each neuron that takes the highest or lowest of what comes in just that.
    /// </summary>
    private void Choose()
    {
        // So that the first is taken whatever it is, rather than being compared with 0. One with nothing coming in has
        // no choices at all, so it stays at 0.
        foreach (var target in this.choiceTargets) this.next[target] = this.operators[target] is NeuronOperator.Highest ? float.NegativeInfinity : float.PositiveInfinity;

        for (var i = 0; i < this.choiceTargets.Length; i++)
        {
            if (ignoresSatisfaction && this.isChoiceForSatisfaction[i]) continue;

            var target = this.choiceTargets[i];
            var value = this.choiceValues[i];
            this.next[target] = this.operators[target] is NeuronOperator.Highest ? float.Max(this.next[target], value) : float.Min(this.next[target], value);
        }
    }

    /// <summary>
    /// How far what's coming into a neuron is from its recent average, which it then counts towards.
    /// </summary>
    private float FromAverage(int neuron, float value)
    {
        if (float.IsNaN(this.averages[neuron])) this.averages[neuron] = value;

        var difference = value - this.averages[neuron];
        this.averages[neuron] += difference * float.Min(1, 1 / (this.world.FixedForNow.ChangeMemory * this.world.FixedForNow.BrainStepsPerSecond));

        return difference;
    }

    /// <summary>
    /// The running average of satisfaction, from -1 to 1. NaN before it's learned anything.
    /// </summary>
    private float satisfactionAverage = float.NaN;

    /// <summary>
    /// One brain step's worth of learning, by weight perturbation, driven by
    /// <paramref name="satisfaction"/>.
    /// </summary>
    /// <remarks>
    /// It tries out a little random change to every weight each step, all of which fade away over
    /// <see cref="FixedForNow.NudgeMemory"/>. As one fades, it's kept if things feel good, by however much they do, and
    /// if they feel bad the weight goes the other way instead. So whatever it was trying at about the time things got
    /// better is what it learns. A little of each is kept whatever happens, as random drift:
    /// <see cref="FixedForNow.KeptNudgeFraction"/>.
    ///
    /// How things feel is somewhere between two measures, as <paramref name="absoluteness"/> says. One is how much better or
    /// worse than usual they are, usual being the running average of satisfaction, so that nothing that stays the same
    /// teaches it anything. The other is satisfaction itself, but with diminishing returns: in the same direction as its
    /// running average, it's cut in proportion to that average, so a blissed-out brain barely learns from pleasure but
    /// still learns fully from pain.
    ///
    /// Past a connection's plasticity (see <see cref="ConnectionGene.Plasticity"/>), a change that
    /// would take its weight further from its birth value is damped exponentially in how far away it
    /// already is. That keeps learning from swamping the genetic differences between brains, which
    /// matters because compatibility compares the brains parents would pass on, learning included.
    /// A connection with no plasticity at all never changes.
    /// </remarks>
    /// <param name="satisfaction">How satisfied it is, from -1 to 1.</param>
    /// <param name="effectiveness">
    /// How effective learning is, from 1 down towards 0 with age. What it tries out isn't affected.
    /// </param>
    /// <param name="absoluteness">
    /// How much it goes by satisfaction itself rather than by how that compares with usual, from 0 to 1.
    /// </param>
    public void Learn(float satisfaction, float effectiveness, float absoluteness)
    {
        var rules = this.world.FixedForNow;

        // There's no usual to begin with, so how things are is it.
        if (float.IsNaN(this.satisfactionAverage)) this.satisfactionAverage = satisfaction;

        var comparedWithUsual = satisfaction - this.satisfactionAverage;
        var diminished = float.Sign(satisfaction) == float.Sign(this.satisfactionAverage)
            ? satisfaction * (1 - float.Abs(this.satisfactionAverage))
            : satisfaction;
        var feeling = effectiveness * float.Lerp(comparedWithUsual, diminished, absoluteness);

        var blend = float.Min(1, 1 / (rules.SatisfactionMemory * rules.BrainStepsPerSecond));
        this.satisfactionAverage = float.Lerp(this.satisfactionAverage, satisfaction, blend);

        var lasting = float.Exp(-1 / (rules.NudgeMemory * rules.BrainStepsPerSecond));
        var fading = 1 - lasting;

        var connections = this.blueprint.Connections;
        var ignores = ignoresSatisfaction;
        for (var i = 0; i < this.weights.Length; i++)
        {
            var (_, _, birthWeight, plasticity) = connections[i];
            if (plasticity <= 0 || (ignores && this.isConnectionForSatisfaction[i])) continue;

            var faded = this.nudges[i] * fading;
            var kept = rules.LearningStrength * feeling * faded;
            var change = kept + (rules.KeptNudgeFraction * faded);
            this.nudges[i] = (this.nudges[i] * lasting) + (this.world.Randomness.NextGaussian() * rules.LearningNoiseSize);

            var drift = this.weights[i] - birthWeight;
            var excess = float.Abs(drift) - plasticity;
            if (excess > 0 && float.Sign(change) == float.Sign(drift))
            {
                var damping = float.Exp(-rules.DriftDampingSteepness * excess / plasticity);
                change *= damping;
                kept *= damping;
            }

            this.weights[i] += change;
            this.learned[i] += kept;
        }
    }

    /// <summary>
    /// How far its weights have been moved since birth, on average, by learning and by what it keeps of what it tries
    /// whatever happens. Between them they add up to where each weight is now, though they might be in opposite directions.
    /// </summary>
    public (float Learned, float Random) Drift
    {
        get
        {
            var connections = this.blueprint.Connections;
            var (byLearning, atRandom, count) = (0f, 0f, 0);
            for (var i = 0; i < this.weights.Length; i++)
            {
                if (ignoresSatisfaction && this.isConnectionForSatisfaction[i]) continue;

                count++;
                byLearning += float.Abs(this.learned[i]);
                atRandom += float.Abs(this.weights[i] - connections[i].Weight - this.learned[i]);
            }

            return (byLearning / int.Max(1, count), atRandom / int.Max(1, count));
        }
    }

    /// <summary>
    /// The blueprint this brain passes on to a child: its birth weights moved
    /// <see cref="FixedForNow.LearnedInheritance"/> of the way to what it has learned.
    /// </summary>
    /// <remarks>
    /// Not what it's only trying out, since that hasn't come to anything yet. Only weights learn, so everything else is as it was born with.
    /// </remarks>
    public BrainBlueprint Seed()
        => new(
            this.blueprint.Hidden,
            [
                .. this.blueprint.Connections.Select((connection, i) => connection with
                {
                    Weight = float.Lerp(connection.Weight, this.weights[i], this.world.FixedForNow.LearnedInheritance),
                }),
            ],
            this.blueprint.Eyes);

    // Saving.

    /// <summary>
    /// What it has learned and what every neuron last output.
    /// </summary>
    internal BrainFile ToFile(float thinkingDue)
    {
        OrderedDictionary<string, NeuronStateFile> neurons = [];
        foreach (var (i, neuron) in this.blueprint.Neurons.Index())
        {
            neurons[neuron.Name] = new(this.activations[i], float.IsNaN(this.averages[i]) ? null : this.averages[i]);
        }

        OrderedDictionary<string, ConnectionStateFile> connections = [];
        foreach (var (i, connection) in this.blueprint.Connections.Index())
        {
            connections[GenomeFiles.NameOf(connection)] = new(this.weights[i], this.nudges[i], this.learned[i]);
        }

        return new(thinkingDue, neurons, connections, float.IsNaN(this.satisfactionAverage) ? null : this.satisfactionAverage);
    }

    /// <summary>
    /// Puts back what <see cref="ToFile"/> saved, for a brain with the same blueprint. Anything there's
    /// nothing saved for, such as a connection added by hand, stays as it was born.
    /// </summary>
    internal void Restore(BrainFile file)
    {
        foreach (var neuron in this.blueprint.Neurons)
        {
            if (!file.Neurons.TryGetValue(neuron.Name, out var state)) continue;

            if (neuron != Inputs.Fix) this.activations[this.indices[neuron]] = state.Output;
            if (neuron.Operator is NeuronOperator.Change) this.averages[this.indices[neuron]] = state.Average ?? float.NaN;
        }

        foreach (var (i, connection) in this.blueprint.Connections.Index())
        {
            if (!file.Connections.TryGetValue(GenomeFiles.NameOf(connection), out var state)) continue;

            (this.weights[i], this.nudges[i], this.learned[i]) = (state.Weight, state.Nudge, state.Learned);
        }

        this.satisfactionAverage = file.SatisfactionAverage ?? float.NaN;
    }
}
