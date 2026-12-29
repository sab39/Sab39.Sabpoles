using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class SabpoleTests
{
    /// <summary>
    /// Has one organ, <c>outer</c>, with <c>inner</c> inside it.
    /// </summary>
    private readonly Sabpole parent = new(new(new([new TestMutation("mutation") { Additions = [TestOrgan.Add("outer"), TestOrgan.Add("inner", "outer")] }])));

    [TestMethod]
    public void HueIsFromItsMutationsAndItsOwnShift()
        => Assert.AreEqual(20, new Sabpole(new(new([new TestMutation("mutation") { HueShift = 100 }])), 10).Hue, 0.001f);

    [TestMethod]
    public void ChildDoesNotInheritItsParentsOwnHueShifts()
    {
        Sabpole shifted = new(new(new([])), 50);

        // A roll of 0 gives the child no shift of its own.
        Assert.AreEqual(Hues.Starting, Sabpole.ChildOf(shifted, shifted, [], new FixedRandom(0)).Hue);
    }

    [TestMethod]
    public void EachInheritedOrganGetsAChanceAtEachTypeInOrder()
    {
        List<string> chances = [];
        TestMutationType first = new(context => record("first", context));
        TestMutationType second = new(context => record("second", context));

        Sabpole.ChildOf(this.parent, this.parent, [first, second], new Random(1));

        CollectionAssert.AreEqual(
            new[] { "first body", "second body", "first outer", "second outer", "first inner", "second inner" },
            chances);

        IMutation? record(string type, MutationContext context)
        {
            chances.Add($"{type} {context.Organ.Id}");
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
            contexts.Add(context);
            return null;
        });

        var child = Sabpole.ChildOf(this.parent, this.parent, [type], random);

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
        TestMutationType type = new(context => context.Organ is SabpoleBody ? new TestMutation("new") { Additions = [TestOrgan.Add("new")] } : null);

        var child = Sabpole.ChildOf(this.parent, this.parent, [type], new Random(1));

        CollectionAssert.AreEqual(new MutationId[] { "mutation", "new" }, child.Mutations.Mutations.Select(mutation => mutation.Id).ToArray());
        Assert.IsNotNull(child.Body.GetOrgan("inner"));
        Assert.IsNotNull(child.Body.GetOrgan("new"));
        Assert.IsNull(this.parent.Body.GetOrgan("new"));
    }

    [TestMethod]
    public void LaterChancesSeeEarlierMutationsButNewOrgansGetNone()
    {
        List<OrganId> chances = [];
        TestMutationType adding = new(context => context.Organ is SabpoleBody ? new TestMutation("new") { Additions = [TestOrgan.Add("new")] } : null);
        TestMutationType watching = new(context =>
        {
            Assert.IsNotNull(context.Sabpole.Body.GetOrgan("new"));
            chances.Add(context.Organ.Id);
            return null;
        });

        Sabpole.ChildOf(this.parent, this.parent, [adding, watching], new Random(1));

        CollectionAssert.AreEqual(new OrganId[] { "body", "outer", "inner" }, chances);
    }

    [TestMethod]
    public void OrgansThatAreRemovedGetNoMoreChances()
    {
        List<OrganId> chances = [];
        TestMutationType removing = new(context => context.Organ.Id == "outer" ? new TestMutation("new") { Removals = [context.Sabpole.Mutations.Remove("outer")!] } : null);
        TestMutationType watching = new(context =>
        {
            chances.Add(context.Organ.Id);
            return null;
        });

        var child = Sabpole.ChildOf(this.parent, this.parent, [removing, watching], new Random(1));

        CollectionAssert.AreEqual(new OrganId[] { "body" }, chances);
        Assert.IsEmpty(child.Body.Children);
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

        static MutationId[] getIds(Sabpole sabpole) => [.. sabpole.Mutations.Mutations.Select(mutation => mutation.Id)];
    }

    /// <summary>
    /// The first of a small population after many generations, starting from nothing.
    /// </summary>
    private static Sabpole Breed(int seed)
    {
        Random random = new(seed);
        Sabpole[] population = [.. Enumerable.Range(0, 10).Select(_ => new Sabpole(new(new([]))))];

        for (var generation = 0; generation < 100; generation++)
        {
            population = [.. population.Select(mother => Sabpole.ChildOf(mother, population[random.Next(population.Length)], TypeTests.AllMutationTypes, random))];
        }

        return population[0];
    }
}
