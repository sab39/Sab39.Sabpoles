using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

// Matching two blueprints up, to cross them or see how different they are.
public sealed partial class BrainBlueprint
{
    /// <summary>
    /// A neuron, eye or cone that only one of two blueprints has split, or null if there isn't one.
    /// </summary>
    /// <remarks>
    /// Eyes before cones, so that by the time it gets to cones they're in the same eyes.
    /// </remarks>
    private static (NeuronId Id, NeuronNameKind Kind, bool IsSplitInFirst)? OneSidedSplit(BrainBlueprint first, BrainBlueprint second)
    {
        static NeuronId? splitIn(IEnumerable<NeuronId> split, IEnumerable<NeuronId> whole)
        {
            var others = split.ToHashSet();

            foreach (var id in whole)
            {
                if (!others.Contains(id) && others.Any(other => other.IsSplitFrom(id))) return id;
            }

            return null;
        }

        return splitIn(first.Hidden, second.Hidden) is { } a ? (a, NeuronNameKind.Hidden, true)
            : splitIn(second.Hidden, first.Hidden) is { } b ? (b, NeuronNameKind.Hidden, false)
            : splitIn(first.eyeIds, second.eyeIds) is { } c ? (c, NeuronNameKind.Eye, true)
            : splitIn(second.eyeIds, first.eyeIds) is { } d ? (d, NeuronNameKind.Eye, false)
            : splitIn(first.coneIds, second.coneIds) is { } e ? (e, NeuronNameKind.Sensor, true)
            : splitIn(second.coneIds, first.coneIds) is { } f ? (f, NeuronNameKind.Sensor, false)
            : null;
    }

    private IEnumerable<NeuronId> eyeIds => Eyes.Select(eye => eye.Id);

    private IEnumerable<NeuronId> coneIds => Eyes.SelectMany(eye => eye.Cones.Select(eye.IdOf));

    /// <summary>
    /// The same blueprint with every cone's hue as it is for a child of another hue: see
    /// <see cref="ConeGene.Shifted"/>.
    /// </summary>
    public BrainBlueprint WithConesShifted(float parentHue, float childHue)
        => new(Hidden, Connections, [.. Eyes.Select(eye => eye.WithCones([.. eye.Cones.Select(cone => cone.Shifted(parentHue, childHue))]))]);

    /// <summary>
    /// Two blueprints with no split only one of them has: each is either made in the other as well or
    /// merged back in the one, as <paramref name="keep"/> says, given whether it's the first that has it.
    /// </summary>
    /// <remarks>
    /// Splitting and merging both leave behaviour as it was, so either way each is still the brain it
    /// was, just laid out to match the other. A neuron split more than once is gone through a split
    /// at a time. They can still have other neurons and connections the other doesn't.
    /// </remarks>
    private static (BrainBlueprint First, BrainBlueprint Second) LinedUp(BrainBlueprint first, BrainBlueprint second, Func<bool, bool> keep)
    {
        while (OneSidedSplit(first, second) is var (id, kind, isSplitInFirst))
        {
            // Splitting is done to the one that hasn't, and merging to the one that has.
            var isKept = keep(isSplitInFirst);
            var changed = isKept == isSplitInFirst ? second : first;

            changed = (isKept, kind) switch
            {
                (true, NeuronNameKind.Eye) => changed.SplitEye(id),
                (false, NeuronNameKind.Eye) => changed.MergeEye(id),
                (true, NeuronNameKind.Sensor) => changed.SplitCone(id),
                (false, NeuronNameKind.Sensor) => changed.MergeCone(id),
                (true, _) => changed.SplitNeuron(id),
                (false, _) => changed.MergeNeuron(id),
            };

            if (isKept == isSplitInFirst) second = changed; else first = changed;
        }

        return (first, second);
    }

