using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// What neurons have in common. Each kind does something different with what comes into it.
/// </summary>
/// <remarks>
/// Whichever kind it is, splitting anything that feeds it makes no difference to what it does.
/// </remarks>
public abstract class NeuronBase(OrganContext context) : OrganBase<SabpoleBody>(context), IEffector
{
    /// <summary>
    /// Puts together everything that comes in, before it's squashed to between -1 and 1. Once for each step of the brain.
    /// </summary>
    public abstract float Combine(ReadOnlySpan<NeuronInput> inputs, World world);

    /// <summary>
    /// Forgets whatever it's remembered of what's come in, for one that remembers anything.
    /// </summary>
    public virtual void Reset() { }

    /// <inheritdoc cref="IEffector.NoticesZero"/>
    public virtual bool NoticesZero => false;

    /// <summary>
    /// Whether one that forms on a connection goes beside it, rather than in the middle of it in place of it.
    /// </summary>
    public virtual bool FormsBeside => false;

    protected static float Add(ReadOnlySpan<NeuronInput> inputs)
    {
        var total = 0f;
        foreach (var (_, signal) in inputs) total += signal;

        return total;
    }

    /// <summary>
    /// Adds up what comes from halves of the same thing, then picks one of what that leaves, or 0 if nothing comes in.
    /// </summary>
    protected static float Choose(ReadOnlySpan<NeuronInput> inputs, Func<float, float, float> pick)
    {
        float? chosen = null;
        for (var i = 0; i < inputs.Length; i++)
        {
            var unsplit = inputs[i].Source.Unsplit;
            var (total, isFirst) = (0f, true);
            for (var j = 0; j < inputs.Length; j++)
            {
                if (inputs[j].Source.Unsplit != unsplit) continue;

                if (j < i) isFirst = false;
                total += inputs[j].Signal;
            }

            if (isFirst) chosen = chosen is { } other ? pick(other, total) : total;
        }

        return chosen ?? 0;
    }

    // What they cost. Every kind of neuron counts together.

    public static Type CostGroup => typeof(NeuronBase);

    public static EnergyUse UpkeepUse => ConnectionOrgan.HavingABrain;

    public static OrganUpkeep GetUpkeep(OrganCostContext context)
    {
        var rules = context.World.Get<BrainSettings>();
        return new(FullGrown: rules.NeuronCost * context.CountSuperLinearly(rules.SteepNeurons));
    }

    public static float GetComplexity(OrganCostContext context) => context.Organs.Count;

    /// <summary>
    /// How many neurons a sabpole has, not counting any that can't do anything.
    /// </summary>
    public static OrganMeasure Count { get; } = new("neurons", "Hidden neurons", body => body.GetOrgans<NeuronBase>().Count(neuron => !neuron.IsUseless)) { IsWhole = true };

    /// <summary>
    /// Whether it's connected to both a receptor and an effector by connections that aren't blank, whether straight there or through other neurons. If not, it can't do anything until
    /// something's learned.
    /// </summary>
    /// <remarks>
    /// As it was born, so learning only counts once it's been passed on.
    /// </remarks>
    public bool IsConnected { get; private set; }

    /// <summary>
    /// How many neurons a sabpole has that are connected: see <see cref="IsConnected"/>.
    /// </summary>
    public static OrganMeasure ConnectedCount { get; } = new("connectedNeurons", "Connected neurons", body => body.GetOrgans<NeuronBase>().Count(neuron => neuron.IsConnected)) { IsWhole = true };

    public static IReadOnlyList<OrganMeasure> Measures => [Count, ConnectedCount];

    /// <summary>
    /// What it formed on, or null if it didn't form on anything.
    /// </summary>
    public FormedOn? FormedOn { get; internal set; }

    private Lineage? lineage;

    public Lineage Lineage
    {
        get => this.lineage ?? new(Id, "");
        internal set => this.lineage = value;
    }

    public OrganId Unsplit => Lineage.Unsplit;

    /// <summary>
    /// Marks every neuron in a body that can't do anything, and every connection to or from one, or from a receptor that's useless itself: those that nothing gets to from a receptor, or that
    /// don't get to an effector. Works out which neurons are connected too.
    /// </summary>
    /// <remarks>
    /// By following connections, since neurons connected in a loop can be cut off from everything else and still have some.
    /// </remarks>
    internal static void MarkUseless(SabpoleBody body)
    {
        List<NeuronBase> neurons = [.. body.GetOrgans<NeuronBase>()];
        var useless = body.GetOrgans<IReceptor>().Where(receptor => receptor is not IEffector && receptor.IsUseless).Select(receptor => receptor.Id).ToHashSet();
        if (neurons.Count == 0 && useless.Count == 0) return;

        List<ConnectionOrgan> connections = [.. body.GetOrgans<ConnectionOrgan>()];

        List<IReceptor> receptors = [.. body.GetOrgans<IReceptor>().Where(receptor => receptor is not IEffector && receptor.Constant != 0 && !receptor.IsUseless)];
        List<IEffector> effectors = [.. body.GetOrgans<IEffector>().Where(effector => effector is not NeuronBase)];

        // Everything that's on the way from a receptor to an effector by these.
        HashSet<OrganId> between(List<ConnectionOrgan> connections)
        {
            var reached = GetReach(receptors, connections.ToLookup(connection => connection.Source, connection => connection.Target));
            reached.IntersectWith(GetReach(effectors, connections.ToLookup(connection => connection.Target, connection => connection.Source)));

            return reached;
        }

        var (useful, connected) = (between(connections), between([.. connections.Where(connection => !connection.IsBlank)]));
        foreach (var neuron in neurons) (neuron.IsUseless, neuron.IsConnected) = (!useful.Contains(neuron.Id), connected.Contains(neuron.Id));

        useless.UnionWith(neurons.Where(neuron => neuron.IsUseless).Select(neuron => neuron.Id));
        foreach (var connection in connections) connection.IsUseless = useless.Contains(connection.Source) || useless.Contains(connection.Target);
    }

    private static HashSet<OrganId> GetReach(IEnumerable<IOrgan> start, ILookup<OrganId, OrganId> steps)
    {
        var reached = start.Select(organ => organ.Id).ToHashSet();
        Queue<OrganId> waiting = new(reached);

        while (waiting.TryDequeue(out var organ))
        {
            foreach (var next in steps[organ])
            {
                if (reached.Add(next)) waiting.Enqueue(next);
            }
        }

        return reached;
    }
}
