using System.Numerics;

using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// A running neural network: the weights it has now, and what every receptor and effector last output.
/// </summary>
/// <remarks>
/// Made from the connections in a body, and what lifetime learning changes. Neurons and connections that can't do anything are left out.
///
/// Every neuron reads its inputs' activations from the previous step rather than this one, so
/// nothing needs ordering into layers and a loop is just memory. The cost is a step's delay for
/// each neuron a signal passes through.
/// </remarks>
public sealed class Brain
{
    private readonly World world;

    /// <summary>
    /// Everything with a signal: what only senses first, then every effector, neurons included.
    /// </summary>
    private readonly IReceptor[] receptors;

    /// <summary>
    /// The first of <see cref="receptors"/>: those that only sense.
    /// </summary>
    private readonly ISense[] senses;

    private readonly Dictionary<OrganId, int> indices;

    // One entry per connection in each, with those to the same effector next to each other, in the order effectors are in.
    private readonly ConnectionOrgan[] connections;
    private readonly int[] sources;
    private readonly float[] weights;

    // What each was born with, kept here because learning goes through all of them every step.
    private readonly float[] birthWeights;
    private readonly float[] plasticities;

    // What it's trying out on top of each weight, added up over all of these. They overlap, each lot starting a little after the one before.
    private readonly float[] nudges;
    private readonly List<Nudges> trying = [];

    /// <summary>
    /// How long until it tries out some more, in seconds.
    /// </summary>
    private float nudgeDue;

    // How much of what it's trying out for each weight is being judged in this step.
    private readonly float[] judging;

    // How far learning would have moved each weight since birth if plasticity never held it back. Only this can be compared with what chance would do.
    private readonly float[] pushes;

    /// <summary>
    /// How far chance alone would have had learning push any of its weights, by what it's finished judging: see <see cref="Chance"/>.
    /// </summary>
    private float chanceSoFar;

    // What came along each connection in the step that's being worked out. What it's from never changes, so only the signals are set again.
    private readonly NeuronInput[] signals;

    // The effectors in order, as neurons, or null for any other kind.
    private readonly NeuronBase?[] neurons;

    // One entry per effector, and one more: where its connections start, which is where the ones before it end.
    private readonly int[] starts;

    // One entry per receptor in each.
    private float[] activations;
    private float[] next;

    public Brain(World world, SabpoleBody body)
    {
        this.world = world;

        List<IEffector> effectors = [.. body.GetOrgans<IEffector>().Where(effector => !effector.IsUseless)];
        this.senses = [.. body.GetOrgans<ISense>().Where(sense => !sense.IsUseless)];
        this.receptors = [.. this.senses, .. effectors];
        this.indices = this.receptors.Index().ToDictionary(pair => pair.Item.Id, pair => pair.Index);

        List<ConnectionOrgan> connections = [];
        this.starts = new int[effectors.Count + 1];
        foreach (var (i, effector) in effectors.Index())
        {
            connections.AddRange(effector.Children.OfType<ConnectionOrgan>().Where(connection => !connection.IsUseless));
            this.starts[i + 1] = connections.Count;
        }

        this.connections = [.. connections];
        this.sources = [.. connections.Select(connection => this.indices[connection.Source])];
        this.weights = [.. connections.Select(connection => connection.Weight.Value)];
        this.birthWeights = [.. this.weights];
        this.plasticities = [.. connections.Select(connection => connection.Plasticity.Value)];
        this.nudges = new float[this.weights.Length];
        this.judging = new float[this.weights.Length];
        this.pushes = new float[this.weights.Length];
        this.signals = [.. this.sources.Select(source => new NeuronInput(this.receptors[source], 0))];
        this.neurons = [.. effectors.Select(effector => effector as NeuronBase)];

        this.activations = new float[this.receptors.Length];
        this.next = new float[this.receptors.Length];
        for (var i = 0; i < this.senses.Length; i++) this.activations[i] = this.senses[i].Constant ?? 0;

        // Straight away, so a newborn's outputs are what its brain says rather than all zero until
        // its first steps come round. Twice, so that what goes through one neuron gets to an effector.
        Step();
        Step();

        // It hasn't sensed anything yet, so what it senses first isn't a change.
        foreach (var neuron in effectors.OfType<NeuronBase>()) neuron.Reset();
    }

