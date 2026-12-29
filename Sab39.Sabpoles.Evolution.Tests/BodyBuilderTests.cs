using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class BodyBuilderTests
{
    private static SabpoleBody CreateBody(params TestMutation[] mutations) => new Genome(new(mutations)).CreateBody();

    /// <summary>
    /// What's in a body besides what's built in.
    /// </summary>
    private static IEnumerable<IOrgan> GetOwnOrgans(SabpoleBody body) => body.Children.Where(organ => organ is TestOrgan);

    [TestMethod]
    public void MutationsAreAppliedInOrder()
    {
        List<string> applied = [];

        CreateBody(create("a", 2), create("b", 1), create("c", 1));

        // Once to find out which genes there are, and again to make the body.
        CollectionAssert.AreEqual(new[] { "b", "c", "a", "b", "c", "a" }, applied);

        TestMutation create(string id, int sequence) => new(id, (_, _) => applied.Add(id)) { Sequence = sequence };
    }

    [TestMethod]
    public void MutationWaitsForTheOrganItAppliesTo()
    {
        var body = CreateBody(TestMutation.Adding("a", "inner", "outer", 1), TestMutation.Adding("b", "outer", 2));

        var outer = Assert.ContainsSingle(GetOwnOrgans(body));
        var inner = Assert.ContainsSingle(outer.Children);

        Assert.AreEqual<OrganId>("outer", outer.Id);
        Assert.AreSame(body, outer.Parent);
        Assert.AreEqual<OrganId>("inner", inner.Id);
        Assert.AreSame(outer, inner.Parent);
        Assert.IsEmpty(inner.Children);
    }

    [TestMethod]
    public void MutationIsDormantWithoutTheOrganItAppliesTo()
        => Assert.IsEmpty(GetOwnOrgans(CreateBody(TestMutation.Adding("a", "inner", "outer"))));

    [TestMethod]
    public void OneMutationCanDoSeveralThings()
    {
        var body = CreateBody(new TestMutation("a", (body, builder) =>
        {
            var outer = builder.AddOrgan<TestOrgan>("outer", body);
            builder.AddOrgan<TestOrgan>("inner", outer);
        }));

        Assert.AreEqual<OrganId?>("outer", body.GetOrgan("inner")?.Parent?.Id);
        CollectionAssert.AreEqual(new MutationId[] { "a" }, body.GetAddedBy("inner"));
    }

    [TestMethod]
    public void EachBodyHasOrgansOfItsOwn()
    {
        Genome genome = new(new([TestMutation.Adding("a", "organ")]));

        Assert.AreNotSame(genome.CreateBody().GetOrgan("organ"), genome.CreateBody().GetOrgan("organ"));
    }

    [TestMethod]
    public void SameOrganInTheSamePlaceIsOnlyMadeOnce()
    {
        var body = CreateBody(TestMutation.Adding("a", "organ"), TestMutation.Adding("b", "organ"));

        Assert.ContainsSingle(GetOwnOrgans(body));
        CollectionAssert.AreEqual(new MutationId[] { "a", "b" }, body.GetAddedBy("organ"));
    }

    [TestMethod]
    [DataRow(1, 2)]
    [DataRow(2, 1)]
    public void SameOrganInTwoPlacesIsAnError(int toBody, int toOuter)
        => Assert.ThrowsExactly<InvalidOperationException>(() => CreateBody(
            TestMutation.Adding("outer", "outer"),
            TestMutation.Adding("a", "organ", toBody),
            TestMutation.Adding("b", "organ", "outer", toOuter)));

    [TestMethod]
    public void SameOrganOfTwoTypesIsAnError()
        => Assert.ThrowsExactly<InvalidOperationException>(() => CreateBody(
            TestMutation.Adding("a", "organ"),
            TestMutation.AddingGenes("b", "organ", SabpoleBody.UniqueId, 1)));

    [TestMethod]
    public void OrganWithTheBodysIdIsAnError()
        => Assert.ThrowsExactly<InvalidOperationException>(() => CreateBody(TestMutation.Adding("a", SabpoleBody.UniqueId)));

    [TestMethod]
    public void BodyItselfCannotBeRemoved()
        => Assert.ThrowsExactly<ArgumentException>(() => CreateBody(TestMutation.Removing("a", SabpoleBody.UniqueId, [])));

    [TestMethod]
    public void RemovingAnOrganTakesWhateverIsPartOfIt()
    {
        var body = CreateBody(TestMutation.Adding("a", "outer", 1), TestMutation.Adding("b", "inner", "outer", 2), TestMutation.Removing("c", "outer", ["a"], 3));

        Assert.IsEmpty(GetOwnOrgans(body));
        Assert.IsEmpty(body.GetAddedBy("outer"));
        Assert.IsEmpty(body.GetAddedBy("inner"));
    }

    [TestMethod]
    public void RemovingAnOrganLeavesOthersTheSameMutationAdded()
    {
        var body = CreateBody(
            new TestMutation("a", (body, builder) =>
            {
                builder.AddOrgan<TestOrgan>("first", body);
                builder.AddOrgan<TestOrgan>("second", body);
            }),
            TestMutation.Removing("b", "first", ["a"], 1));

        Assert.AreEqual<OrganId>("second", Assert.ContainsSingle(GetOwnOrgans(body)).Id);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    public void OrganAddedByAMutationTheRemovalDoesNotNameIsStillThere(int sequence)
    {
        var body = CreateBody(TestMutation.Adding("a", "organ", 1), TestMutation.Removing("b", "organ", ["a"], 2), TestMutation.Adding("c", "organ", sequence));

        Assert.ContainsSingle(GetOwnOrgans(body));
        CollectionAssert.AreEqual(new MutationId[] { "c" }, body.GetAddedBy("organ"));
    }

    [TestMethod]
    public void BuiltInOrgansCannotBeRemoved()
        => Assert.ThrowsExactly<ArgumentException>(() => CreateBody(TestMutation.Removing("a", "speed", [])));

    [TestMethod]
    [DataRow(1, 2)]
    [DataRow(2, 1)]
    public void PartOfAMutationCanWaitForSeveralOrgans(int first, int second)
    {
        TestMutation waiting = new("waiting", (body, builder) =>
        {
            builder.AddOrgan<TestOrgan>("now", body);
            builder.When(["first", "second"], () => builder.AddOrgan<TestOrgan>("later", body));
        });

        Assert.IsNull(CreateBody(waiting, TestMutation.Adding("a", "first", first)).GetOrgan("later"));

        var body = CreateBody(waiting, TestMutation.Adding("a", "first", first), TestMutation.Adding("b", "second", second));
        Assert.IsNotNull(body.GetOrgan("now"));
        CollectionAssert.AreEqual(new MutationId[] { "waiting" }, body.GetAddedBy("later"));
    }
}
