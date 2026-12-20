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
    /// them, and every connection there, almost all at a weight of zero.
    /// </summary>
    /// <remarks>
    /// Every input feeds every hidden node, every hidden node feeds every hidden node (itself
    /// included) and every output, and nothing else is connected. Since every founder has the same
    /// connections, every brain has the same topology, and crossing them is just matching IDs.
    ///
    /// Two of the hidden nodes start out different from the rest, so that the starting brain is
    /// three lines when drawn.
    ///
    /// The second hidden node drives thrust, its bias set so that the push it gives exactly
    /// balances the water's drag at <see cref="WorldRules.StartingSwimSpeed"/>. So the founders
    /// swim straight ahead at a steady speed, paying no attention to anything, and every
    /// willingness sits at average, until mutation and learning move the weights away from zero.
    ///
    /// The first routes energy to satisfaction, so that even the founders learn something
    /// meaningful: being fed keeps whatever they just changed, and the hungrier they get the less
    /// they keep. Its bias offsets energy's -1 for empty, so an empty sabpole is merely
    /// unsatisfied rather than dissatisfied: dissatisfaction costs energy to learn from, and a
    /// starving sabpole has none to spare. Satisfaction is about 0.43 at half full and 0.52 when
    /// full, so half full is almost as satisfying as full.
    /// </remarks>
    public static BrainBlueprint Starting { get; } = CreateStarting();

    private const int StartingHiddenCount = 4;

    private const float StartingEnergyToHidden = 1;
    private const float StartingSatisfactionHiddenBias = 1;
    private const float StartingHiddenToSatisfaction = 0.6f;

    private const float StartingHiddenToThrust = 1;

    private static BrainBlueprint CreateStarting()
    {
        ImmutableArray<NodeId> hidden = [.. Enumerable.Range(0, StartingHiddenCount).Select(i => new NodeId($"hidden{i}"))];
        var satisfactionHidden = hidden[0];
        var thrustHidden = hidden[1];

        float startingWeight(NodeId source, NodeId target)
            => (source, target) switch
            {
                _ when source == Inputs.Energy && target == satisfactionHidden => StartingEnergyToHidden,
                _ when source == satisfactionHidden && target == Outputs.Satisfaction => StartingHiddenToSatisfaction,
                _ when source == thrustHidden && target == Outputs.Thrust => StartingHiddenToThrust,
                _ => 0,
            };

        float startingHiddenBias(NodeId id)
            => id == satisfactionHidden ? StartingSatisfactionHiddenBias
                : id == thrustHidden ? startingThrustHiddenBias
                : 0;

        ImmutableArray<NodeGene> nodes =
        [
            .. Inputs.All.Select(id => new NodeGene(id, NodeKind.Input, 0)),
            .. hidden.Select(id => new NodeGene(id, NodeKind.Hidden, startingHiddenBias(id))),
            .. Outputs.All.Select(id => new NodeGene(id, NodeKind.Output, 0)),
        ];

        // Inputs only reach the hidden nodes; hidden nodes reach everything but the inputs.
        var connections = from source in Inputs.All.Concat(hidden)
                          from target in hidden.Concat(Outputs.All)
                          where !Inputs.All.Contains(source) || hidden.Contains(target)
                          select new ConnectionGene(source, target, startingWeight(source, target));

        return new(nodes, [.. connections]);
    }

    /// <summary>
    /// The bias that makes thrust, two tanhs and a weight later, come out at the thrust that holds
    /// <see cref="WorldRules.StartingSwimSpeed"/> against drag with the founders' muscles.
    /// </summary>
    private static float startingThrustHiddenBias
    {
        get
        {
            var acceleration = WorldRules.MaxSwimAcceleration * WorldRules.FounderMuscleStrength;
            var thrust = WorldRules.StartingSwimSpeed * WorldRules.WaterDrag / acceleration;

            return float.Atanh(float.Atanh(thrust) / StartingHiddenToThrust);
        }
    }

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
    /// How different each bias and weight is from the other blueprint's, from 0 for the same to 1
    /// for 2 or more apart, one value per bias and weight.
    /// </summary>
    /// <remarks>
    /// 2 apart being the width of the range that matters most to a tanh. Matched by ID, with a
    /// node or connection only one has counting as zero in the other, as in <see cref="Cross"/>.
    /// </remarks>
    public IEnumerable<float> Differences(BrainBlueprint other)
    {
        float difference(float a, float b) => float.Min(1, float.Abs(a - b) / 2);

        var biases = Nodes.ToDictionary(node => node.Id, node => node.Bias);
        var otherBiases = other.Nodes.ToDictionary(node => node.Id, node => node.Bias);

        var weights = Connections.ToDictionary(connection => (connection.From, connection.To), connection => connection.Weight);
        var otherWeights = other.Connections.ToDictionary(connection => (connection.From, connection.To), connection => connection.Weight);

        return
        [
            .. biases.Keys.Union(otherBiases.Keys).Select(id => difference(biases.GetValueOrDefault(id), otherBiases.GetValueOrDefault(id))),
            .. weights.Keys.Union(otherWeights.Keys).Select(key => difference(weights.GetValueOrDefault(key), otherWeights.GetValueOrDefault(key))),
        ];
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