    /// <summary>
    /// What a receptor or effector last output, from -1 to 1, or 0 if it doesn't have that.
    /// </summary>
    public float this[OrganId id] => this.indices.TryGetValue(id, out var index) ? this.activations[index] : 0;

    /// <summary>
    /// Where a receptor or effector is, for <see cref="GetOutput"/>, or -1 if it doesn't have that. It's the same all its life.
    /// </summary>
    internal int GetIndex(OrganId id) => this.indices.GetValueOrDefault(id, -1);

    /// <summary>
    /// The same as looking it up by ID, but quicker, for what's wanted every tick.
    /// </summary>
    internal float GetOutput(int index) => index < 0 ? 0 : this.activations[index];

    /// <summary>
    /// Has everything that only senses read what there is to sense now, for the next step to see.
    /// </summary>
    public void Sense(Sabpole sabpole)
    {
        for (var i = 0; i < this.senses.Length; i++) this.activations[i] = this.senses[i].Read(sabpole);
    }

    /// <summary>
    /// Every connection with the weight it has now, leaving out what it's only trying out.
    /// </summary>
    public IEnumerable<(OrganId From, OrganId To, float Weight)> Connections
        => this.connections.Select((connection, i) => (connection.Source, connection.Target, this.weights[i]));

    /// <summary>
    /// One step for every neuron and other effector at once.
    /// </summary>
    public void Step()
    {
        for (var i = 0; i < this.weights.Length; i++) this.signals[i].Signal = (this.weights[i] + this.nudges[i]) * this.activations[this.sources[i]];

        // What only senses holds whatever it last read; everything else is squashed.
        Array.Copy(this.activations, this.next, this.senses.Length);
        for (var i = 0; i < this.starts.Length - 1; i++)
        {
            var incoming = this.signals.AsSpan(this.starts[i]..this.starts[i + 1]);

            this.next[this.senses.Length + i] = float.Tanh(this.neurons[i] is { } neuron ? neuron.Combine(incoming, this.world) : Sum(incoming));
        }

        (this.activations, this.next) = (this.next, this.activations);
    }

