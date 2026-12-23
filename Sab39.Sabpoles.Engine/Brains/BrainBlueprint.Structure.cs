using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

// Changing a blueprint's structure: splitting and merging, forming neurons, and adding and dropping
// connections.
public sealed partial class BrainBlueprint
{
    /// <summary>
    /// The same blueprint with a hidden neuron split in two, behaving exactly as before.
    /// </summary>
    /// <remarks>
    /// Everything that went into it goes into each half, and each passes on half of what it did, to
    /// the same places - itself and its other half included - so between them they pass on just what
    /// it did.
    /// </remarks>
    private BrainBlueprint SplitNeuron(NeuronId id)
    {
        var (first, second) = id.Halves;

        IEnumerable<NeuronId> ends(NeuronId end) => end == id ? [first, second] : [end];

        var connections = from connection in Connections
                          from source in ends(connection.From)
                          from target in ends(connection.To)
                          select connection with
                          {
                              From = source,
                              To = target,
                              Weight = connection.From == id ? connection.Weight / 2 : connection.Weight,
                          };

        return new([.. Hidden.SelectMany(ends)], [.. connections], Eyes);
    }

    /// <summary>
    /// The same blueprint with an eye split in two, behaving exactly as before: the two halves are
    /// the same eye seeing half as much (see <see cref="EyeGene.Halved"/>), so each passes on what it
    /// sees at the full weight.
    /// </summary>
    private BrainBlueprint SplitEye(NeuronId id)
    {
        var whole = Eyes.First(eye => eye.Id == id);
        var (first, second) = (whole.Halved(id.Halves.First), whole.Halved(id.Halves.Second));

        IEnumerable<NeuronId> sources(NeuronId source)
            => whole.Sensors.IndexOf(source) is var index and >= 0 ? [first.Sensors[index], second.Sensors[index]] : [source];

        var connections = from connection in Connections
                          from source in sources(connection.From)
                          select connection with { From = source };

        return new(Hidden, [.. connections], [.. Eyes.SelectMany<EyeGene, EyeGene>(eye => eye == whole ? [first, second] : [eye])]);
    }

    /// <summary>
    /// The same blueprint with everything split from a hidden neuron made one again, the reverse of
    /// <see cref="SplitNeuron"/> as many times over as it takes.
    /// </summary>
    private BrainBlueprint MergeNeuron(NeuronId id)
    {
        var result = this;

        // The most split first, so that each pair is together before what they're a half of is.
        while (result.Hidden.Where(neuron => neuron.IsSplitFrom(id)).Select(neuron => (NeuronId?)neuron).MaxBy(neuron => neuron?.Name.Length) is { } half)
        {
            result = result.MergeHalves(half.Whole);
        }

        return result;
    }

    /// <summary>
    /// The two halves of a hidden neuron made one: what goes into it is the average of what went into
    /// each, and what comes out is what they passed on between them, added together. If only one
    /// half is left, it's that half by the whole's name.
    /// </summary>
    /// <remarks>
    /// So merging halves that are still as they were split gives back exactly what was split.
    /// </remarks>
    private BrainBlueprint MergeHalves(NeuronId id)
    {
        var (first, second) = id.Halves;
        var halfCount = Hidden.Count(neuron => neuron == first || neuron == second);

        NeuronId merged(NeuronId end) => end == first || end == second ? id : end;

        return new([.. Hidden.Select(merged).Distinct()], Merged(merged, merged, connection => merged(connection.To) == id ? halfCount : 1), Eyes);
    }

    /// <summary>
    /// The same blueprint with everything split from an eye made one again, the reverse of
    /// <see cref="SplitEye"/> as many times over as it takes.
    /// </summary>
    private BrainBlueprint MergeEye(NeuronId id)
    {
        var result = this;

        while (result.Eyes.Where(eye => eye.Id.IsSplitFrom(id)).MaxBy(eye => eye.Id.Name.Length) is { } half)
        {
            result = result.MergeEyeHalves(half.Id.Whole);
        }

        return result;
    }

    /// <summary>
    /// The two halves of an eye made one, which sees what they did between them (see
    /// <see cref="EyeGene.Merged"/>), so what it passes on is the average rather than the total.
    /// </summary>
    private BrainBlueprint MergeEyeHalves(NeuronId id)
    {
        List<EyeGene> halves = [.. Eyes.Where(eye => eye.Id == id.Halves.First || eye.Id == id.Halves.Second)];
        var whole = halves is [var first, var second] ? EyeGene.Merged(id, first, second) : halves[0].Renamed(id);

        // By name rather than place, since the halves might not have all the same cones.
        Dictionary<NeuronId, NeuronId> sensors = [];
        foreach (var half in halves)
        {
            foreach (var sensor in half.Sensors) sensors[sensor] = new($"{id}{sensor.Name[half.Id.Name.Length..]}");
        }

        return new(
            Hidden,
            Merged(source => sensors.GetValueOrDefault(source, source), target => target, connection => sensors.ContainsKey(connection.From) ? halves.Count : 1),
            [.. Eyes.Where(eye => eye == halves[0] || !halves.Contains(eye)).Select(eye => eye == halves[0] ? whole : eye)]);
    }

