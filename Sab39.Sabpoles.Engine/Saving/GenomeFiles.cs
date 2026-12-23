using System.Collections.Immutable;

using Sab39.Sabpoles.Engine.Brains;

namespace Sab39.Sabpoles.Engine.Saving;

/// <summary>
/// The rules that a connection's plasticity comes from: how far its weight can drift before learning
/// starts being damped.
/// </summary>
/// <remarks>
/// Taken from the world a genome is in rather than from <see cref="FixedForNow"/>, because a world is
/// read before its rules take effect.
/// </remarks>
internal readonly record struct PlasticityRule(float Fraction, float Floor)
{
    public static PlasticityRule Current => new(FixedForNow.DriftDampingFraction, FixedForNow.DriftDampingFloor);

    public float For(float weight) => (Fraction * float.Abs(weight)) + Floor;
}

/// <summary>
/// Turns genomes into files and back.
/// </summary>
internal static class GenomeFiles
{
    public static GenomeFile ToFile(Genome genome, PlasticityRule plasticity)
    {
        var brain = genome.Brain;
        PlannedNames names = new(brain);

        OrderedDictionary<string, GeneValue> genes = [];
        foreach (var trait in Genes.Traits) genes[Files.Name(trait.Name)] = new(genome[trait], genome[Genes.DimorphismOf(trait)]);

        OrderedDictionary<string, EyeFile> eyes = [];
        foreach (var eye in brain.Eyes) eyes[PlannedNames.Of(eye.Id)] = ToFile(eye);

        OrderedDictionary<string, NeuronFile> neurons = [];
        foreach (var node in brain.Nodes.Where(node => node.Kind is NodeKind.Hidden)) neurons[names[node.Id]] = new();

        // Every bias, even an input's: it does nothing in the brain, but it does count towards how
        // different two genomes are.
        OrderedDictionary<string, ConnectionFile> connections = [];
        foreach (var node in brain.Nodes) connections[names.BiasOf(node.Id)] = new(node.Bias, 0);

        foreach (var connection in brain.Connections)
        {
            foreach (var name in names.ConnectionsOf(connection)) connections[name] = new(connection.Weight, plasticity.For(connection.Weight));
        }

        return new(Files.Format, genome.Generation, genes, eyes, neurons, connections);
    }

    private static EyeFile ToFile(EyeGene eye)
    {
        GeneValue value(GeneDescriptor trait) => new(eye[trait], eye[EyeGenes.Set.DimorphismOf(trait)]);

        return new(
            value(EyeGenes.Direction),
            value(EyeGenes.FieldOfView),
            value(EyeGenes.Range),
            new(value(EyeGenes.Rods)),
            new() { [PlannedNames.Cone] = new(value(EyeGenes.Cones), value(EyeGenes.ConeHue), value(EyeGenes.ConeHueWidth)) });
    }

    /// <summary>
    /// The genome in a file, as long as today's structure can hold everything in it.
    /// </summary>
    public static Genome FromFile(GenomeFile file, PlasticityRule plasticity)
    {
        Files.CheckFormat(file.Format);

        var values = Values(Genes.Set, trait => file.Genes.TryGetValue(Files.Name(trait.Name), out var value)
            ? value
            : throw new InvalidDataException($"It has no {Files.Name(trait.Name)} gene."));

        Genome genome = new(values, BrainFromFile(file), file.Generation);
        Files.CheckNothingLost(file, ToFile(genome, plasticity), FilesContext.Default.GenomeFile);

        return genome;
    }

