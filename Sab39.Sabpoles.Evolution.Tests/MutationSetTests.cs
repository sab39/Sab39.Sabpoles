using Sab39.Sabpoles.Evolution.Mutations;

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
    public void MutationsAreInOrderOfSequenceThenId()
    {
        MutationSet mutations = new([new TestMutation("a") { Sequence = 2 }, new TestMutation("c") { Sequence = 1 }, new TestMutation("b") { Sequence = 1 }]);

        CollectionAssert.AreEqual(new[] { "b", "c", "a" }, GetIds(mutations));
        Assert.AreEqual(3, mutations.NextSequence);
        Assert.AreEqual(0, new MutationSet([]).NextSequence);
    }

    [TestMethod]
    public void DifferencesAreWhatOnlyOneOfThemHas()
    {
        MutationSet first = new([new TestMutation("a"), new TestMutation("b"), new TestMutation("c")]);
        MutationSet second = new([new TestMutation("c"), new TestMutation("d")]);

        CollectionAssert.AreEquivalent(new[] { "a", "b", "d" }, first.GetDifferences(second).Select(mutation => mutation.Id.Value).ToArray());
        CollectionAssert.AreEquivalent(new[] { "a", "b", "d" }, second.GetDifferences(first).Select(mutation => mutation.Id.Value).ToArray());
        Assert.IsEmpty(first.GetDifferences(first));
    }

    private static string[] GetIds(MutationSet mutations) => [.. mutations.Mutations.Select(mutation => mutation.Id.Value)];
}
