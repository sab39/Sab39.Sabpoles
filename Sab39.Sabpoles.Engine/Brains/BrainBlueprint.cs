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
/// The brain a sabpole is born with: its nodes, how they're connected, the weights at birth, and
/// the eyes that feed it.
/// </summary>
/// <remarks>
/// Part of the genome, so it never changes during a life. What learning changes is the running
/// <see cref="Brain"/> built from it.
///
/// Each eye is an input node, with genes of its own (see <see cref="EyeGene"/>), so the eyes are
/// here rather than among the genome's scalar genes: they split, line up and cross along with the
/// nodes they feed. Eyes and nodes are both kept in the order they're drawn, a split putting its
/// halves where the original was.
/// </remarks>
public sealed class BrainBlueprint(ImmutableArray<NodeGene> nodes, ImmutableArray<ConnectionGene> connections, ImmutableArray<EyeGene> eyes)
{
    public ImmutableArray<NodeGene> Nodes { get; } = nodes;
    public ImmutableArray<ConnectionGene> Connections { get; } = connections;
    public ImmutableArray<EyeGene> Eyes { get; } = eyes;

    /// <summary>
    /// The brain the founders are born with: every input and output, a few hidden nodes between
    /// them, and every connection there, almost all at a weight of zero.
    /// </summary>
    /// <remarks>
    /// Every input feeds every hidden node, every hidden node feeds every hidden node (itself
    /// included) and every output, and nothing else is connected. Splits keep it that way, so
    /// every brain is fully connected and lining two up is just matching IDs.
    ///
    /// Three of the hidden nodes start out different from the rest, so that the starting brain is
    /// seven lines when drawn.
    ///
    /// The second hidden node drives thrust, its bias set so that the push it gives exactly
    /// balances the water's drag at <see cref="WorldRules.StartingSwimSpeed"/>. So the founders
    /// swim ahead at a steady speed, and every willingness sits at average, until mutation and
    /// learning move the weights away from zero.
    ///
    /// The third steers towards whichever eye sees more - plants and sabpoles alike - so that a
    /// founder tends to follow food rather than swim straight off its island.
    ///
    /// The first routes energy to satisfaction, so that even the founders learn something
    /// meaningful: being fed keeps whatever they just changed, and the hungrier they get the less
    /// they keep. Its bias offsets energy's -1 for empty, so an empty sabpole is merely
    /// unsatisfied rather than dissatisfied: dissatisfaction costs energy to learn from, and a
    /// starving sabpole has none to spare. Satisfaction is about 0.43 at half full and 0.52 when
    /// full, so half full is almost as satisfying as full.
    ///
    /// The two side eyes are alike but for which side each is turned to, with cones tuned to the
    /// plants' green and no rods. A third looks straight ahead with cones tuned to the founders' own
    /// violet, so it sees other sabpoles and not plants. It feeds the thrust node a little, so a
    /// founder swims a bit faster towards another it sees ahead; turning towards one is for
    /// evolution and learning to find.
    ///
    /// Built afresh each time rather than kept, since it depends on rules that a run can change.
    /// </remarks>
    public static BrainBlueprint Starting => CreateStarting();

    private const int StartingHiddenCount = 4;

    private const float StartingEnergyToHidden = 1;
    private const float StartingSatisfactionHiddenBias = 1;
    private const float StartingHiddenToSatisfaction = 0.6f;

    private const float StartingHiddenToThrust = 1;

    // Seeing another sabpole close and dead ahead with the forward eye takes the founders from 5
    // to about 6.2 units a second.
    private const float StartingForwardEyeToThrust = 0.5f;

    // The right eye seeing more pushes the steering node up, and the left down; positive turn is
    // clockwise on screen, which is to the right.
    private const float StartingEyeToSteering = 1;
    private const float StartingSteeringToTurn = 1;