    /// <summary>
    /// A child's blueprint: its parents' with their structures combined, every weight and plasticity
    /// both have the midpoint of theirs and every eye crossed gene by gene, then mutated.
    /// </summary>
    /// <remarks>
    /// Any two parents can be crossed, however different. Each thing that only one has is either kept
    /// just as that parent has it, or not at all, as <paramref name="keep"/> says: see
    /// <see cref="Genome.Cross"/>.
    ///
    /// - If a split is kept, the other
    ///   parent counts as if it had made the same split; not, the one with the split counts as if its
    ///   halves were merged back into one.
    /// - A neuron is kept or not along with its connections. It replaced a connection when it formed, and its name says which, so that goes with it:
    ///   the child has the one or the other, rather than both or neither.
    /// - A connection on its own is kept or not by itself.
    ///
    /// All of that is provisional: see the open decisions in Docs/WIP/brains.md.
    ///
    /// Weights are fully blended, for the same reason scalar genes are: see
    /// <see cref="GeneSet.Cross"/>. Eye genes inherit as scalar genes do, each with its own dimorphism
    /// gene. The parents' cones should already be shifted for the child's own hue, by
    /// <see cref="WithConesShifted"/>; <paramref name="ownHue"/> is for any new ones. Everything mutates
    /// less, and less often, the lower <paramref name="mutability"/> is.
    /// </remarks>
    public static BrainBlueprint Cross(World world, BrainBlueprint mother, BrainBlueprint father, float ownHue, Func<bool> keep, float mutability)
    {
        (mother, father) = LinedUp(mother, father, _ => keep());

        var eyes = CrossEyes(world, mother, father, keep, mutability);

        // Which parent says whether each connection that a neuron replaced is there.
        Dictionary<(NeuronId From, NeuronId To), BrainBlueprint> deciding = [];

        // Halves of the same neuron go together, since they formed as one.
        HashSet<NeuronId> hidden = [.. mother.Hidden.Intersect(father.Hidden)];
        foreach (var (parent, other) in new[] { (mother, father), (father, mother) })
        {
            foreach (var family in parent.Hidden.Except(other.Hidden).GroupBy(neuron => neuron.Root))
            {
                var isKept = keep();
                if (isKept) hidden.UnionWith(family);
                if (family.Key.FormedOn is { } replaced) deciding.TryAdd(replaced, isKept ? parent : other);
            }
        }

        HashSet<NeuronId> shared = [.. mother.Neurons.Intersect(father.Neurons)];
        HashSet<NeuronId> present = [.. Inputs.BuiltIn, .. eyes.SelectMany(eye => eye.Sensors), .. hidden, .. Outputs.All];

        List<ConnectionGene> connections = [];
        foreach (var (key, fromMother, fromFather) in Matched(mother, father))
        {
            if (!present.Contains(key.From) || !present.Contains(key.To)) continue;

            if (fromMother is not null && fromFather is not null)
            {
                connections.Add(fromMother with
                {
                    Weight = (fromMother.Weight + fromFather.Weight) / 2,
                    Plasticity = (fromMother.Plasticity + fromFather.Plasticity) / 2,
                });
                continue;
            }

            // Part of something only one parent has that's been kept, or decided along with it, or a
            // difference of its own.
            var isKept = !shared.Contains(key.From) || !shared.Contains(key.To)
                || (deciding.TryGetValue(key, out var parent) ? parent == (fromMother is null ? father : mother) : keep());

            if (isKept) connections.Add((fromMother ?? fromFather)!);
        }

        BrainBlueprint combined = new([.. mother.Hidden.Union(father.Hidden).Where(hidden.Contains)], [.. connections], eyes);

        return combined.Mutated(world, mutability).WithStructuralMutations(world, ownHue, mutability).WithoutDisconnected();
    }

    /// <summary>
    /// How much only the first of two blueprints has, and only the second: every split, hidden neuron, eye's
    /// rods and cone, and connection that crossing them would have to decide whether to keep.
    /// </summary>
    /// <remarks>
    /// Not the connections that go with a neuron only one has, or the one it replaced, since those are
    /// decided along with it.
    /// </remarks>
    public static (int First, int Second) OnlyIn(BrainBlueprint first, BrainBlueprint second)
    {
        var (inFirst, inSecond) = (0, 0);

        var (a, b) = LinedUp(first, second, isInFirst =>
        {
            if (isInFirst) inFirst++; else inSecond++;
            return true;
        });

        List<NeuronId> firstHidden = [.. a.Hidden.Except(b.Hidden)];
        List<NeuronId> secondHidden = [.. b.Hidden.Except(a.Hidden)];
        inFirst += firstHidden.Count;
        inSecond += secondHidden.Count;

        foreach (var id in a.eyeIds.Union(b.eyeIds))
        {
            var inA = a.Eyes.FirstOrDefault(eye => eye.Id == id);
            var inB = b.Eyes.FirstOrDefault(eye => eye.Id == id);
            var only = inA is not null && inB is not null ? EyeGene.OnlyIn(inA, inB) : (inA?.Sensors.Length ?? 0, inB?.Sensors.Length ?? 0);

            inFirst += only.Item1;
            inSecond += only.Item2;
        }

        HashSet<NeuronId> shared = [.. a.Neurons.Intersect(b.Neurons)];
        HashSet<(NeuronId From, NeuronId To)?> replaced = [.. firstHidden.Concat(secondHidden).Select(neuron => neuron.FormedOn)];

        foreach (var (key, fromFirst, fromSecond) in Matched(a, b))
        {
            if (!shared.Contains(key.From) || !shared.Contains(key.To) || replaced.Contains(key)) continue;

            if (fromSecond is null) inFirst++;
            if (fromFirst is null) inSecond++;
        }

        return (inFirst, inSecond);
    }

