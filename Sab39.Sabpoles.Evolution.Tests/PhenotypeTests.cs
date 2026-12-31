using Sab39.Sabpoles.Evolution.Claws;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Smell;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class PhenotypeTests
{
    /// <summary>
    /// Has one organ, <c>outer</c>, with <c>inner</c> inside it.
    /// </summary>
    private readonly Phenotype parent = new(new(new([new TestMutation("mutation", (body, builder) => builder.AddOrgan<TestOrgan>("inner", builder.AddOrgan<TestOrgan>("outer", body)))])), TestWorld.Default);

    /// <summary>
    /// Whether an organ is the body itself or one of the test's, rather than one that's built in.
    /// </summary>
    private static bool IsOwn(IOrgan organ) => organ is SabpoleBody or TestOrgan;

    [TestMethod]
    public void HueIsFromItsMutationsAndItsOwnShift()
        => Assert.AreEqual(20, new Phenotype(new(new([new TestMutation("mutation") { HueShift = 100 }])), TestWorld.Default, 10).Hue, 0.001f);

    [TestMethod]
    public void ChildDoesNotInheritItsParentsOwnHueShifts()
    {
        Phenotype shifted = new(new(new([])), TestWorld.Default, 50);

        // A roll of 0 gives the child no shift of its own.
        Assert.AreEqual(Hues.Starting, Phenotype.ChildOf(shifted, shifted, TestWorld.Default, [], new FixedRandom(0)).Hue);
    }

    [TestMethod]
    public void EachInheritedOrganGetsAChanceAtEachTypeInOrder()
    {
        List<string> chances = [];
        TestMutationType first = new(context => record("first", context));
        TestMutationType second = new(context => record("second", context));

        Phenotype.ChildOf(this.parent, this.parent, TestWorld.Default, [first, second], new Random(1));

        CollectionAssert.AreEqual(
            new[] { "first body", "second body", "first outer", "second outer", "first inner", "second inner" },
            chances);

        IMutation? record(string type, MutationContext context)
        {
            if (IsOwn(context.Organ)) chances.Add($"{type} {context.Organ.Id}");
            return null;
        }
    }

    [TestMethod]
    public void ChancesAreForTheChildItself()
    {
        Random random = new(1);
        List<MutationContext> contexts = [];
        TestMutationType type = new(context =>
        {
            if (IsOwn(context.Organ)) contexts.Add(context);
            return null;
        });

        var child = Phenotype.ChildOf(this.parent, this.parent, TestWorld.Default, [type], random);

        Assert.HasCount(3, contexts);
        foreach (var context in contexts)
        {
            Assert.AreSame(type, context.Type);
            Assert.AreSame(child, context.Sabpole);
            Assert.AreSame(random, context.Random);
        }

        Assert.AreSame(child.Body, contexts[0].Organ);
        Assert.AreSame(child.Body.GetOrgan("inner"), contexts[2].Organ);
    }

    [TestMethod]
    public void NewMutationsAreAddedToWhatIsInherited()
    {
        TestMutationType type = new(context => context.Organ is SabpoleBody ? TestMutation.Adding("new", "new") : null);

        var child = Phenotype.ChildOf(this.parent, this.parent, TestWorld.Default, [type], new Random(1));

        CollectionAssert.AreEqual(new MutationId[] { "mutation", "new" }, child.Mutations.Mutations.Select(mutation => mutation.Id).ToArray());
        Assert.IsNotNull(child.Body.GetOrgan("inner"));
        Assert.IsNotNull(child.Body.GetOrgan("new"));
        Assert.IsNull(this.parent.Body.GetOrgan("new"));
    }

    [TestMethod]
    public void EveryMutationIsOnlyAppliedOnce()
    {
        List<MutationId> applied = [];
        TestMutation create(MutationId id, int sequence) => new(id, (_, _) => applied.Add(id)) { Sequence = sequence };

        Phenotype mother = new(new(new([create("a", 0), create("b", 1)])), TestWorld.Default);
        applied.Clear();

        var next = 2;
        TestMutationType type = new(context => next < 5 ? create($"new{next}", next++) : null);
        Phenotype.ChildOf(mother, mother, TestWorld.Default, [type], new Random(1));

        CollectionAssert.AreEqual(new MutationId[] { "a", "b", "new2", "new3", "new4" }, applied);
    }

    [TestMethod]
    public void LaterChancesSeeEarlierMutationsButNewOrgansGetNone()
    {
        List<OrganId> chances = [];
        TestMutationType adding = new(context => context.Organ is SabpoleBody ? TestMutation.Adding("new", "new") : null);
        TestMutationType watching = new(context =>
        {
            Assert.IsNotNull(context.Sabpole.Body.GetOrgan("new"));
            if (IsOwn(context.Organ)) chances.Add(context.Organ.Id);
            return null;
        });

        Phenotype.ChildOf(this.parent, this.parent, TestWorld.Default, [adding, watching], new Random(1));

        CollectionAssert.AreEqual(new OrganId[] { "body", "outer", "inner" }, chances);
    }

    [TestMethod]
    public void OrgansThatAreRemovedGetNoMoreChances()
    {
        List<OrganId> chances = [];
        TestMutationType removing = new(context => context.Organ.Id == "outer" ? TestMutation.Removing("new", "outer", ["mutation"], 1) : null);
        TestMutationType watching = new(context =>
        {
            if (IsOwn(context.Organ)) chances.Add(context.Organ.Id);
            return null;
        });

        var child = Phenotype.ChildOf(this.parent, this.parent, TestWorld.Default, [removing, watching], new Random(1));

        CollectionAssert.AreEqual(new OrganId[] { "body" }, chances);
        Assert.IsEmpty(child.Body.GetOrgans<TestOrgan>());
    }

    [TestMethod]
    public void BreedingWithTheRealMutationsCanBeRepeated()
    {
        var first = Breed(1);
        var repeated = Breed(1);

        Assert.IsNotEmpty(first.Mutations.Mutations);
        CollectionAssert.AreEqual(getIds(first), getIds(repeated));
        Assert.AreEqual(first.Hue, repeated.Hue);
        CollectionAssert.AreEquivalent(first.Genome.Genes, repeated.Genome.Genes);
        CollectionAssert.AreNotEqual(getIds(first), getIds(Breed(2)));

        static MutationId[] getIds(Phenotype sabpole) => [.. sabpole.Mutations.Mutations.Select(mutation => mutation.Id)];
    }

    /// <summary>
    /// The first of a small population after many generations, starting from founders.
    /// </summary>
    private static Phenotype Breed(int seed)
    {
        Random random = new(seed);
        Phenotype[] population = [.. Enumerable.Range(0, 10).Select(_ => Founders.Create(TestWorld.Default, random))];

        for (var generation = 0; generation < 100; generation++)
        {
            population = [.. population.Select(mother => Phenotype.ChildOf(mother, population[random.Next(population.Length)], TestWorld.Default, MutationTypes.All, random))];
        }

        return population[0];
    }

    [TestMethod]
    public void EvolvedBodiesHoldTogether()
    {
        // Several that have nothing to do with each other, at the same time, so that what turns up isn't down to one of them.
        var populations = new Phenotype[4][];
        Parallel.For(0, populations.Length, i => populations[i] = breed(i + 1));
        Phenotype[] population = [.. populations.SelectMany(each => each)];

        static Phenotype[] breed(int seed)
        {
            Random random = new(seed);
            var world = Settings.CreateWorld();
            Phenotype[] population = [.. Enumerable.Range(0, 10).Select(_ => Founders.Create(world, random))];

            for (var generation = 0; generation < 150; generation++)
            {
                population = [.. population.Select(mother => Phenotype.ChildOf(mother, population[random.Next(population.Length)], world, MutationTypes.All, random))];
            }

            return population;
        }

        foreach (var body in population.Select(sabpole => sabpole.Body))
        {
            var ids = body.GetOrgans<IOrgan>().Select(organ => organ.Id).ToList();

            Assert.HasCount(ids.Count, ids.Distinct());
            Assert.IsTrue(body.GetOrgans<IOrgan>().SelectMany(organ => organ.Needs).All(ids.Contains));
            Assert.IsTrue(body.GetOrgans<EyeOrgan>().All(eye => eye.Children.OfType<SensorBase>().Any()));
        }

        // Made again from its genome, each comes out the same as it was when its new mutations happened to a body it already had.
        foreach (var sabpole in population)
        {
            Phenotype again = new(sabpole.Genome, TestWorld.Default, sabpole.HueShift);

            CollectionAssert.AreEqual(getOrgans(sabpole), getOrgans(again));
            CollectionAssert.AreEquivalent(sabpole.Genome.Genes, again.Genome.Genes);
            CollectionAssert.AreEqual(getDormant(sabpole), getDormant(again));
            Assert.AreEqual(sabpole.Hue, again.Hue);
        }

        static (OrganId, OrganId?, bool, string)[] getOrgans(Phenotype sabpole)
            => [.. sabpole.Body.GetOrgans<IOrgan>().Select(organ => (organ.Id, organ.Parent?.Id, organ.IsUseless, string.Join(" ", sabpole.Body.GetAddedBy(organ.Id))))];

        static (GeneId, Gene)[] getDormant(Phenotype sabpole) => [.. sabpole.Genome.DormantGenes.Select(gene => (gene.Id, gene.Gene))];

        // Every kind of organ turned up somewhere.
        var kinds = population.SelectMany(sabpole => sabpole.Body.GetOrgans<IOrgan>()).Select(organ => organ.GetType()).Distinct().ToList();
        Type[] expected = [typeof(FinsOrgan), typeof(TailOrgan), typeof(EyeOrgan), typeof(ConeOrgan), typeof(NourishmentScentOrgan), typeof(FatherScentOrgan), typeof(MotherScentOrgan), typeof(MeatScentOrgan), typeof(StomachOrgan), typeof(ClawOrgan)];
        Assert.IsEmpty(expected.Except(kinds));
    }

    [TestMethod]
    public void ChildIsAGenerationAfterTheLaterOfItsParents()
    {
        var founder = Founders.Create(TestWorld.Default, new Random(1));
        var child = Phenotype.ChildOf(founder, founder, TestWorld.Default, [], new Random(1));
        var grandchild = Phenotype.ChildOf(founder, child, TestWorld.Default, [], new Random(1));

        Assert.AreEqual(0, founder.Generation);
        Assert.AreEqual(1, child.Generation);
        Assert.AreEqual(2, grandchild.Generation);
        Assert.AreEqual(2, new Phenotype(grandchild.Genome, TestWorld.Default).Generation);
    }
}
