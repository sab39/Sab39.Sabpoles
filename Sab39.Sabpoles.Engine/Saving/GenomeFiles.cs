using System.Text.Json;

using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine.Saving;

/// <summary>
/// Turns what sabpoles are born as into files and back. A sabpole's file only has the IDs of its mutations, since many sabpoles have the same ones.
/// </summary>
internal static class GenomeFiles
{
    public static GenomeFile ToFile(Phenotype phenotype)
    {
        var genome = phenotype.Genome;

        OrderedDictionary<string, OrderedDictionary<string, GeneFile>> genes = [];
        foreach (var organ in phenotype.Body.GetOrgans<IOrgan>().Prepend(phenotype.Body))
        {
            if (organ.Type.Genes.Count == 0) continue;

            genes[organ.Id.Value] = [with(organ.Type.Genes.Select(type => KeyValuePair.Create(Files.Name(type.Name), ToFile(genome.Genes[new(organ.Id, type.Name)]))))];
        }

        DormantGeneFile[] dormant =
        [
            .. genome.DormantGenes.Select(gene => new DormantGeneFile(
                gene.Id.Organ.Value,
                gene.OrganType.Identifier,
                Files.Name(gene.Type.Name),
                ToFile(gene.Gene),
                [.. gene.AddedBy.Select(mutation => mutation.Value)])),
        ];

        return new(
            Files.Format,
            phenotype.Generation,
            phenotype.HueShift,
            [.. genome.Mutations.Mutations.Select(mutation => mutation.Id.Value)],
            genes,
            dormant.Length == 0 ? null : dormant);
    }

    private static GeneFile ToFile(Gene gene) => new(gene.Value, gene.Dimorphism == GeneFile.UsualDimorphism ? null : gene.Dimorphism);

    private static Gene FromFile(GeneFile file) => new(file.Value, file.Dimorphism ?? GeneFile.UsualDimorphism);

    /// <param name="file">The file.</param>
    /// <param name="world">The world it's in.</param>
    /// <param name="mutations">Every mutation it could have, by ID.</param>
    public static Phenotype FromFile(GenomeFile file, World world, IReadOnlyDictionary<MutationId, IMutation> mutations)
    {
        Files.CheckFormat(file.Format);

        var missing = file.Mutations.Where(id => !mutations.ContainsKey(id)).ToList();
        if (missing.Count > 0) throw new InvalidDataException($"It has mutations that aren't in the world or in a file of its own: {string.Join(", ", missing)}.");

        // By the names in the file, since what a gene is really called depends on what type of organ it's for.
        Dictionary<GeneId, Gene> genes = [];
        foreach (var (organ, values) in file.Genes)
        {
            foreach (var (name, gene) in values) genes[new(organ, PropertyName(name))] = FromFile(gene);
        }

        var dormant = (file.DormantGenes ?? []).Select(gene =>
        {
            var organType = OrganTypes.Find(gene.OrganType) ?? throw new InvalidDataException($"This version has no {gene.OrganType} organs.");
            var type = organType.Genes.FirstOrDefault(type => Files.Name(type.Name) == gene.Name)
                ?? throw new InvalidDataException($"In this version, a {gene.OrganType} has no {gene.Name} gene.");

            return new InheritedGene(new(gene.Organ, type.Name), organType, type, FromFile(gene.Gene), [.. gene.AddedBy.Select(id => new MutationId(id))]);
        });

        Phenotype phenotype = new(new(new(file.Mutations.Select(id => mutations[id])), genes, dormant, file.Generation), world, file.HueShift);
        CheckGenes(phenotype, genes);

        return phenotype;
    }

    private static string PropertyName(string name) => name.Length == 0 ? name : $"{char.ToUpperInvariant(name[0])}{name[1..]}";

    /// <summary>
    /// Makes sure a sabpole has the genes in its file and no others, and that they all have values they could have.
    /// </summary>
    /// <remarks>
    /// Refused rather than brought into range if they're out of it, because doing that to a value
    /// that's in range already can change its last few bits.
    /// </remarks>
    private static void CheckGenes(Phenotype phenotype, IReadOnlyDictionary<GeneId, Gene> file)
    {
        var genes = phenotype.Genome.Genes;
        if (file.Keys.FirstOrDefault(id => !genes.ContainsKey(id)) is { Name: not null } extra) throw new InvalidDataException($"It has no {extra} gene.");

        foreach (var organ in phenotype.Body.GetOrgans<IOrgan>().Prepend(phenotype.Body))
        {
            foreach (var type in organ.Type.Genes)
            {
                GeneId id = new(organ.Id, type.Name);
                if (!file.TryGetValue(id, out var gene)) throw new InvalidDataException($"There's no value for its {id} gene.");
                if (!type.IsValid(gene)) throw new InvalidDataException($"{id} has to be from {type.Min} to {type.Max}, with a dimorphism from 0 to 1, not {gene.Value} and {gene.Dimorphism}.");
            }
        }
    }

    // Mutations.

    /// <summary>
    /// Everything that any of these sabpoles, or a child any of them is carrying, has as a mutation, once each.
    /// </summary>
    public static MutationsFile MutationsOf(World world, IEnumerable<Sabpole> sabpoles)
    {
        var mutations = from sabpole in sabpoles
                        from phenotype in sabpole.Body.Pregnancy is { } pregnancy ? [sabpole.Phenotype, pregnancy.Child] : new[] { sabpole.Phenotype }
                        from mutation in phenotype.Mutations.Mutations
                        select mutation;

        return new(
            Files.Format,
            [.. mutations.DistinctBy(mutation => mutation.Id).OrderBy(mutation => mutation.Id.Value, StringComparer.Ordinal)],
            [.. world.Get<MutationSettings>().Types.Select(type => type.Identifier)]);
    }

    public static void Write(Stream stream, MutationsFile file) => JsonSerializer.Serialize(stream, file, MutationTypes.SerializerOptions);

    public static MutationsFile ReadMutations(JsonDocument json)
        => json.Deserialize<MutationsFile>(MutationTypes.SerializerOptions) ?? throw new InvalidDataException("There's nothing in it.");
}