    /// <remarks>
    /// An eye both have is never lost in crossing. If they've nothing in common in it and the child would
    /// get neither's rods or cones, it gets the eye whole from one of them, picked at random.
    /// </remarks>
    private static ImmutableArray<EyeGene> CrossEyes(World world, BrainBlueprint mother, BrainBlueprint father, Func<bool> keep, float mutability)
    {
        List<EyeGene> eyes = [];
        foreach (var id in mother.eyeIds.Union(father.eyeIds))
        {
            var fromMother = mother.Eyes.FirstOrDefault(eye => eye.Id == id);
            var fromFather = father.Eyes.FirstOrDefault(eye => eye.Id == id);

            if (fromMother is not null && fromFather is not null)
            {
                var crossed = EyeGene.Cross(world, fromMother, fromFather, keep, mutability);
                eyes.Add(crossed.Sensors.IsEmpty ? world.Randomness.Pick([fromMother, fromFather]) : crossed);
            }
            else if (keep())
            {
                eyes.Add((fromMother ?? fromFather)!);
            }
        }

        return [.. eyes];
    }

    /// <summary>
    /// Two blueprints' connections matched up, with null for whichever doesn't have one the other
    /// does.
    /// </summary>
    private static IEnumerable<((NeuronId From, NeuronId To) Key, ConnectionGene? First, ConnectionGene? Second)> Matched(BrainBlueprint first, BrainBlueprint second)
    {
        var seconds = second.Connections.ToDictionary(connection => (connection.From, connection.To));

        foreach (var connection in first.Connections)
        {
            var key = (connection.From, connection.To);
            yield return (key, connection, seconds.GetValueOrDefault(key));
            seconds.Remove(key);
        }

        foreach (var connection in second.Connections)
        {
            var key = (connection.From, connection.To);
            if (seconds.ContainsKey(key)) yield return (key, null, connection);
        }
    }

    /// <summary>
    /// The same blueprint with a little noise on every weight and plasticity that's <see cref="Live"/>.
    /// </summary>
    /// <remarks>
    /// Eye genes are mutated as they're crossed, so they aren't touched here.
    /// </remarks>
    private BrainBlueprint Mutated(World world, float mutability)
    {
        var live = Live(world).Connections.Select(connection => (connection.From, connection.To)).ToHashSet();

        return new(
            Hidden,
            [
                .. Connections.Select(connection => !live.Contains((connection.From, connection.To)) ? connection : connection with
                {
                    Weight = connection.Weight + (world.Randomness.NextGaussian() * world.FixedForNow.BrainMutationSize * mutability),
                    Plasticity = float.Max(0, connection.Plasticity + (world.Randomness.NextGaussian() * world.FixedForNow.PlasticityMutationSize * mutability)),
                }),
            ],
            Eyes);
    }

    /// <summary>
    /// How different each inherited number is from another blueprint's: each weight from 0 for the
    /// same to 1 for 2 or more apart, and each eye gene scaled by its range. Anything only one has
    /// counts as <see cref="FixedForNow.StructuralDifference"/> more than if the other had it at zero.
    /// </summary>
    /// <remarks>
    /// 2 apart being the width of the range that matters most to a tanh. Lined up keeping every
    /// split, so a split only one has counts as the other having made it too, which is no difference
    /// at all until the halves drift apart. A neuron only one has counts by its connections, and by
    /// the one it replaced. Plasticity doesn't count, and nor does anything that isn't <see cref="Live"/>.
    /// </remarks>
    public IEnumerable<float> Differences(World world, BrainBlueprint other)
    {
        static float apart(float difference) => float.Min(1, float.Abs(difference) / 2);

        var (first, second) = LinedUp(Live(world), other.Live(world), _ => true);
        var otherEyes = second.Eyes.ToDictionary(eye => eye.Id);

        var weights = Matched(first, second).Select(pair => (pair.First, pair.Second) switch
        {
            ({ } a, { } b) => apart(a.Weight - b.Weight),
            var (a, b) => world.FixedForNow.StructuralDifference + apart((a ?? b)!.Weight),
        });

        var shared = first.Eyes.Where(eye => otherEyes.ContainsKey(eye.Id)).ToList();
        var unmatched = first.Eyes.Length + second.Eyes.Length - (2 * shared.Count);

        return
        [
            .. weights,
            .. shared.SelectMany(eye => eye.Differences(world, otherEyes[eye.Id])),
            .. Enumerable.Repeat(world.FixedForNow.StructuralDifference, unmatched),
        ];
    }
}