    /// <summary>
    /// The connections with their ends renamed, any that come to be the same added together and
    /// divided by <paramref name="share"/>. One that only one half has counts as zero in the other.
    /// </summary>
    private ImmutableArray<ConnectionGene> Merged(Func<NeuronId, NeuronId> source, Func<NeuronId, NeuronId> target, Func<ConnectionGene, int> share)
        => [
            .. from connection in Connections
               group connection by (From: source(connection.From), To: target(connection.To)) into same
               select new ConnectionGene(
                   same.Key.From,
                   same.Key.To,
                   same.Sum(connection => connection.Weight) / share(same.First()),
                   same.Average(connection => connection.Plasticity)),
        ];

    /// <summary>
    /// The same blueprint, with each of the rare changes to its structure made or not by chance.
    /// </summary>
    /// <remarks>
    /// Splits first, so that the two halves are born the same, and dropping last. See
    /// <see cref="FixedForNow"/> for how likely each is: adding and dropping connections is easy, and
    /// anything that makes a new neuron or eye is rare.
    /// </remarks>
    private BrainBlueprint WithStructuralMutations()
    {
        var result = this;

        if (Randomness.Chance(FixedForNow.NeuronSplitChance) && result.Hidden.Length > 0) result = result.SplitNeuron(Randomness.Pick(result.Hidden));
        if (Randomness.Chance(FixedForNow.EyeSplitChance) && result.Eyes.Length > 0) result = result.SplitEye(Randomness.Pick(result.Eyes).Id);
        if (Randomness.Chance(FixedForNow.NeuronFormChance) && result.Connections.Length > 0) result = result.WithNeuronOn(Randomness.Pick(result.Connections));
        if (Randomness.Chance(FixedForNow.AddConnectionChance)) result = result.WithNewConnection();
        if (Randomness.Chance(FixedForNow.DropConnectionChance)) result = result.WithoutWeakConnection();

        return result;
    }

    /// <summary>
    /// The same blueprint with a new neuron in the middle of a connection, replacing it.
    /// </summary>
    /// <remarks>
    /// The connection into it has a weight of 1 and the one out of it the weight of the one it
    /// replaced, so it passes on much the same, flattened a little by going through one more tanh and
    /// arriving a step later.
    /// </remarks>
    private BrainBlueprint WithNeuronOn(ConnectionGene replaced)
    {
        // The lowest number not in the name of any neuron here, even as only a part of it.
        var number = Enumerable.Range(1, int.MaxValue).First(number => Hidden.All(neuron => !neuron.Name.Contains(NameFor(replaced, number), StringComparison.Ordinal)));
        NeuronId formed = new(NameFor(replaced, number));

        return new(
            [.. Hidden, formed],
            [
                .. Connections.Where(connection => connection != replaced),
                ConnectionGene.Create(replaced.From, formed, 1),
                replaced with { From = formed },
            ],
            Eyes);
    }

    private static string NameFor(ConnectionGene connection, int number) => $"{connection.From}{connection.To}{number}N";

    /// <summary>
    /// The same blueprint with a weak connection added somewhere there isn't one.
    /// </summary>
    private BrainBlueprint WithNewConnection()
    {
        var existing = Connections.Select(connection => (connection.From, connection.To)).ToHashSet();
        List<(NeuronId From, NeuronId To)> missing =
        [
            .. from source in Neurons
               from target in Neurons[InputCount..]
               where !existing.Contains((source, target))
               select (source, target),
        ];

        if (missing.Count == 0) return this;

        var (from, to) = Randomness.Pick(missing);
        return new(Hidden, [.. Connections, ConnectionGene.Create(from, to, Randomness.NextGaussian() * FixedForNow.NewConnectionWeightSize)], Eyes);
    }

    /// <summary>
    /// The same blueprint without one of its connections that hardly do anything, if it has any.
    /// </summary>
    private BrainBlueprint WithoutWeakConnection()
    {
        List<ConnectionGene> weak = [.. Connections.Where(connection => float.Abs(connection.Weight) < FixedForNow.DroppableWeight)];
        if (weak.Count == 0) return this;

        var dropped = Randomness.Pick(weak);
        return new(Hidden, [.. Connections.Where(connection => connection != dropped)], Eyes);
    }

    /// <summary>
    /// The same blueprint without any hidden neuron that can't do anything: that nothing from an input
    /// gets to, or that gets to no output.
    /// </summary>
    /// <remarks>
    /// By following connections from the inputs and back from the outputs, since a loop, or a neuron
    /// connected to itself, can be cut off from everything and still have connections.
    /// </remarks>
    private BrainBlueprint WithoutDisconnected()
    {
        var reached = Reach(Neurons[..InputCount], Connections.ToLookup(connection => connection.From, connection => connection.To));
        var useful = Reach(Outputs.All, Connections.ToLookup(connection => connection.To, connection => connection.From));

        var gone = Hidden.Where(neuron => !reached.Contains(neuron) || !useful.Contains(neuron)).ToHashSet();
        if (gone.Count == 0) return this;

        return new(
            [.. Hidden.Where(neuron => !gone.Contains(neuron))],
            [.. Connections.Where(connection => !gone.Contains(connection.From) && !gone.Contains(connection.To))],
            Eyes);
    }

    /// <summary>
    /// Everything that can be got to from <paramref name="start"/>, itself included.
    /// </summary>
    private static HashSet<NeuronId> Reach(IEnumerable<NeuronId> start, ILookup<NeuronId, NeuronId> steps)
    {
        HashSet<NeuronId> reached = [.. start];
        Queue<NeuronId> waiting = new(reached);

        while (waiting.TryDequeue(out var neuron))
        {
            foreach (var next in steps[neuron])
            {
                if (reached.Add(next)) waiting.Enqueue(next);
            }
        }

        return reached;
    }
}