    private static BrainBlueprint CreateStarting()
    {
        ImmutableArray<NodeId> hidden = [.. Enumerable.Range(1, StartingHiddenCount).Select(i => new NodeId($"hidden{i}"))];
        var satisfactionHidden = hidden[0];
        var thrustHidden = hidden[1];
        var steeringHidden = hidden[2];

        float startingWeight(NodeId source, NodeId target)
            => (source, target) switch
            {
                _ when source == Inputs.Energy && target == satisfactionHidden => StartingEnergyToHidden,
                _ when source == satisfactionHidden && target == Outputs.Satisfaction => StartingHiddenToSatisfaction,
                _ when source == thrustHidden && target == Outputs.Thrust => StartingHiddenToThrust,
                _ when source == Inputs.ForwardEye && target == thrustHidden => StartingForwardEyeToThrust,
                _ when source == Inputs.LeftEye && target == steeringHidden => -StartingEyeToSteering,
                _ when source == Inputs.RightEye && target == steeringHidden => StartingEyeToSteering,
                _ when source == steeringHidden && target == Outputs.Turn => StartingSteeringToTurn,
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

        ImmutableArray<EyeGene> eyes =
        [
            StartingEye(Inputs.LeftEye, -WorldRules.FounderEyeTurn, WorldRules.PlantHue),
            StartingEye(Inputs.RightEye, WorldRules.FounderEyeTurn, WorldRules.PlantHue),
            StartingEye(Inputs.ForwardEye, 0, WorldRules.FounderHue),
        ];

        return new(nodes, [.. connections], eyes);
    }

    private static EyeGene StartingEye(NodeId id, float direction, float coneHue)
        => new(id, EyeGenes.Set.Create(gene => gene switch
        {
            _ when gene == EyeGenes.Direction => direction,
            _ when gene == EyeGenes.FieldOfView => WorldRules.FounderEyeFieldOfView,
            _ when gene == EyeGenes.Range => WorldRules.FounderSightRange,
            _ when gene == EyeGenes.Rods => 0,
            _ when gene == EyeGenes.Cones => 1,
            _ when gene == EyeGenes.ConeHue => coneHue,
            _ when gene == EyeGenes.ConeHueWidth => WorldRules.FounderConeHueWidth,
            _ when EyeGenes.Set.IsDimorphism(gene) => 0.5f,
            _ => throw new InvalidOperationException($"No founding value for {gene.Name}."),
        }));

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

    // Splitting and merging.

    /// <summary>
    /// The same blueprint with a hidden node or an eye split in two, behaving exactly as before.
    /// </summary>
    /// <remarks>
    /// The two halves of a hidden node have its bias and everything that went into it, and each
    /// passes on half of what it did, to the same places - itself and its other half included - so
    /// between them they pass on just what it did.
    ///
    /// The two halves of an eye are the same eye seeing half as much (see
    /// <see cref="EyeGene.Halved"/>), so each passes on what it sees at the full weight instead.
    /// </remarks>
    public BrainBlueprint Split(NodeId id)
    {
        var kind = Nodes.First(node => node.Id == id).Kind;
        var (first, second) = id.Halves;
        var outgoingShare = kind is NodeKind.Input ? 1 : 0.5f;

        IEnumerable<NodeId> ends(NodeId end) => end == id ? [first, second] : [end];
        IEnumerable<NodeGene> splitNode(NodeGene node) => node.Id == id ? [node with { Id = first }, node with { Id = second }] : [node];
        IEnumerable<EyeGene> splitEye(EyeGene eye) => eye.Id == id ? [eye.Halved(first), eye.Halved(second)] : [eye];

        var connections = from connection in Connections
                          from source in ends(connection.From)
                          from target in ends(connection.To)
                          select new ConnectionGene(source, target, connection.From == id ? connection.Weight * outgoingShare : connection.Weight);

        return new([.. Nodes.SelectMany(splitNode)], [.. connections], [.. Eyes.SelectMany(splitEye)]);
    }

    /// <summary>
    /// The same blueprint with the two halves of a split node or eye made one again, the reverse of
    /// <see cref="Split"/>.
    /// </summary>
    /// <remarks>
    /// The merged node's bias, and everything going into it, is the average of the halves'. What
    /// comes out of it is what the halves passed on between them, added together, or for an eye,
    /// which adds together what its halves saw instead, the average. So merging halves that are
    /// still as they were split gives back exactly what was split.
    /// </remarks>
    private BrainBlueprint Merge(NodeId id, NodeKind kind)
    {
        var (first, second) = id.Halves;
        var isEye = kind is NodeKind.Input;

        NodeId merged(NodeId end) => end == first || end == second ? id : end;

        var bias = (Nodes.First(node => node.Id == first).Bias + Nodes.First(node => node.Id == second).Bias) / 2;
        var nodes = Nodes
            .Where(node => node.Id != second)
            .Select(node => node.Id == first ? node with { Id = id, Bias = bias } : node);

        // A connection either half doesn't have counts as zero, so these divide by two whether or
        // not both are there.
        var connections = from connection in Connections
                          group connection.Weight by (From: merged(connection.From), To: merged(connection.To)) into weights
                          let intoBoth = weights.Key.To == id ? 2 : 1
                          let outOfBoth = isEye && weights.Key.From == id ? 2 : 1
                          select new ConnectionGene(weights.Key.From, weights.Key.To, weights.Sum() / (intoBoth * outOfBoth));

        var eyes = Eyes;
        if (isEye)
        {
            var mergedEye = EyeGene.Merged(id, Eyes.First(eye => eye.Id == first), Eyes.First(eye => eye.Id == second));
            eyes = [.. Eyes.Where(eye => eye.Id != second).Select(eye => eye.Id == first ? mergedEye : eye)];
        }

        return new([.. nodes], [.. connections], eyes);
    }

    // Lining two blueprints up.

    /// <summary>
    /// Whether two blueprints are near enough in structure to have a child: whether every node or
    /// eye has split at most once between them.
    /// </summary>
    public static bool AreCompatible(BrainBlueprint first, BrainBlueprint second) => OneSidedSplits(first, second) is not null;

    /// <summary>
    /// The splits only one of two blueprints has, and which one has each, or null if they're too far
    /// apart to line up: every node in either has to be in the other too, split in two there, or one
    /// half of a node there.
    /// </summary>
    private static List<(NodeId Id, NodeKind Kind, bool SplitInFirst)>? OneSidedSplits(BrainBlueprint first, BrainBlueprint second)
    {
        List<(NodeId Id, NodeKind Kind, bool SplitInFirst)> splits = [];

        IEnumerable<NodeId> halvesOf(NodeGene node)
        {
            var (a, b) = node.Id.Halves;
            return [a, b];
        }

        bool linesUp(BrainBlueprint one, BrainBlueprint other, bool splitInFirst)
        {
            var otherIds = other.Nodes.Select(node => node.Id).ToHashSet();
            var halvesInOther = other.Nodes.SelectMany(halvesOf).ToHashSet();

            foreach (var node in one.Nodes)
            {
                if (otherIds.Contains(node.Id) || halvesInOther.Contains(node.Id)) continue;

                var (a, b) = node.Id.Halves;
                if (!otherIds.Contains(a) || !otherIds.Contains(b)) return false;

                splits.Add((node.Id, node.Kind, splitInFirst));
            }

            return true;
        }

        return linesUp(first, second, splitInFirst: false) && linesUp(second, first, splitInFirst: true) ? splits : null;
    }

    /// <summary>
    /// Two compatible blueprints brought to the same nodes and eyes: each split only one has either
    /// made in the other as well or merged back in the one, as <paramref name="keep"/> says.
    /// </summary>
    /// <remarks>
    /// Splitting and merging both leave behaviour as it was, so either way each is still the brain
    /// it was, just laid out to match the other.
    /// </remarks>
    private static (BrainBlueprint First, BrainBlueprint Second) LinedUp(BrainBlueprint first, BrainBlueprint second, Func<bool> keep)
    {
        var splits = OneSidedSplits(first, second) ?? throw new InvalidOperationException("Too far apart in structure to line up.");

        foreach (var (id, kind, splitInFirst) in splits)
        {
            if (keep())
            {
                if (splitInFirst) second = second.Split(id); else first = first.Split(id);
            }
            else
            {
                if (splitInFirst) first = first.Merge(id, kind); else second = second.Merge(id, kind);
            }
        }

        return (first, second);
    }

    // Children.

    /// <summary>
    /// A child's blueprint: its parents' lined up, every bias and weight the midpoint of theirs and
    /// every eye crossed gene by gene, then mutated, and now and then a hidden node or an eye split.
    /// </summary>
    /// <remarks>
    /// The parents have to be compatible (see <see cref="AreCompatible"/>). A split only one has is
    /// kept or not at random, as <see cref="FixedForNow.OneSidedSplitKeptChance"/> says: kept, the
    /// other parent counts as if it had made the same split; not, the one with the split counts as
    /// if its halves were merged back into one.
    ///
    /// Biases and weights are fully blended, for the same reason scalar genes are: see
    /// <see cref="GeneSet.Cross"/>. Eye genes inherit as scalar genes do, each with its own
    /// dimorphism gene.
    ///
    /// A new split is made after mutation, so its two halves are born the same.
    /// </remarks>
    public static BrainBlueprint Cross(BrainBlueprint mother, BrainBlueprint father)
    {
        (mother, father) = LinedUp(mother, father, () => Randomness.Chance(FixedForNow.OneSidedSplitKeptChance));

        var fatherBiases = father.Nodes.ToDictionary(node => node.Id, node => node.Bias);
        var fatherEyes = father.Eyes.ToDictionary(eye => eye.Id);

        var motherWeights = mother.Connections.ToDictionary(connection => (connection.From, connection.To), connection => connection.Weight);
        var fatherWeights = father.Connections.ToDictionary(connection => (connection.From, connection.To), connection => connection.Weight);

        ImmutableArray<ConnectionGene> connections =
        [
            .. motherWeights.Keys.Union(fatherWeights.Keys).Select(key => new ConnectionGene(
                key.From,
                key.To,
                (motherWeights.GetValueOrDefault(key) + fatherWeights.GetValueOrDefault(key)) / 2)),
        ];

        BrainBlueprint blended = new(
            [.. mother.Nodes.Select(node => node with { Bias = (node.Bias + fatherBiases[node.Id]) / 2 })],
            connections,
            [.. mother.Eyes.Select(eye => EyeGene.Cross(eye, fatherEyes[eye.Id]))]);

        return blended.Mutated().WithNewSplits();
    }

    /// <summary>
    /// The same blueprint with a little noise on every bias and weight.
    /// </summary>
    /// <remarks>
    /// Eye genes are mutated as they're crossed, so they aren't touched here.
    /// </remarks>
    private BrainBlueprint Mutated()
        => new(
            [.. Nodes.Select(node => node with { Bias = node.Bias + Mutation() })],
            [.. Connections.Select(connection => connection with { Weight = connection.Weight + Mutation() })],
            Eyes);

    private static float Mutation() => Randomness.NextGaussian() * FixedForNow.BrainMutationSize;

    /// <summary>
    /// The same blueprint, with the rare chances of a hidden node split and an eye split each
    /// taken: see <see cref="FixedForNow.NeuronSplitChance"/> and
    /// <see cref="FixedForNow.EyeSplitChance"/>.
    /// </summary>
    private BrainBlueprint WithNewSplits()
    {
        var result = this;

        List<NodeId> hidden = [.. Nodes.Where(node => node.Kind is NodeKind.Hidden).Select(node => node.Id)];
        if (Randomness.Chance(FixedForNow.NeuronSplitChance) && hidden.Count > 0) result = result.Split(Randomness.Pick(hidden));

        if (Randomness.Chance(FixedForNow.EyeSplitChance) && Eyes.Length > 0) result = result.Split(Randomness.Pick(Eyes).Id);

        return result;
    }

    /// <summary>
    /// How different each inherited number is from a compatible blueprint's, one value per number:
    /// each bias and weight from 0 for the same to 1 for 2 or more apart, and each eye gene scaled
    /// by its range.
    /// </summary>
    /// <remarks>
    /// 2 apart being the width of the range that matters most to a tanh. Lined up keeping every
    /// split, so a split only one has counts as the other having made it too. A connection only one
    /// has counts as zero in the other.
    /// </remarks>
    public IEnumerable<float> Differences(BrainBlueprint other)
    {
        float difference(float a, float b) => float.Min(1, float.Abs(a - b) / 2);

        var (first, second) = LinedUp(this, other, () => true);

        var otherBiases = second.Nodes.ToDictionary(node => node.Id, node => node.Bias);
        var otherEyes = second.Eyes.ToDictionary(eye => eye.Id);

        var weights = first.Connections.ToDictionary(connection => (connection.From, connection.To), connection => connection.Weight);
        var otherWeights = second.Connections.ToDictionary(connection => (connection.From, connection.To), connection => connection.Weight);

        return
        [
            .. first.Nodes.Select(node => difference(node.Bias, otherBiases[node.Id])),
            .. weights.Keys.Union(otherWeights.Keys).Select(key => difference(weights.GetValueOrDefault(key), otherWeights.GetValueOrDefault(key))),
            .. first.Eyes.SelectMany(eye => eye.Differences(otherEyes[eye.Id])),
        ];
    }
}
