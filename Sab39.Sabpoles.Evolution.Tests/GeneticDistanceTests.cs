using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class GeneticDistanceTests
{
    private const float Tolerance = 0.0001f;

    private static float GetDistance(Phenotype first, Phenotype second)
    {
        var distance = GeneticDistance.Between(first, second, TestWorld.Default);
        Assert.AreEqual(distance, GeneticDistance.Between(second, first, TestWorld.Default), Tolerance);

        return distance;
    }

    private static Phenotype Create(float adultRadius, params TestMutation[] mutations)
        => new(new(new(mutations), new Dictionary<GeneId, Gene> { [new(SabpoleBody.UniqueId, nameof(SabpoleBody.AdultRadius))] = new(adultRadius) }), TestWorld.Default);

    [TestMethod]
    public void SabpoleIsNoDifferentFromItself() => Assert.AreEqual(0, GetDistance(Create(1), Create(1)));

    [TestMethod]
    public void EachMutationThatOnlyOneHasCounts()
    {
        TestMutation shared = new("shared");

        Assert.AreEqual(0.03f, GetDistance(Create(1, shared, new("a"), new("b")), Create(1, shared, new("c"))), Tolerance);
        Assert.AreEqual(0.02f, GetDistance(Create(1), Create(1, new TestMutation("a") { DistanceFactor = 2 })), Tolerance);
    }

    [TestMethod]
    public void SomeTypesCountForMore()
    {
        var plain = Create(1);
        MutationOrigin origin = new("fins", 0, 0, 1, SabpoleBody.UniqueId);

        Assert.AreEqual(0.03f, GetDistance(plain, plain.With(new GainFinsMutation(origin, BlankWires.None))), Tolerance);
    }

    [TestMethod]
    public void GenesCountALittle()
    {
        // Half as far apart as could count, for one of the genes that a body has.
        var expected = 0.1f * 0.5f / SabpoleBodyOrganType.Instance.Genes.Count;
        Assert.AreEqual(expected, GetDistance(Create(1), Create(2)), Tolerance);

        Assert.AreEqual(2 * expected, GetDistance(Create(1), Create(8)), Tolerance);
    }

    [TestMethod]
    public void CircularGenesGoTheShortWayRound()
    {
        GeneType type = new("Circular", new() { Min = 0, Max = 360, DriftSize = 1, IsCircular = true });
        Assert.AreEqual(0.5f, type.GetDifference(355, 5, 1), Tolerance);
    }

    [TestMethod]
    public void FertilityFallsOffSuddenlyAroundTheMothersHalfFertileDistance()
    {
        var mother = Create(1).Body;
        var half = mother.HalfFertileDistance.Value;
        float infertility(float distance) => Mating.GetInfertility(TestWorld.Default, mother, distance);

        Assert.AreEqual(0, infertility(0));
        Assert.AreEqual(0.5f, infertility(half), Tolerance);
        Assert.IsLessThan(0.1f, infertility(half / 2));
        Assert.IsGreaterThan(0.95f, infertility(half * 1.5f));
        Assert.AreEqual(1, infertility(half * 3), Tolerance);
    }
}
