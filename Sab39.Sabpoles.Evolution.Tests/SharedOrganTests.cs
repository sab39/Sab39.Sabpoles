using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class SharedOrganTests
{
    private static Phenotype Create(params TestMutation[] mutations) => new(new(new(mutations)), TestWorld.Default);

    private static IEnumerable<Phenotype> GetChildren(Phenotype mother, Phenotype father)
        => Enumerable.Range(0, 200).Select(seed => Phenotype.ChildOf(mother, father, TestWorld.Default, [], new Random(seed)));

    [TestMethod]
    public void ChildAlwaysHasAnOrganThatBothParentsHave()
    {
        var children = GetChildren(Create(TestMutation.Adding("a", "organ")), Create(TestMutation.Adding("b", "organ"))).ToList();

        Assert.IsTrue(children.All(child => child.Body.Find("organ") is not null));

        // Either mutation, or sometimes both.
        Assert.IsTrue(children.Any(child => !child.Mutations.Contains("a")));
        Assert.IsTrue(children.Any(child => !child.Mutations.Contains("b")));
        Assert.IsTrue(children.Any(child => child.Mutations.Mutations.Length == 2));
    }

    [TestMethod]
    public void ChildDoesNotAlwaysHaveAnOrganThatOnlyOneParentHas()
    {
        var children = GetChildren(Create(TestMutation.Adding("a", "organ")), Create()).ToList();

        Assert.AreEqual(100, children.Count(child => child.Body.Find("organ") is not null), 30);
    }

    [TestMethod]
    public void OrgansInsideOthersAreKeptToo()
    {
        var mother = Create(TestMutation.Adding("a", "outer"), TestMutation.Adding("a1", "inner", "outer", 1));
        var father = Create(TestMutation.Adding("b", "outer"), TestMutation.Adding("b1", "inner", "outer", 1));

        Assert.IsTrue(GetChildren(mother, father).All(child => child.Body.Find("inner") is not null));
    }

    /// <summary>
    /// Undoes one mutation, and says so.
    /// </summary>
    private sealed class Undoing(MutationId id, OrganId organ, MutationId undone, int sequence) : IUndoingMutation
    {
        public IMutationType Type { get; } = new TestMutationType(_ => null);

        public MutationId Id { get; } = id;

        public int Sequence { get; } = sequence;

        public OrganId OrganId { get; } = organ;

        public System.Collections.Immutable.ImmutableArray<MutationId> Undone { get; } = [undone];

        public void ApplyTo(IOrgan organ, BodyBuilder builder) => builder.RemoveOrgan(organ, Undone);
    }

    [TestMethod]
    public void LosingItOnceDoesNotLoseItAgain()
    {
        // The father had the mother's mutation too, but lost what it did before getting the organ back another way.
        var mother = Create(TestMutation.Adding("a", "organ"));
        Phenotype father = new(new(new([TestMutation.Adding("a", "organ"), new Undoing("lose", "organ", "a", 1), TestMutation.Adding("b", "organ", 2)])), TestWorld.Default);

        Assert.IsNotNull(father.Body.Find("organ"));
        Assert.IsTrue(GetChildren(mother, father).All(child => child.Body.Find("organ") is not null));
    }

    [TestMethod]
    public void HardlyAnyAreMissingHoweverMuchHasEvolved()
    {
        // How many it is varies a lot from one lot of sabpoles to another.
        var lots = Enumerable.Range(1, 6).AsParallel().Select(CountMissing).ToList();

        Assert.IsLessThan(lots.Sum(lot => lot.Shared) / 200, lots.Sum(lot => lot.Missing));
    }

    /// <summary>
    /// How many organs both parents of a child had, over many generations, and how many of those the child didn't get.
    /// </summary>
    private static (int Shared, int Missing) CountMissing(int seed)
    {
        Random random = new(seed);
        Phenotype[] population = [.. Enumerable.Range(0, 20).Select(_ => Founders.Create(TestWorld.Default, random))];

        var (shared, missing) = (0, 0);
        for (var generation = 0; generation < 120; generation++)
        {
            population = [.. population.Select(mother =>
            {
                var father = population[random.Next(population.Length)];

                // Without any new mutations, which might really lose something.
                var plain = Phenotype.ChildOf(mother, father, TestWorld.Default, [], new Random(generation));
                foreach (var organ in mother.Body.GetOrgans<IOrgan>().Where(organ => father.Body.Find(organ.Id) is not null))
                {
                    shared++;
                    if (plain.Body.Find(organ.Id) is null) missing++;
                }

                return Phenotype.ChildOf(mother, father, TestWorld.Default, MutationTypes.All, random);
            })];
        }

        return (shared, missing);
    }
}
