using System.Text.Json;

using Sab39.Sabpoles.Engine.Saving;
using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Engine.Tests;

[TestClass]
public sealed class GenomeFilesTests
{
    /// <summary>
    /// A population that's evolved for long enough to have had every type of mutation.
    /// </summary>
    private static readonly Phenotype[] population = Evolve();

    private static Phenotype[] Evolve()
    {
        Random random = new(1);
        var world = Settings.CreateWorld();
        Phenotype[] population = [.. Enumerable.Range(0, 30).Select(_ => Founders.Create(world, random))];

        for (var generation = 0; generation < 100; generation++)
        {
            population = [.. population.Select(mother => Phenotype.ChildOf(mother, population[random.Next(population.Length)], world, MutationTypes.All, random))];
        }

        return population;
    }

    private static IMutation[] GetMutations() => [.. population.SelectMany(phenotype => phenotype.Mutations.Mutations).DistinctBy(mutation => mutation.Id)];

    private static IMutation[] SaveAndLoad(IMutation[] mutations)
    {
        MemoryStream stream = new();
        GenomeFiles.Write(stream, new(Files.Format, mutations));
        stream.Position = 0;

        using var json = JsonDocument.Parse(stream);
        return GenomeFiles.ReadMutations(json).Mutations;
    }

    [TestMethod]
    public void EveryTypeOfMutationCanBeSaved()
    {
        // This fails for any with a constructor that doesn't match its properties.
        foreach (var type in MutationTypes.All) Assert.IsNotEmpty(MutationTypes.SerializerOptions.GetTypeInfo(type.MutationClass).Properties);
    }

    [TestMethod]
    public void MutationsAreTheSameWhenLoaded()
    {
        var mutations = GetMutations();
        var loaded = SaveAndLoad(mutations);

        CollectionAssert.AreEqual(mutations.Select(asText).ToArray(), loaded.Select(asText).ToArray());
        CollectionAssert.AreEqual(mutations.Select(mutation => mutation.GetType()).ToArray(), loaded.Select(mutation => mutation.GetType()).ToArray());

        // Or this wouldn't be testing much.
        var classes = mutations.Select(mutation => mutation.GetType()).ToHashSet();
        Assert.IsGreaterThan(15, MutationTypes.All.Count(type => classes.Contains(type.MutationClass)));

        static string asText(IMutation mutation) => JsonSerializer.Serialize(mutation, MutationTypes.SerializerOptions);
    }

    [TestMethod]
    public void PhenotypesAreTheSameWhenLoaded()
    {
        var mutations = SaveAndLoad(GetMutations()).ToDictionary(mutation => mutation.Id);

        foreach (var phenotype in population)
        {
            var text = JsonSerializer.Serialize(GenomeFiles.ToFile(phenotype), FilesContext.Default.GenomeFile);
            var loaded = GenomeFiles.FromFile(JsonSerializer.Deserialize(text, FilesContext.Default.GenomeFile)!, Settings.CreateWorld(), mutations);

            // In the same order too, since that decides which random number each organ gets.
            CollectionAssert.AreEqual(getOrgans(phenotype), getOrgans(loaded));
            CollectionAssert.AreEquivalent(phenotype.Genome.Genes, loaded.Genome.Genes);
            CollectionAssert.AreEqual(
                phenotype.Genome.DormantGenes.Select(gene => (gene.Id, gene.Type, gene.Gene)).ToArray(),
                loaded.Genome.DormantGenes.Select(gene => (gene.Id, gene.Type, gene.Gene)).ToArray());
            Assert.AreEqual(phenotype.Hue, loaded.Hue);
            Assert.AreEqual(phenotype.Generation, loaded.Generation);
        }

        static (OrganId, Type, bool)[] getOrgans(Phenotype phenotype)
            => [.. phenotype.Body.GetOrgans<IOrgan>().Select(organ => (organ.Id, organ.GetType(), organ.IsUseless))];
    }

    [TestMethod]
    public void MissingMutationsAreNamed()
    {
        var file = GenomeFiles.ToFile(Founders.Create(Settings.CreateWorld(), new Random(1))) with { Mutations = ["founder", "abcdefgh"] };

        var problem = Assert.ThrowsExactly<InvalidDataException>(() => GenomeFiles.FromFile(file, Settings.CreateWorld(), new Dictionary<MutationId, IMutation> { ["founder"] = FounderMutation.Instance }));
        StringAssert.Contains(problem.Message, "abcdefgh");
    }

    [TestMethod]
    public void GenesHaveToBeInRange()
    {
        var file = GenomeFiles.ToFile(Founders.Create(Settings.CreateWorld(), new Random(1)));
        file.Genes["body"]["adultRadius"] = new(1000);

        Assert.ThrowsExactly<InvalidDataException>(() => GenomeFiles.FromFile(file, Settings.CreateWorld(), new Dictionary<MutationId, IMutation> { ["founder"] = FounderMutation.Instance }));
    }
}