    private static float Sum(ReadOnlySpan<NeuronInput> inputs)
    {
        var total = 0f;
        foreach (var (_, signal) in inputs) total += signal;

        return total;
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
    /// It's always trying out little random changes to every weight, and starts on some more every <see cref="BrainSettings.NudgeInterval"/>. Each stays as it is for <see cref="BrainSettings.NudgeHold"/>,
    /// so that it has time to make a difference to how things go, and then fades away over <see cref="BrainSettings.NudgeFade"/>. As it fades, it's kept if things feel good, by however much they do, and
    /// if they feel bad the weight goes the other way instead. So what it learns is whatever it was trying for a while before things got better. That others start and end at other times is what
    /// tells those that made a difference from those that didn't. A little of each is kept whatever happens, as random drift:
    /// <see cref="BrainSettings.KeptNudgeFraction"/>.
    ///
    /// How things feel is how much better or worse than usual they are, usual being the running average of satisfaction, so that
    /// nothing that stays the same teaches it anything, except for <paramref name="agony"/>, which it never gets used to.
    ///
    /// Past a connection's plasticity (see <see cref="ConnectionOrgan.Plasticity"/>), a change that
    /// would take its weight further from its birth value is damped exponentially in how far away it
    /// already is. A connection with no plasticity at all never changes.
    /// </remarks>
    /// <param name="satisfaction">How satisfied it is, from -1 to 1.</param>
    /// <param name="agony">How much worse than usual things feel however long they've been like that.</param>
    /// <param name="effectiveness">
    /// How effective learning is, from 1 down towards 0 with age. What it tries out isn't affected.
    /// </param>
    public void Learn(float satisfaction, float agony, float effectiveness)
    {
        var rules = this.world.Get<BrainSettings>();

        // There's no usual to begin with, so how things are is it.
        if (float.IsNaN(this.satisfactionAverage)) this.satisfactionAverage = satisfaction;

        var feeling = effectiveness * (satisfaction - this.satisfactionAverage - agony);

        var blend = float.Min(1, 1 / (rules.SatisfactionMemory * rules.BrainStepsPerSecond));
        this.satisfactionAverage = float.Lerp(this.satisfactionAverage, satisfaction, blend);

        var seconds = 1 / rules.BrainStepsPerSecond;
        Judge(seconds, feeling, rules);

        this.nudgeDue -= seconds;
        if (this.nudgeDue > seconds / 2) return;

        this.nudgeDue = float.Max(0, this.nudgeDue + rules.NudgeInterval);
        Nudges more = new(this.world.Randomness.AsRandom.Next(), rules.NudgeSize, this.plasticities);
        this.trying.Add(more);
        AddTo(this.nudges, more.Values, 1);
    }

    /// <summary>
    /// Adds some values to others, each multiplied by the same amount.
    /// </summary>
    /// <remarks>
    /// As many at once as the processor can, which comes to exactly the same as one at a time.
    /// </remarks>
    private static void AddTo(float[] totals, float[] values, float times)
    {
        var i = 0;
        for (; i <= totals.Length - Vector<float>.Count; i += Vector<float>.Count) (new Vector<float>(totals, i) + (new Vector<float>(values, i) * times)).CopyTo(totals, i);
        for (; i < totals.Length; i++) totals[i] += values[i] * times;
    }

    /// <summary>
    /// Fades whatever it's tried out for long enough, and learns from how that's gone.
    /// </summary>
    private void Judge(float seconds, float feeling, BrainSettings rules)
    {
        var keeping = rules.LearningStrength * feeling;
        var isJudging = false;
        foreach (var nudges in this.trying)
        {
            var fading = nudges.Fade(seconds, rules, keeping);
            if (fading == 0) continue;

            if (!isJudging) Array.Clear(this.judging);
            isJudging = true;
            AddTo(this.judging, nudges.Values, fading);

            if (nudges.IsDone) this.chanceSoFar += nudges.Chance;
        }

        if (!isJudging) return;

        this.trying.RemoveAll(nudges => nudges.IsDone);

        // As many at once as the processor can, unless any of them never learn or have to be held back. Those go one at a time, which comes to exactly the same otherwise.
        var place = 0;
        for (; place <= this.weights.Length - Vector<float>.Count; place += Vector<float>.Count)
        {
            if (!TryKeepTogether(place, keeping, rules))
            {
                for (var i = place; i < place + Vector<float>.Count; i++) Keep(i, keeping, rules);
            }
        }

        for (; place < this.weights.Length; place++) Keep(place, keeping, rules);

        // Or rounding would leave a little behind.
        if (this.trying.Count == 0) Array.Clear(this.nudges);
    }

    /// <summary>
    /// Moves one weight by however much of what's being judged for it is kept.
    /// </summary>
    private void Keep(int connection, float keeping, BrainSettings rules)
    {
        var plasticity = this.plasticities[connection];
        if (plasticity <= 0) return;

        var faded = this.judging[connection];
        var kept = keeping * faded;
        this.nudges[connection] -= faded;
        this.pushes[connection] += kept;

        var change = kept + (rules.KeptNudgeFraction * faded);
        var drift = this.weights[connection] - this.birthWeights[connection];
        var excess = float.Abs(drift) - plasticity;
        if (excess > 0 && float.Sign(change) == float.Sign(drift)) change *= float.Exp(-rules.DriftDampingSteepness * excess / plasticity);

        this.weights[connection] += change;
    }

    /// <summary>
    /// The same as <see cref="Keep"/> for several next to each other at once, as long as they can all learn and none has to be held back.
    /// </summary>
    /// <returns>Whether it did. If not, it hasn't changed anything.</returns>
    private bool TryKeepTogether(int first, float keeping, BrainSettings rules)
    {
        Vector<float> plasticity = new(this.plasticities, first);
        if (!Vector.GreaterThanAll(plasticity, Vector<float>.Zero)) return false;

        Vector<float> faded = new(this.judging, first);
        Vector<float> weight = new(this.weights, first);
        var kept = faded * keeping;
        var change = kept + (faded * rules.KeptNudgeFraction);
        var drift = weight - new Vector<float>(this.birthWeights, first);

        var isFar = Vector.GreaterThan(Vector.Abs(drift), plasticity);
        var isGoingFurther = (Vector.GreaterThan(change, Vector<float>.Zero) & Vector.GreaterThan(drift, Vector<float>.Zero))
            | (Vector.LessThan(change, Vector<float>.Zero) & Vector.LessThan(drift, Vector<float>.Zero));
        if (!Vector.EqualsAll(isFar & isGoingFurther, Vector<int>.Zero)) return false;

        (new Vector<float>(this.nudges, first) - faded).CopyTo(this.nudges, first);
        (new Vector<float>(this.pushes, first) + kept).CopyTo(this.pushes, first);
        (weight + change).CopyTo(this.weights, first);

        return true;
    }

    /// <summary>
    /// How far chance alone would have had learning push any one of its weights by now, squared: that is, if how things felt had nothing to do with what was being tried out.
    /// </summary>
    /// <remarks>
    /// Squared because luck is as likely to go either way. Every weight is nudged as much and learns from the same feelings, so this is the same for all of them. It leaves out plasticity, which only holds
    /// back some of what learning does.
    /// </remarks>
    internal float Chance
    {
        get
        {
            var chance = this.chanceSoFar;
            foreach (var nudges in this.trying) chance += nudges.Chance;

            return chance;
        }
    }

    /// <summary>
    /// How far its weights have moved since birth, on average over all its connections: how much of that is in those that have really learned something, and how much in the rest. Then the share of its
    /// connections that learning has pushed further than chance would, by as much as it takes. Or null if it has no connections that can learn.
    /// </summary>
    /// <remarks>
    /// What counts as having learned is just what it takes for a blank one to be passed on: see <see cref="HasLearnedEnough"/>.
    /// </remarks>
    public (float Learned, float NotLearned, float ShareBeyondChance)? Progress
    {
        get
        {
            var (learned, notLearned, beyond, count) = (0f, 0f, 0, 0);
            var luck = luckNeeded;
            var least = this.world.Get<BrainSettings>().BlankKeptWeight;
            for (var i = 0; i < this.weights.Length; i++)
            {
                if (this.plasticities[i] <= 0) continue;

                var change = this.weights[i] - this.birthWeights[i];
                if (HasLearnedEnough(i, change, luck, least)) learned += float.Abs(change); else notLearned += float.Abs(change);
                if (IsBeyondChance(i, luck)) beyond++;
                count++;
            }

            return count == 0 ? null : (learned / count, notLearned / count, (float)beyond / count);
        }
    }

    /// <summary>
    /// How far learning has to have pushed a weight for that to be more than luck, squared: so many times as far as <see cref="Chance"/> says.
    /// </summary>
    private float luckNeeded
    {
        get
        {
            var times = this.world.Get<BrainSettings>().BlankKeptBeyondChance;
            return times * times * Chance;
        }
    }

    private bool IsBeyondChance(int connection, float luck)
    {
        var push = this.pushes[connection];
        return push * push > luck;
    }

    /// <summary>
    /// Whether a connection has really learned something, which it takes for a blank one to be passed on: it's moved far enough to matter, the way that learning's pushed it, and that's further than
    /// chance would.
    /// </summary>
    /// <param name="connection">Which.</param>
    /// <param name="change">How far its weight's moved since birth.</param>
    /// <param name="luck">See <see cref="luckNeeded"/>.</param>
    /// <param name="least">See <see cref="BrainSettings.BlankKeptWeight"/>.</param>
    private bool HasLearnedEnough(int connection, float change, float luck, float least)
        => float.Abs(change) >= least && float.Sign(change) == float.Sign(this.pushes[connection]) && IsBeyondChance(connection, luck);

    /// <summary>
    /// Has each connection pass on its birth weight moved <see cref="BrainSettings.LearnedInheritance"/> of the way to what it is now. For just
    /// before a child is conceived.
    /// </summary>
    /// <remarks>
    /// Not what it's only trying out, since that hasn't come to anything yet. A blank connection stays blank unless it's learned to be some use: see <see cref="HasLearnedEnough"/>.
    /// </remarks>
    public void NoteWhatToPassOn()
    {
        var (rules, luck) = (this.world.Get<BrainSettings>(), luckNeeded);
        for (var i = 0; i < this.weights.Length; i++)
        {
            var change = this.weights[i] - this.birthWeights[i];
            this.connections[i].PassedOnChange = this.connections[i].IsBlank && !HasLearnedEnough(i, change, luck, rules.BlankKeptWeight) ? 0 : change * rules.LearnedInheritance;
        }
    }

    // Saving.

    /// <summary>
    /// What it's learned and what everything in it last output, by the IDs of its receptors and connections.
    /// </summary>
    /// <param name="Outputs">What each receptor or effector last output.</param>
    /// <param name="Connections">What each connection's weight is now, what's being tried out on top of that, and how far learning would have moved it since birth without plasticity.</param>
    /// <param name="SatisfactionAverage">How satisfied it's been lately, or null if it hasn't learned anything yet.</param>
    /// <param name="Learning">What it's trying out, and what's come of what it has, or null if that isn't known, when it starts again from nothing.</param>
    internal sealed record State(
        IReadOnlyList<(OrganId Id, float Output)> Outputs,
        IReadOnlyList<(OrganId Id, float Weight, float Nudge, float Push)> Connections,
        float? SatisfactionAverage,
        LearningState? Learning);

    /// <param name="Chance">See <see cref="chanceSoFar"/>.</param>
    /// <param name="NudgeDue">How long until it tries out some more, in seconds.</param>
    /// <param name="Trying">What it's trying out.</param>
    internal sealed record LearningState(float Chance, float NudgeDue, IReadOnlyList<Nudges.State> Trying);

    internal State GetState()
        => new(
            [.. this.receptors.Select((receptor, i) => (receptor.Id, this.activations[i]))],
            [.. this.connections.Select((connection, i) => (connection.Id, this.weights[i], this.nudges[i], this.pushes[i]))],
            float.IsNaN(this.satisfactionAverage) ? null : this.satisfactionAverage,
            new(this.chanceSoFar, this.nudgeDue, [.. this.trying.Select(nudges => nudges.GetState())]));

    /// <summary>
    /// Puts back what <see cref="GetState"/> gave, for a brain made from the same body. Anything there's nothing for stays as it was born.
    /// </summary>
    internal void Restore(State state)
    {
        foreach (var (id, output) in state.Outputs)
        {
            if (this.indices.TryGetValue(id, out var index)) this.activations[index] = output;
        }

        var saved = state.Connections.ToDictionary(connection => connection.Id);
        foreach (var (i, connection) in this.connections.Index())
        {
            if (saved.TryGetValue(connection.Id, out var was)) (this.weights[i], this.nudges[i], this.pushes[i]) = (was.Weight, state.Learning is null ? 0 : was.Nudge, was.Push);
        }

        this.satisfactionAverage = state.SatisfactionAverage ?? float.NaN;

        this.trying.Clear();
        (this.chanceSoFar, this.nudgeDue) = (0, 0);
        if (state.Learning is not { } learning) return;

        (this.chanceSoFar, this.nudgeDue) = (learning.Chance, learning.NudgeDue);
        this.trying.AddRange(learning.Trying.Select(nudges => Nudges.Restore(nudges, this.plasticities)));
    }
}