    /// <summary>
    /// A set's values laid out as <see cref="GeneSet.All"/> is.
    /// </summary>
    /// <remarks>
    /// Refused rather than brought into range if they're out of it, because doing that to a value
    /// that's in range already can change its last few bits.
    /// </remarks>
    private static ImmutableArray<float> Values(GeneSet set, Func<GeneDescriptor, GeneValue> valueOf)
    {
        float inRange(GeneDescriptor gene, float value)
            => value >= gene.Min && value <= gene.Max
                ? value
                : throw new InvalidDataException($"{gene.Name} has to be from {gene.Min} to {gene.Max}, not {value}.");

        return
        [
            .. set.Traits.Select(trait => inRange(trait, valueOf(trait).Value)),
            .. set.Traits.Select(trait => inRange(set.DimorphismOf(trait), valueOf(trait).Dimorphism)),
        ];
    }

    private static BrainBlueprint BrainFromFile(GenomeFile file)
    {
        ImmutableArray<EyeGene> eyes = [.. file.Eyes.Select(pair => EyeFromFile(PlannedNames.Parse(pair.Key), pair.Value))];
        ImmutableArray<NodeId> hidden = [.. file.Neurons.Keys.Select(PlannedNames.Parse)];

        // An eye's halves are where the eye was, among the other inputs.
        NodeId[] founderEyes = [Inputs.LeftEye, Inputs.RightEye, Inputs.ForwardEye];
        var inputs = Inputs.All.SelectMany(input => founderEyes.Contains(input)
            ? eyes.Select(eye => eye.Id).Where(id => PlannedNames.Root(id) == input.Path)
            : [input]);

        List<(NodeId Id, NodeKind Kind)> nodes =
        [
            .. inputs.Select(id => (id, NodeKind.Input)),
            .. hidden.Select(id => (id, NodeKind.Hidden)),
            .. Outputs.All.Select(id => (id, NodeKind.Output)),
        ];
        var known = nodes.Select(node => node.Id).ToHashSet();
        if (known.Count < nodes.Count) throw new InvalidDataException("It has two neurons with the same name.");

        NodeId neuron(string name)
        {
            var id = PlannedNames.Parse(name.EndsWith(PlannedNames.Cone, StringComparison.Ordinal) ? name[..^PlannedNames.Cone.Length] : name);
            return known.Contains(id) ? id : throw new InvalidDataException($"It has a connection to or from {name}, which it doesn't have.");
        }

        Dictionary<NodeId, float> biases = [];
        List<ConnectionGene> connections = [];

        foreach (var (name, connection) in file.Connections)
        {
            if (name.Split('-') is not [var from, var to]) throw new InvalidDataException($"{name} isn't the name of a connection.");

            // Today an eye's rods can't be connected any differently from its cone, so there's
            // nothing to take from theirs: that they're the same is checked with everything else.
            if (from.EndsWith(PlannedNames.Rods, StringComparison.Ordinal)) continue;

            if (from == PlannedNames.Fix)
            {
                biases[neuron(to)] = connection.Weight;
            }
            else
            {
                connections.Add(new(neuron(from), neuron(to), connection.Weight));
            }
        }

        return new([.. nodes.Select(node => new NodeGene(node.Id, node.Kind, biases.GetValueOrDefault(node.Id)))], [.. connections], eyes);
    }

    private static EyeGene EyeFromFile(NodeId id, EyeFile file)
    {
        if (!file.Cones.TryGetValue(PlannedNames.Cone, out var cone)) throw new InvalidDataException($"Every eye has to have a cone called {PlannedNames.Cone}.");

        return new(id, Values(EyeGenes.Set, trait => trait switch
        {
            _ when trait == EyeGenes.Direction => file.Direction,
            _ when trait == EyeGenes.FieldOfView => file.FieldOfView,
            _ when trait == EyeGenes.Range => file.Range,
            _ when trait == EyeGenes.Rods => file.Rods.Strength,
            _ when trait == EyeGenes.Cones => cone.Strength,
            _ when trait == EyeGenes.ConeHue => cone.Hue,
            _ when trait == EyeGenes.ConeHueWidth => cone.HueWidth,
            _ => throw new InvalidOperationException($"Nowhere in a file for {trait.Name}."),
        }));
    }
}
