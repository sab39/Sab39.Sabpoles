using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

// Changing a blueprint's structure: splitting and merging, gaining and losing eyes, rods and cones,
// forming neurons, and adding and dropping connections.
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
    /// The same blueprint with one of an eye's cones split in two, behaving as before in the same way as
    /// <see cref="SplitEye"/>.
    /// </summary>
    private BrainBlueprint SplitCone(NeuronId id)
    {
        var (first, second) = id.Halves;

        var connections = from connection in Connections
                          from source in connection.From == id ? [first, second] : new[] { connection.From }
                          select connection with { From = source };

        return new(
            Hidden,
            [.. connections],
            [
                .. Eyes.Select(eye => !eye.Sensors.Contains(id) ? eye : eye.WithCones(
                [
                    .. eye.Cones.SelectMany<ConeGene, ConeGene>(cone => eye.IdOf(cone) == id ? [cone.Halved($"{cone.Name}A"), cone.Halved($"{cone.Name}B")] : [cone]),
                ])),
            ]);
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

        // A cone that's split in only one half is made one there first, or the whole eye would have both
        // it and its halves.
        if (halves is [var one, var other] && (SplitOnlyIn(one, other) ?? SplitOnlyIn(other, one)) is { } cone) return MergeCone(cone).MergeEyeHalves(id);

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
    /// What a cone that's split in one half of an eye and whole in the other was called in the half
    /// where it's split, or null if there isn't one.
    /// </summary>
    private static NeuronId? SplitOnlyIn(EyeGene split, EyeGene whole)
    {
        foreach (var cone in whole.Cones)
        {
            var id = split.IdOf(cone);
            if (split.Sensors.Any(sensor => sensor.IsSplitFrom(id))) return id;
        }

        return null;
    }

    /// <summary>
    /// The same blueprint with everything split from a cone made one again, the reverse of
    /// <see cref="SplitCone"/> as many times over as it takes.
    /// </summary>
    private BrainBlueprint MergeCone(NeuronId id)
    {
        var result = this;

        while (result.Sensors.Where(sensor => sensor.IsSplitFrom(id)).Select(sensor => (NeuronId?)sensor).MaxBy(sensor => sensor?.Name.Length) is { } half)
        {
            result = result.MergeConeHalves(half.Whole);
        }

        return result;
    }

    /// <summary>
    /// The two halves of a cone made one, as <see cref="MergeEyeHalves"/> does an eye's.
    /// </summary>
    private BrainBlueprint MergeConeHalves(NeuronId id)
    {
        var (first, second) = id.Halves;
        bool isHalf(NeuronId sensor) => sensor == first || sensor == second;

        var eye = Eyes.First(eye => eye.Sensors.Any(isHalf));
        var name = id.Name[eye.Id.Name.Length..];
        List<ConeGene> halves = [.. eye.Cones.Where(cone => isHalf(eye.IdOf(cone)))];
        var whole = halves is [var one, var other] ? ConeGene.Merged(name, one, other) : halves[0].Renamed(name);

        var merged = eye.WithCones([.. eye.Cones.Where(cone => cone == halves[0] || !halves.Contains(cone)).Select(cone => cone == halves[0] ? whole : cone)]);

        return new(
            Hidden,
            Merged(source => isHalf(source) ? id : source, target => target, connection => isHalf(connection.From) ? halves.Count : 1),
            [.. Eyes.Select(other => other == eye ? merged : other)]);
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
    /// Splits first, so that the two halves are born the same, and dropping last. Neurons, eyes, rods and cones
    /// are lost before any are gained, so that a new one always gets a chance. See
    /// <see cref="FixedForNow"/> for how likely each is: adding and dropping connections is easy, and
    /// anything that makes a new neuron or eye is rare. Gaining something is one chance for the whole
    /// child, but losing something is a chance for each thing there is to lose, so the more complex it is
    /// the likelier it is to lose some of that. Another eye also gets rarer the more it has. All of it is rarer
    /// the lower <paramref name="mutability"/> is.
    ///
    /// Only what's <see cref="Live"/> can be picked for any of it. What isn't only changes along with what it's connected to.
    /// </remarks>
    private BrainBlueprint WithStructuralMutations(World world, float ownHue, float mutability)
    {
        var result = this;
        var happens = (float chance) => world.Randomness.Chance(chance * mutability);
        var happensToAny = (int count, float each) => world.Randomness.Chance(ForAnyOf(count, each * mutability));

        if (happens(world.FixedForNow.NeuronSplitChance) && result.Live(world).Hidden is { Length: > 0 } splittable) result = result.SplitNeuron(world.Randomness.Pick(splittable));
        if (happens(world.FixedForNow.EyeSplitChance * EyeRarity(world, result.Eyes.Length)) && result.Eyes.Length > 0) result = result.SplitEye(world.Randomness.Pick(result.Eyes).Id);
        if (happens(world.FixedForNow.ConeSplitChance) && result.coneIds.ToList() is { Count: > 0 } cones) result = result.SplitCone(world.Randomness.Pick(cones));

        if (happensToAny(result.Live(world).Hidden.Length, world.FixedForNow.NeuronLossChance)) result = result.WithoutNeuron(world, world.Randomness.Pick(result.Live(world).Hidden));
        if (happensToAny(result.Eyes.Length, world.FixedForNow.LossChance)) result = result.WithoutEye(world.Randomness.Pick(result.Eyes));
        if (happensToAny(result.Sensors.Length, world.FixedForNow.LossChance)) result = result.WithoutSensor(world.Randomness.Pick(result.Sensors));

        // In an eye it already has first, so that a new eye only starts with one thing.
        if (happens(world.FixedForNow.GainChance) && result.Eyes.Length > 0) result = result.WithNewSensor(world, result.Eyes, ownHue);
        if (happens(world.FixedForNow.FirstEyeChance * EyeRarity(world, result.Eyes.Length))) result = result.WithNewSensor(world, [EyeGene.Create(world, new($"{result.NextNumber(number => $"{number}E")}E"))], ownHue);

        // Not on a connection from off, since passing on nothing through another neuron is still nothing.
        if (happens(world.FixedForNow.NeuronFormChance) && result.Live(world).Connections.Where(connection => connection.From != Inputs.Off).ToList() is { Count: > 0 } connections)
        {
            result = result.WithNeuronOn(world, world.Randomness.Pick(connections));
        }

        if (happens(world.FixedForNow.AddConnectionChance)) result = result.WithNewConnection(world);
        if (happensToAny(result.WeakConnections(world).Count(), world.FixedForNow.DropConnectionChance)) result = result.WithoutWeakConnection(world);

        return result;
    }

    /// <summary>
    /// What to multiply the chance of another eye by for something that has this many: see
    /// <see cref="FixedForNow.EyeRarityExponent"/>.
    /// </summary>
    private static float EyeRarity(World world, int eyes) => float.Exp2(-world.FixedForNow.EyeRarityExponent * eyes);

    /// <summary>
    /// The chance that something with a chance of <paramref name="each"/> happens to at least one of this many.
    /// </summary>
    private static float ForAnyOf(int count, float each) => 1 - float.Pow(1 - each, count);

    /// <summary>
    /// The same blueprint without a hidden neuron, the reverse of whichever way it came about.
    /// </summary>
    /// <remarks>
    /// If it's half of one that split, the halves are merged back into one. Otherwise, unless it went by
    /// change, which leaves the connection it formed on alone, that connection comes back if both ends of it
    /// are still there, passing on much what the neuron did.
    /// </remarks>
    private BrainBlueprint WithoutNeuron(World world, NeuronId lost)
    {
        if (lost != lost.Root && Live(world).Hidden.Any(neuron => neuron != lost && neuron.IsSplitFrom(lost.Whole))) return MergeNeuron(lost.Whole);

        List<ConnectionGene> connections = [.. Connections.Where(connection => connection.From != lost && connection.To != lost)];

        if (lost.Operator is not NeuronOperator.Change && lost.FormedOn is var (from, to) && !connections.Any(connection => connection.From == from && connection.To == to)
            && Connections.FirstOrDefault(connection => connection.From == from && connection.To == lost) is { } into
            && Connections.FirstOrDefault(connection => connection.From == lost && connection.To == to) is { } outOf)
        {
            connections.Add(ConnectionGene.Create(world, from, to, into.Weight * outOf.Weight));
        }

        return new([.. Hidden.Where(neuron => neuron != lost)], [.. connections], Eyes);
    }

    /// <summary>
    /// The same blueprint without an eye, or anything connected to it.
    /// </summary>
    private BrainBlueprint WithoutEye(EyeGene lost) => WithEyes(Eyes.Where(eye => eye != lost));

    /// <summary>
    /// The same blueprint without an eye's rods or one of its cones, or anything connected to them. An
    /// eye that has nothing left goes altogether.
    /// </summary>
    private BrainBlueprint WithoutSensor(NeuronId lost)
        => WithEyes(Eyes.Select(eye => eye.Sensors.Contains(lost) ? eye.Without(lost) : eye).Where(eye => !eye.Sensors.IsEmpty));

    /// <summary>
    /// The same blueprint with these eyes instead, and without the connections from any rods or cones
    /// they don't have.
    /// </summary>
    private BrainBlueprint WithEyes(IEnumerable<EyeGene> eyes)
    {
        ImmutableArray<EyeGene> kept = [.. eyes];
        var gone = Sensors.Except(kept.SelectMany(eye => eye.Sensors)).ToHashSet();

        return new(Hidden, [.. Connections.Where(connection => !gone.Contains(connection.From))], kept);
    }

    /// <summary>
    /// The same blueprint with rods or a cone added to one of <paramref name="eyes"/>, picked at random,
    /// which is added too if it's new, and a weak connection from them to somewhere.
    /// </summary>
    /// <remarks>
    /// Rods only go in an eye that has none, so if they all have, nothing changes. Only the connection
    /// starts weak, so that it does something from the start without both it and the eye having to
    /// evolve first.
    /// </remarks>
    private BrainBlueprint WithNewSensor(World world, IReadOnlyList<EyeGene> eyes, float ownHue)
    {
        var isRods = world.Randomness.Chance(world.FixedForNow.NewSensorRodsChance);
        List<EyeGene> candidates = [.. eyes.Where(eye => !isRods || !eye.HasRods)];
        if (candidates.Count == 0) return this;

        var eye = world.Randomness.Pick(candidates);
        var name = isRods ? "R" : $"{NextNumber(number => $"{eye.Id}{number}C")}C";
        var changed = isRods
            ? eye.WithRods(EyeGenes.Rods.Normalize(world.FixedForNow.NewSensorStrength))
            : eye.WithCones([.. eye.Cones, ConeGene.Create(world, name, ownHue)]);

        var target = world.Randomness.Pick(Live(world).Neurons[InputCount..]);
        var weight = world.Randomness.NextGaussian() * world.FixedForNow.NewConnectionWeightSize;

        return new(
            Hidden,
            [.. Connections, ConnectionGene.Create(world, new($"{eye.Id}{name}"), target, weight)],
            Eyes.Contains(eye) ? [.. Eyes.Select(other => other == eye ? changed : other)] : [.. Eyes, changed]);
    }

    /// <summary>
    /// The lowest number, from 1, for which nothing here has the name it gives an eye or cone, even as
    /// only a part of its own.
    /// </summary>
    private int NextNumber(Func<int, string> nameFor)
        => Enumerable.Range(1, int.MaxValue).First(number => !eyeIds.Concat(Sensors).Concat(Hidden).Any(id => id.Mentions(nameFor(number))));

    /// <summary>
    /// The same blueprint with a new neuron in the middle of a connection, replacing it, or beside it if
    /// it goes by change.
    /// </summary>
    /// <remarks>
    /// The connection into it has a weight of 1 and the one out of it the weight of the one it
    /// replaced, so it passes on much the same, flattened a little by going through one more tanh and
    /// arriving a step later.
    ///
    /// One that goes by change can't pass on the same, so replacing a connection with it would lose
    /// whatever that did. It leaves the connection where it is, and starts with a weak one of its own.
    /// </remarks>
    private BrainBlueprint WithNeuronOn(World world, ConnectionGene on)
    {
        var letter = PickOperator(world, on);
        string nameFor(int number) => $"{on.From}{on.To}{number}{letter}";

        // The lowest number not in the name of any neuron here, even as only a part of it.
        var number = Enumerable.Range(1, int.MaxValue).First(number => Hidden.All(neuron => !neuron.Name.Contains(nameFor(number), StringComparison.Ordinal)));
        NeuronId formed = new(nameFor(number));

        var isBeside = formed.Operator is NeuronOperator.Change;

        return new(
            [.. Hidden, formed],
            [
                .. Connections.Where(connection => isBeside || connection != on),
                ConnectionGene.Create(world, on.From, formed, 1),
                isBeside ? ConnectionGene.Create(world, formed, on.To, world.Randomness.NextGaussian() * world.FixedForNow.NewConnectionWeightSize) : on with { From = formed },
            ],
            Eyes);
    }

    /// <summary>
    /// The letter for what kind of neuron forms on a connection, by chance. Never one that goes by change
    /// on a connection from <see cref="Inputs.Fix"/>, which never changes.
    /// </summary>
    private static char PickOperator(World world, ConnectionGene on)
    {
        var roll = world.Randomness.NextSingle();
        foreach (var (letter, chance) in new[]
        {
            ('X', world.FixedForNow.NewNeuronMultiplyChance),
            ('D', world.FixedForNow.NewNeuronChangeChance),
            ('H', world.FixedForNow.NewNeuronHighestChance),
            ('L', world.FixedForNow.NewNeuronLowestChance),
        })
        {
            if (roll < chance) return letter == 'D' && on.From == Inputs.Fix ? 'N' : letter;

            roll -= chance;
        }

        return 'N';
    }

    /// <summary>
    /// The same blueprint with a weak connection added somewhere there isn't one, and where it could do something: from
    /// <see cref="Inputs.Off"/> that's only to a neuron that takes the highest or lowest.
    /// </summary>
    private BrainBlueprint WithNewConnection(World world)
    {
        var existing = Connections.Select(connection => (connection.From, connection.To)).ToHashSet();
        var neurons = Live(world).Neurons;
        List<(NeuronId From, NeuronId To)> missing =
        [
            .. from source in neurons
               from target in neurons[InputCount..]
               where !existing.Contains((source, target))
                   && (source != Inputs.Off || target.Operator is NeuronOperator.Highest or NeuronOperator.Lowest)
               select (source, target),
        ];

        if (missing.Count == 0) return this;

        var (from, to) = world.Randomness.Pick(missing);
        return new(Hidden, [.. Connections, ConnectionGene.Create(world, from, to, world.Randomness.NextGaussian() * world.FixedForNow.NewConnectionWeightSize)], Eyes);
    }

    private IEnumerable<ConnectionGene> WeakConnections(World world) => Live(world).Connections.Where(connection => float.Abs(connection.Weight) < world.FixedForNow.DroppableWeight);

    /// <summary>
    /// The same blueprint without one of its connections that hardly do anything, if it has any.
    /// </summary>
    private BrainBlueprint WithoutWeakConnection(World world)
    {
        List<ConnectionGene> weak = [.. WeakConnections(world)];
        if (weak.Count == 0) return this;

        var dropped = world.Randomness.Pick(weak);
        return new(Hidden, [.. Connections.Where(connection => connection != dropped)], Eyes);
    }

    /// <summary>
    /// The same blueprint without any hidden neuron that can't do anything: that nothing from an input
    /// gets to, or that gets to no output.
    /// </summary>
    /// <remarks>
    /// By following connections from the inputs and back from the outputs, since a loop, or a neuron
    /// connected to itself, can be cut off from everything and still have connections. One that only
    /// <see cref="Inputs.Off"/> gets to never has anything to pass on either.
    /// </remarks>
    private BrainBlueprint WithoutDisconnected()
    {
        var reached = Reach(Neurons[..InputCount].Where(input => input != Inputs.Off), Connections.ToLookup(connection => connection.From, connection => connection.To));
        var useful = Reach(OutputNeurons, Connections.ToLookup(connection => connection.To, connection => connection.From));

        var gone = Hidden.Where(neuron => !reached.Contains(neuron) || !useful.Contains(neuron)).ToHashSet();
        if (gone.Count == 0) return this;

        return new(
            [.. Hidden.Where(neuron => !gone.Contains(neuron))],
            [.. Connections.Where(connection => !gone.Contains(connection.From) && !gone.Contains(connection.To))],
            Eyes,
            OutputNeurons);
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
