using System.Collections.Immutable;

using Sab39.Sabpoles.Engine.Brains;

namespace Sab39.Sabpoles.Engine.Saving;

/// <summary>
/// Turns genomes into files and back.
/// </summary>
internal static class GenomeFiles
{
    public static GenomeFile ToFile(Genome genome)
    {
        var brain = genome.Brain;

        OrderedDictionary<string, GeneValue> genes = [];
        foreach (var trait in Genes.Traits) genes[Files.Name(trait.Name)] = new(genome[trait], genome[Genes.DimorphismOf(trait)]);

        OrderedDictionary<string, EyeFile> eyes = [];
        foreach (var eye in brain.Eyes) eyes[eye.Id.Name] = ToFile(eye);

        OrderedDictionary<string, NeuronFile> neurons = [];
        foreach (var neuron in brain.Hidden) neurons[neuron.Name] = new();

        OrderedDictionary<string, ConnectionFile> connections = [];
        foreach (var connection in brain.Connections) connections[NameOf(connection)] = new(connection.Weight, connection.Plasticity);

        return new(Files.Format, genome.Generation, genes, eyes, neurons, connections);
    }

    /// <summary>
    /// What a connection is called in a file.
    /// </summary>
    public static string NameOf(ConnectionGene connection) => $"{connection.From}-{connection.To}";

    private static EyeFile ToFile(EyeGene eye)
    {
        GeneValue ofEye(GeneDescriptor trait) => new(eye[trait], eye[EyeGenes.Set.DimorphismOf(trait)]);
        static GeneValue ofCone(ConeGene cone, GeneDescriptor trait) => new(cone[trait], cone[ConeGenes.Set.DimorphismOf(trait)]);

        OrderedDictionary<string, ConeFile> cones = [];
        foreach (var cone in eye.Cones) cones[cone.Name] = new(ofCone(cone, ConeGenes.Strength), ofCone(cone, ConeGenes.Hue), ofCone(cone, ConeGenes.HueWidth), ofCone(cone, ConeGenes.HueRelativity));

        return new(ofEye(EyeGenes.Direction), ofEye(EyeGenes.FieldOfView), ofEye(EyeGenes.Range), new(ofEye(EyeGenes.Rods)), cones);
    }

    public static Genome FromFile(GenomeFile file)
        => FromFile(file, number => number.IsRange ? throw new InvalidDataException("Only what a founder is can have ranges.") : number.Min);

    /// <summary>
    /// A founder, given what one is: a genome with some ranges to pick from. While satisfaction is hardcoded, it doesn't get any of
    /// what's there for that.
    /// </summary>
    public static Genome Founder(World world, GenomeFile file)
    {
        var genome = FromFile(file with { Generation = 0 }, number => number.IsRange ? world.Randomness.NextBetween(number.Min, number.Max) : number.Min);
        return world.Rules.HardcodedSatisfaction ? genome.WithoutSatisfaction() : genome;
    }

    /// <summary>
    /// Makes sure founders can be made from what one is, whatever is picked from its ranges.
    /// </summary>
    public static void CheckFounder(GenomeFile file)
    {
        FromFile(file, number => number.Min);
        FromFile(file, number => number.Max);

        // Just inside the range too, for something that can't be small without being absent.
        FromFile(file, number => float.Lerp(number.Min, number.Max, 0.001f));
    }

    private static Genome FromFile(GenomeFile file, Func<NumberOrRange, float> read)
    {
        Files.CheckFormat(file.Format);

        foreach (var name in file.Genes.Keys)
        {
            if (Genes.Traits.All(trait => Files.Name(trait.Name) != name)) throw new InvalidDataException($"This version has no {name} gene.");
        }

        var values = Values(Genes.Set, trait => file.Genes.TryGetValue(Files.Name(trait.Name), out var value) ? value
            : trait.BeforeItExisted is { } before ? new(before, UnsaidDimorphism)
            : throw new InvalidDataException($"It has no {Files.Name(trait.Name)} gene."), read);

        return new(values, BrainFromFile(file, read), file.Generation);
    }

    /// <summary>
    /// The dimorphism of a gene that a genome is from before: what every founder's are.
    /// </summary>
    private const float UnsaidDimorphism = 0.5f;

