using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

public enum NodeKind { Input, Hidden, Output }

/// <summary>
/// One node as inherited: what kind it is, and the bias it is born with.
/// </summary>
public sealed record NodeGene(NodeId Id, NodeKind Kind, float Bias);

/// <summary>
/// One connection as inherited: the weight it is born with. A connection that isn't listed has a
/// weight of zero.
/// </summary>
public sealed record ConnectionGene(NodeId From, NodeId To, float Weight);

/// <summary>
/// The brain a sabpole is born with: its nodes, how they're connected, and the weights at birth.
/// </summary>
/// <remarks>
/// Part of the genome, so it never changes during a life. What learning changes is the running
/// <see cref="Brain"/> built from it.
/// </remarks>
public sealed class BrainBlueprint(ImmutableArray<NodeGene> nodes, ImmutableArray<ConnectionGene> connections)
{
    public ImmutableArray<NodeGene> Nodes { get; } = nodes;
    public ImmutableArray<ConnectionGene> Connections { get; } = connections;

    /// <summary>
    /// The brain the founders are born with: every input and output, a few hidden nodes between
    /// them, and every connection there at a weight of zero.
    /// </summary>
    /// <remarks>
    /// Every input feeds every hidden node, every hidden node feeds every hidden node (itself
    /// included) and every output, and nothing else is connected. Since every founder has the same
    /// connections, every brain has the same topology, and crossing them is just matching IDs.
    ///
    /// The one non-zero value is thrust's bias, set so that the push it gives exactly balances the
    /// water's drag at <see cref="WorldRules.StartingSwimSpeed"/>. So the founders swim straight
    /// ahead at a steady speed, paying no attention to anything, and every willingness sits at
    /// average, until mutation moves the weights away from zero.
    /// </remarks>
    public static BrainBlueprint Starting { get; } = CreateStarting();

    private const int StartingHiddenCount = 4;

    private static BrainBlueprint CreateStarting()
    {
        ImmutableArray<NodeId> hidden = [.. Enumerable.Range(0, StartingHiddenCount).Select(i => new NodeId($"hidden{i}"))];

        ImmutableArray<NodeGene> nodes =
        [
            .. Inputs.All.Select(id => new NodeGene(id, NodeKind.Input, 0)),
            .. hidden.Select(id => new NodeGene(id, NodeKind.Hidden, 0)),
            .. Outputs.All.Select(id => new NodeGene(id, NodeKind.Output, id == Outputs.Thrust ? startingThrustBias : 0)),
        ];

        // Inputs only reach the hidden nodes; hidden nodes reach everything but the inputs.
        var connections = from source in Inputs.All.Concat(hidden)
                          from target in hidden.Concat(Outputs.All)
                          where !Inputs.All.Contains(source) || hidden.Contains(target)
                          select new ConnectionGene(source, target, 0);

        return new(nodes, [.. connections]);
    }

    private static float startingThrustBias
        => float.Atanh(WorldRules.StartingSwimSpeed * WorldRules.WaterDrag / WorldRules.MaxSwimAcceleration);

    /// <summary>
    /// A child's blueprint: every bias and weight the midpoint of its parents', then mutated.
    /// </summary>
    /// <remarks>
    /// Matched by ID, with a connection only one parent has counting as zero in the other. Nodes
    /// only one parent has - which takes a split, and nothing splits yet - are taken as they are.
    ///
    /// Fully blended, for the same reason scalar genes are: see <see cref="Genome.Cross"/>.
    /// </remarks>
    public static BrainBlueprint Cross(BrainBlueprint mother, BrainBlueprint father)
    {
        var fatherNodes = father.Nodes.ToDictionary(node => node.Id);
        var motherNodeIds = mother.Nodes.Select(node => node.Id).ToHashSet();

        ImmutableArray<NodeGene> nodes =
        [
            .. mother.Nodes.Select(node => fatherNodes.TryGetValue(node.Id, out var other)
                ? node with { Bias = (node.Bias + other.Bias) / 2 }
                : node),
            .. father.Nodes.Where(node => !motherNodeIds.Contains(node.Id)),
        ];

        var motherWeights = mother.Connections.ToDictionary(connection => (connection.From, connection.To), connection => connection.Weight);
        var fatherWeights = father.Connections.ToDictionary(connection => (connection.From, connection.To), connection => connection.Weight);

        ImmutableArray<ConnectionGene> connections =
        [
            .. motherWeights.Keys.Union(fatherWeights.Keys).Select(key => new ConnectionGene(
                key.From,
                key.To,
                (motherWeights.GetValueOrDefault(key) + fatherWeights.GetValueOrDefault(key)) / 2)),
        ];

        return new BrainBlueprint(nodes, connections).Mutated();
    }

    /// <summary>
    /// The same blueprint with a little noise on every bias and weight.
    /// </summary>
    private BrainBlueprint Mutated()
        => new(
            [.. Nodes.Select(node => node with { Bias = node.Bias + Mutation() })],
            [.. Connections.Select(connection => connection with { Weight = connection.Weight + Mutation() })]);

    private static float Mutation() => Randomness.NextGaussian() * FixedForNow.BrainMutationSize;
}
