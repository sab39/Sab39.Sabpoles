using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

// Matching two blueprints up, to cross them or see how different they are.
public sealed partial class BrainBlueprint
{
    /// <summary>
    /// A neuron or eye that only one of two blueprints has split, or null if there isn't one.
    /// </summary>
    private static (NeuronId Id, bool IsEye, bool IsSplitInFirst)? OneSidedSplit(BrainBlueprint first, BrainBlueprint second)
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

        return splitIn(first.Hidden, second.Hidden) is { } a ? (a, false, true)
            : splitIn(second.Hidden, first.Hidden) is { } b ? (b, false, false)
            : splitIn(first.eyeIds, second.eyeIds) is { } c ? (c, true, true)
            : splitIn(second.eyeIds, first.eyeIds) is { } d ? (d, true, false)
            : null;
    }

    private IEnumerable<NeuronId> eyeIds => Eyes.Select(eye => eye.Id);

    /// <summary>
    /// Two blueprints with no split only one of them has: each is either made in the other as well or
    /// merged back in the one, as <paramref name="keep"/> says.
    /// </summary>
    /// <remarks>
    /// Splitting and merging both leave behaviour as it was, so either way each is still the brain it
    /// was, just laid out to match the other. A neuron split more than once is gone through a split
    /// at a time. They can still have other neurons and connections the other doesn't.
    /// </remarks>
    private static (BrainBlueprint First, BrainBlueprint Second) LinedUp(BrainBlueprint first, BrainBlueprint second, Func<bool> keep)
    {
        while (OneSidedSplit(first, second) is var (id, isEye, isSplitInFirst))
        {
            // Splitting is done to the one that hasn't, and merging to the one that has.
            var isKept = keep();
            var changed = isKept == isSplitInFirst ? second : first;

            changed = (isKept, isEye) switch
            {
                (true, true) => changed.SplitEye(id),
                (true, false) => changed.SplitNeuron(id),
                (false, true) => changed.MergeEye(id),
                (false, false) => changed.MergeNeuron(id),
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
    /// just as that parent has it, or not at all, by chance:
    ///
    /// - A split is kept as <see cref="FixedForNow.OneSidedSplitKeptChance"/> says: kept, the other
    ///   parent counts as if it had made the same split; not, the one with the split counts as if its
    ///   halves were merged back into one.
    /// - A neuron is kept, with its connections, as <see cref="FixedForNow.OneSidedStructureKeptChance"/>
    ///   says. It replaced a connection when it formed, and its name says which, so that goes with it:
    ///   the child has the one or the other, rather than both or neither.
    /// - A connection on its own is kept with the same chance.
    ///
    /// All of that is provisional: see the open decisions in Docs/WIP/brains.md.
    ///
    /// Weights are fully blended, for the same reason scalar genes are: see
    /// <see cref="GeneSet.Cross"/>. Eye genes inherit as scalar genes do, each with its own dimorphism
    /// gene.
    /// </remarks>
    public static BrainBlueprint Cross(BrainBlueprint mother, BrainBlueprint father)
    {
        var keep = () => Randomness.Chance(FixedForNow.OneSidedStructureKeptChance);

        (mother, father) = LinedUp(mother, father, () => Randomness.Chance(FixedForNow.OneSidedSplitKeptChance));

        var eyes = CrossEyes(mother, father, keep);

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

        return combined.Mutated().WithStructuralMutations().WithoutDisconnected();
    }

    private static ImmutableArray<EyeGene> CrossEyes(BrainBlueprint mother, BrainBlueprint father, Func<bool> keep)
    {
        List<EyeGene> eyes = [];
        foreach (var id in mother.eyeIds.Union(father.eyeIds))
        {
            var fromMother = mother.Eyes.FirstOrDefault(eye => eye.Id == id);
            var fromFather = father.Eyes.FirstOrDefault(eye => eye.Id == id);

            if (fromMother is not null && fromFather is not null)
            {
                eyes.Add(EyeGene.Cross(fromMother, fromFather, keep));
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
    /// The same blueprint with a little noise on every weight and plasticity.
    /// </summary>
    /// <remarks>
    /// Eye genes are mutated as they're crossed, so they aren't touched here.
    /// </remarks>
    private BrainBlueprint Mutated()
        => new(
            Hidden,
            [
                .. Connections.Select(connection => connection with
                {
                    Weight = connection.Weight + (Randomness.NextGaussian() * FixedForNow.BrainMutationSize),
                    Plasticity = float.Max(0, connection.Plasticity + (Randomness.NextGaussian() * FixedForNow.PlasticityMutationSize)),
                }),
            ],
            Eyes);

    /// <summary>
    /// How different each inherited number is from another blueprint's: each weight from 0 for the
    /// same to 1 for 2 or more apart, and each eye gene scaled by its range. Anything only one has
    /// counts as <see cref="FixedForNow.StructuralDifference"/> more than if the other had it at zero.
    /// </summary>
    /// <remarks>
    /// 2 apart being the width of the range that matters most to a tanh. Lined up keeping every
    /// split, so a split only one has counts as the other having made it too, which is no difference
    /// at all until the halves drift apart. A neuron only one has counts by its connections, and by
    /// the one it replaced. Plasticity doesn't count.
    /// </remarks>
    public IEnumerable<float> Differences(BrainBlueprint other)
    {
        static float apart(float difference) => float.Min(1, float.Abs(difference) / 2);

        var (first, second) = LinedUp(this, other, () => true);
        var otherEyes = second.Eyes.ToDictionary(eye => eye.Id);

        var weights = Matched(first, second).Select(pair => (pair.First, pair.Second) switch
        {
            ({ } a, { } b) => apart(a.Weight - b.Weight),
            var (a, b) => FixedForNow.StructuralDifference + apart((a ?? b)!.Weight),
        });

        var shared = first.Eyes.Where(eye => otherEyes.ContainsKey(eye.Id)).ToList();
        var unmatched = first.Eyes.Length + second.Eyes.Length - (2 * shared.Count);

        return
        [
            .. weights,
            .. shared.SelectMany(eye => eye.Differences(otherEyes[eye.Id])),
            .. Enumerable.Repeat(FixedForNow.StructuralDifference, unmatched),
        ];
    }
}