    /// <summary>
    /// A set's values laid out as <see cref="GeneSet.All"/> is.
    /// </summary>
    /// <remarks>
    /// Refused rather than brought into range if they're out of it, because doing that to a value
    /// that's in range already can change its last few bits.
    /// </remarks>
    private static ImmutableArray<float> Values(GeneSet set, Func<GeneDescriptor, GeneValue> valueOf, Func<NumberOrRange, float> read)
    {
        float inRange(GeneDescriptor gene, float value)
            => gene.IsValid(value)
                ? value
                : throw new InvalidDataException($"{gene.Name} has to be {(gene.Smallest is { } smallest ? $"0 or from {smallest}" : $"from {gene.Min}")} to {gene.Max}, not {value}.");

        return
        [
            .. set.Traits.Select(trait => inRange(trait, read(valueOf(trait).Value))),
            .. set.Traits.Select(trait => inRange(set.DimorphismOf(trait), read(valueOf(trait).Dimorphism))),
        ];
    }

    private static BrainBlueprint BrainFromFile(GenomeFile file, Func<NumberOrRange, float> read)
    {
        ImmutableArray<EyeGene> eyes = [.. file.Eyes.Select(pair => EyeFromFile(Named(pair.Key, NeuronNameKind.Eye), pair.Value, read))];
        ImmutableArray<NeuronId> hidden = [.. file.Neurons.Keys.Select(name => Named(name, NeuronNameKind.Hidden))];

        HashSet<NeuronId> inputs = [.. Inputs.BuiltIn, .. eyes.SelectMany(eye => eye.Sensors)];
        HashSet<NeuronId> others = [.. hidden, .. Outputs.All];

        List<ConnectionGene> connections = [];
        foreach (var (name, connection) in file.Connections)
        {
            if (name.Split('-') is not [var fromName, var toName]) throw new InvalidDataException($"{name} isn't the name of a connection.");

            var (from, to) = (new NeuronId(fromName), new NeuronId(toName));

            if (!inputs.Contains(from) && !others.Contains(from)) throw new InvalidDataException($"{name} is from a neuron it doesn't have.");
            if (inputs.Contains(to)) throw new InvalidDataException($"{name} goes to an input, which nothing can.");
            if (!others.Contains(to)) throw new InvalidDataException($"{name} goes to a neuron it doesn't have.");
            var (weight, plasticity) = (read(connection.Weight), read(connection.Plasticity));
            if (plasticity < 0) throw new InvalidDataException($"{name} can't have a plasticity below zero.");

            connections.Add(new(from, to, weight, plasticity));
        }

        return new(hidden, [.. connections], eyes);
    }

    private static NeuronId Named(string name, NeuronNameKind kind)
    {
        NeuronId id = new(name);
        return id.Kind == kind ? id : throw new InvalidDataException($"{name} can't be the name of {(kind is NeuronNameKind.Eye ? "an eye" : "a neuron")}.");
    }

    private static EyeGene EyeFromFile(NeuronId id, EyeFile file, Func<NumberOrRange, float> read)
    {
        var values = Values(EyeGenes.Set, trait => trait switch
        {
            _ when trait == EyeGenes.Direction => file.Direction,
            _ when trait == EyeGenes.FieldOfView => file.FieldOfView,
            _ when trait == EyeGenes.Range => file.Range,
            _ when trait == EyeGenes.Rods => file.Rods.Strength,
            _ => throw new InvalidOperationException($"Nowhere in a file for {trait.Name}."),
        }, read);

        return new(id, values, [.. file.Cones.Select(pair => ConeFromFile(id, pair.Key, pair.Value, read))]);
    }

    private static ConeGene ConeFromFile(NeuronId eye, string name, ConeFile file, Func<NumberOrRange, float> read)
    {
        if (name is not [>= '1' and <= '9', ..] || new NeuronId($"{eye}{name}").Kind is not NeuronNameKind.Sensor) throw new InvalidDataException($"{name} can't be the name of a cone.");

        return new(name, Values(ConeGenes.Set, trait => trait switch
        {
            _ when trait == ConeGenes.Strength => file.Strength,
            _ when trait == ConeGenes.Hue => file.Hue,
            _ when trait == ConeGenes.HueWidth => file.HueWidth,
            _ when trait == ConeGenes.HueRelativity => file.HueRelativity,
            _ => throw new InvalidOperationException($"Nowhere in a file for {trait.Name}."),
        }, read));
    }
}
