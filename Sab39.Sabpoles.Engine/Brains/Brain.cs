using System.Collections.Frozen;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// A running neural network: the weights it has now, and what every node last output.
/// </summary>
/// <remarks>
/// Built from a <see cref="BrainBlueprint"/>, and the copy that lifetime learning will change.
///
/// Every node reads its inputs' activations from the previous step rather than this one, so
/// nothing needs ordering into layers and a loop is just memory. The cost is a step's delay for
/// each node a signal passes through.
/// </remarks>
public sealed class Brain
{
    private readonly FrozenDictionary<NodeId, int> indices;
    private readonly NodeId[] ids;
    private readonly NodeKind[] kinds;
    private readonly float[] biases;
    private readonly (int From, int To, float Weight)[] connections;

    private float[] activations;
    private float[] next;

    public Brain(BrainBlueprint blueprint)
    {
        this.indices = blueprint.Nodes.Select((node, index) => (node.Id, index)).ToFrozenDictionary(pair => pair.Id, pair => pair.index);
        this.ids = [.. blueprint.Nodes.Select(node => node.Id)];
        this.kinds = [.. blueprint.Nodes.Select(node => node.Kind)];
        this.biases = [.. blueprint.Nodes.Select(node => node.Bias)];
        this.connections = [.. blueprint.Connections.Select(connection => (this.indices[connection.From], this.indices[connection.To], connection.Weight))];

        this.activations = new float[this.biases.Length];
        this.next = new float[this.biases.Length];

        // Once straight away, so a newborn's outputs are what its brain says rather than all zero
        // until its first step comes round.
        Step();
    }

    /// <summary>
    /// What a node last output, from -1 to 1.
    /// </summary>
    public float this[NodeId id] => this.activations[this.indices[id]];

    /// <summary>
    /// Sets what an input node reads, for the next step to see.
    /// </summary>
    public void SetInput(NodeId id, float value) => this.activations[this.indices[id]] = value;

    /// <summary>
    /// Every connection, with the weight it has now.
    /// </summary>
    public IEnumerable<ConnectionGene> Connections
        => this.connections.Select(connection => new ConnectionGene(this.ids[connection.From], this.ids[connection.To], connection.Weight));

    public void Step()
    {
        for (var i = 0; i < this.next.Length; i++) this.next[i] = this.biases[i];

        foreach (var (from, to, weight) in this.connections) this.next[to] += weight * this.activations[from];

        for (var i = 0; i < this.next.Length; i++)
        {
            // An input holds whatever it was last set to; everything else is squashed.
            this.next[i] = this.kinds[i] is NodeKind.Input ? this.activations[i] : float.Tanh(this.next[i]);
        }

        (this.activations, this.next) = (this.next, this.activations);
    }
}
