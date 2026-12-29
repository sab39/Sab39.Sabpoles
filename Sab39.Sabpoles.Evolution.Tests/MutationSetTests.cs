using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class MutationSetTests
{
    [TestMethod]
    public void OrderAndDuplicatesMakeNoDifference()
    {
        TestMutation a = new("a");
        TestMutation b = new("b");

        CollectionAssert.AreEqual(new[] { a, b }, new MutationSet([b, a, b]).Mutations);
    }

    [TestMethod]
    public void WithAddsOneMutationAndLeavesTheOriginalAlone()
    {
        MutationSet original = new([new TestMutation("b")]);

        CollectionAssert.AreEqual(new[] { "a", "b" }, GetIds(original.With(new TestMutation("a"))));
        CollectionAssert.AreEqual(new[] { "b" }, GetIds(original));
    }

    [TestMethod]
    public void HueStartsFromTheUsualOne()
        => Assert.AreEqual(Hues.Starting, new MutationSet([]).Hue);

    [TestMethod]
    public void HueAddsUpEveryMutationsShift()
    {
        MutationSet mutations = new([new TestMutation("a") { HueShift = 100 }, new TestMutation("b") { HueShift = -5 }]);

        Assert.AreEqual(5, mutations.Hue, 0.001f);
    }

    [TestMethod]
    public void MutationsBothParentsHaveAreAlwaysInherited()
    {
        TestMutation shared = new("shared");
        MutationSet mother = new([shared, new TestMutation("mother")]);
        MutationSet father = new([shared, new TestMutation("father")]);

        CollectionAssert.AreEqual(new[] { "shared" }, GetIds(MutationSet.Inherit(mother, father, new FixedRandom(0.5f))));
        CollectionAssert.AreEqual(new[] { "father", "mother", "shared" }, GetIds(MutationSet.Inherit(mother, father, new FixedRandom(0.49f))));
    }

    [TestMethod]
    public void HalfOfWhatOnlyOneParentHasIsInherited()
    {
        MutationSet mother = new(Enumerable.Range(0, 10_000).Select(index => new TestMutation($"mother{index}")));
        MutationSet father = new(Enumerable.Range(0, 10_000).Select(index => new TestMutation($"father{index}")));

        var inherited = GetIds(MutationSet.Inherit(mother, father, new Random(1)));

        Assert.AreEqual(5000, inherited.Count(id => id.StartsWith("mother", StringComparison.Ordinal)), 200);
        Assert.AreEqual(5000, inherited.Count(id => id.StartsWith("father", StringComparison.Ordinal)), 200);
    }

    [TestMethod]
    public void WhichParentIsWhichMakesNoDifference()
    {
        MutationSet mother = new(Enumerable.Range(0, 100).Select(index => new TestMutation($"mother{index}")));
        MutationSet father = new(Enumerable.Range(0, 100).Select(index => new TestMutation($"father{index}")));

        CollectionAssert.AreEqual(
            GetIds(MutationSet.Inherit(mother, father, new Random(1))),
            GetIds(MutationSet.Inherit(father, mother, new Random(1))));
    }

    [TestMethod]
    public void BodyHasNestedOrgansWhateverOrderTheirMutationsAreIn()
    {
        // In order of ID, the inner organ comes before the one it's part of.
        var body = CreateBody(new("a") { Additions = [TestOrgan.Add("inner", "outer")] }, new("b") { Additions = [TestOrgan.Add("outer")] });

        var outer = Assert.ContainsSingle(body.Children);
        var inner = Assert.ContainsSingle(outer.Children);

        Assert.AreEqual<OrganId>("outer", outer.Id);
        Assert.AreSame(body, outer.Parent);
        Assert.AreEqual<OrganId>("inner", inner.Id);
        Assert.AreSame(outer, inner.Parent);
        Assert.IsEmpty(inner.Children);
    }

    [TestMethod]
    public void OrganWhoseParentIsMissingIsDormantUntilTheParentIsThere()
    {
        MutationSet mutations = new([new TestMutation("a") { Additions = [TestOrgan.Add("inner", "outer")] }]);

        Assert.IsTrue(mutations.HasOrgan("inner"));
        Assert.IsEmpty(mutations.CreateBody().Children);

        var both = mutations.With(new TestMutation("b") { Additions = [TestOrgan.Add("outer")] });

        Assert.IsNotNull(both.CreateBody().GetOrgan("inner"));
    }

    [TestMethod]
    public void OrganThatSeveralMutationsAddIsOnlyMadeOnce()
        => Assert.ContainsSingle(CreateBody(new("a") { Additions = [TestOrgan.Add("organ")] }, new("b") { Additions = [TestOrgan.Add("organ")] }).Children);

    [TestMethod]
    [DataRow("a", "b")]
    [DataRow("b", "a")]
    public void SameOrganInTwoPlacesIsAnError(string toBody, string toOuter)
    {
        MutationSet mutations = new(
        [
            new TestMutation(toBody) { Additions = [TestOrgan.Add("organ")] },
            new TestMutation(toOuter) { Additions = [TestOrgan.Add("outer"), TestOrgan.Add("organ", "outer")] },
        ]);

        Assert.ThrowsExactly<InvalidOperationException>(mutations.CreateBody);
    }

    [TestMethod]
    [DataRow("a", "b")]
    [DataRow("b", "a")]
    public void SameOrganInTwoPlacesIsAnErrorEvenIfOneOfThemIsMissing(string toBody, string toMissing)
    {
        MutationSet mutations = new(
        [
            new TestMutation(toBody) { Additions = [TestOrgan.Add("organ")] },
            new TestMutation(toMissing) { Additions = [TestOrgan.Add("organ", "missing")] },
        ]);

        Assert.ThrowsExactly<InvalidOperationException>(mutations.CreateBody);
    }

    [TestMethod]
    public void SameOrganInTwoPlacesIsAnErrorEvenIfOneOfThemIsRemoved()
    {
        // A child could inherit the first two without the third.
        MutationSet mutations = new(
        [
            new TestMutation("a") { Additions = [TestOrgan.Add("organ")] },
            new TestMutation("b") { Additions = [TestOrgan.Add("outer"), TestOrgan.Add("organ", "outer")] },
            new TestMutation("c") { Removals = [new("organ", ["a"])] },
        ]);

        Assert.ThrowsExactly<InvalidOperationException>(mutations.CreateBody);
    }

    [TestMethod]
    public void OrganWithTheBodysIdIsAnError()
        => Assert.ThrowsExactly<InvalidOperationException>(() => CreateBody(new TestMutation("a") { Additions = [TestOrgan.Add(SabpoleBody.UniqueId)] }));

    [TestMethod]
    public void EachBodyHasOrgansOfItsOwn()
    {
        MutationSet mutations = new([new TestMutation("a") { Additions = [TestOrgan.Add("organ")] }]);

        Assert.AreNotSame(mutations.CreateBody().GetOrgan("organ"), mutations.CreateBody().GetOrgan("organ"));
    }

    [TestMethod]
    [DataRow("a", "b")]
    [DataRow("b", "a")]
    public void RemovalWorksWhateverOrderTheMutationsAreIn(string adder, string remover)
    {
        MutationSet mutations = new(
        [
            new TestMutation(adder) { Additions = [TestOrgan.Add("organ")] },
            new TestMutation(remover) { Removals = [new("organ", [adder])] },
        ]);

        Assert.IsFalse(mutations.HasOrgan("organ"));
        Assert.IsEmpty(mutations.CreateBody().Children);
    }

    [TestMethod]
    public void RemovalLeavesTheSameOrganAddedByAMutationItDoesNotName()
    {
        MutationSet mutations = new(
        [
            new TestMutation("a") { Additions = [TestOrgan.Add("organ")] },
            new TestMutation("b") { Additions = [TestOrgan.Add("organ")] },
            new TestMutation("c") { Removals = [new("organ", ["a"])] },
        ]);

        Assert.IsTrue(mutations.HasOrgan("organ"));
        Assert.ContainsSingle(mutations.CreateBody().Children);
    }

    [TestMethod]
    public void RemovalLeavesOtherOrgansTheSameMutationAdds()
    {
        var body = CreateBody(
            new("a") { Additions = [TestOrgan.Add("first"), TestOrgan.Add("second")] },
            new("b") { Removals = [new("first", ["a"])] });

        Assert.AreEqual<OrganId>("second", Assert.ContainsSingle(body.Children).Id);
    }

    [TestMethod]
    public void RemovingAnOrganLeavesOutWhateverIsPartOfIt()
        => Assert.IsEmpty(CreateBody(
            new("a") { Additions = [TestOrgan.Add("outer"), TestOrgan.Add("inner", "outer")] },
            new("b") { Removals = [new("outer", ["a"])] }).Children);

    [TestMethod]
    public void RemoveNamesEveryMutationThatStillAddsTheOrgan()
    {
        MutationSet mutations = new(
        [
            new TestMutation("a") { Additions = [TestOrgan.Add("organ")] },
            new TestMutation("b") { Additions = [TestOrgan.Add("organ")] },
            new TestMutation("c") { Additions = [TestOrgan.Add("organ")] },
            new TestMutation("d") { Additions = [TestOrgan.Add("other")] },
            new TestMutation("e") { Removals = [new("organ", ["a"])] },
        ]);

        var removal = mutations.Remove("organ");

        Assert.IsNotNull(removal);
        Assert.AreEqual<OrganId>("organ", removal.Organ);
        CollectionAssert.AreEqual(new MutationId[] { "b", "c" }, removal.AddedBy);
        Assert.IsFalse(mutations.With(new TestMutation("f") { Removals = [removal] }).HasOrgan("organ"));
    }

    [TestMethod]
    public void RemoveIsNullWithoutTheOrgan()
        => Assert.IsNull(new MutationSet([]).Remove("organ"));

    private static SabpoleBody CreateBody(params TestMutation[] mutations) => new MutationSet(mutations).CreateBody();

    private static string[] GetIds(MutationSet mutations) => [.. mutations.Mutations.Select(mutation => mutation.Id.Value)];
}
