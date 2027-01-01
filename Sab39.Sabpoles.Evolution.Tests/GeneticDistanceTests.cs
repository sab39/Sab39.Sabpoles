using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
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
        Assert.AreEqual(0.02f, GetDistance(Create(1), Create(1, new TestMutation("a") { Distance = 2 })), Tolerance);
    }

    [TestMethod]
    public void SomeTypesCountForMore()
    {
        var world = Settings.CreateWorld();
        world.Get<InheritanceSettings>().MutationDistanceSpread = 0;
        var plain = Create(1);

        MutationContext context = new(MutationType<GainFinsMutation>.Instance, world, plain, plain.Body, new Random(1));
        Assert.AreEqual(0.03f, GetDistance(plain, plain.With(new GainFinsMutation(context.CreateOrigin(), BlankWires.None))), Tolerance);
    }

    [TestMethod]
    public void OneMutationCanCountForMoreThanIsUsualForItsType()
    {
        var plain = Create(1);
        MutationOrigin create(float? distanceWeight)
            => new MutationContext(MutationType<GainFinsMutation>.Instance, TestWorld.Default, plain, plain.Body, new Random(1)).CreateOrigin(distanceWeight);

        var usual = create(null);
        var doubled = create(6);

        // Hue goes by the same number.
        Assert.AreEqual(2 * usual.Distance, doubled.Distance, Tolerance);
        Assert.AreEqual(2 * usual.HueShift, doubled.HueShift, Tolerance);
        Assert.AreEqual(0, create(0).Distance);
    }

    /// <summary>
    /// The same sabpole with fins, which are always from the same mutation, so that gaining a stomach doesn't bring any.
    /// </summary>
    private static Phenotype WithFins(Phenotype sabpole)
        => sabpole.With(new TestMutation("fins", (body, builder) =>
        {
            builder.AddOrgan<FinsOrgan>(FinsOrgan.UniqueId, body, (nameof(FinsOrgan.Strength), new(1)));
            builder.AddOrgan<ThrustEffector>(ThrustEffector.UniqueId, body);
        }));

    /// <summary>
    /// The same sabpole with its stomach a different size.
    /// </summary>
    private static Phenotype WithStomach(Phenotype sabpole, float size)
        => new(new(sabpole.Mutations, new Dictionary<GeneId, Gene>(sabpole.Genome.Genes) { [new(StomachOrgan.UniqueId, nameof(StomachOrgan.Size))] = new(size) }), TestWorld.Default);

    [TestMethod]
    public void DormantOrLostStomachsMakeNoDifference()
    {
        Random random = new(1);
        var never = WithFins(Create(1));
        var gained = never.Mutate<GainStomachMutation>(SabpoleBody.UniqueId, random);
        var (working, dormant) = (WithStomach(gained, 0.5f), WithStomach(gained, 0.2f));

        // With a stomach of its own, from a different mutation.
        var separate = WithStomach(WithFins(Create(2, new TestMutation("a"))).Mutate<GainStomachMutation>(SabpoleBody.UniqueId, random), 0.4f);

        Phenotype[] withoutOne = [dormant, working.Mutate<LoseStomachMutation>(StomachOrgan.UniqueId, random), dormant.Mutate<LoseStomachMutation>(StomachOrgan.UniqueId, random)];
        foreach (var sabpole in withoutOne)
        {
            Assert.AreEqual(0, GetDistance(never, sabpole));
            foreach (var other in new[] { working, separate, dormant, Create(3, new TestMutation("b")) })
            {
                Assert.AreEqual(GetDistance(never, other), GetDistance(sabpole, other), Tolerance);
            }
        }

        // One that works still counts, even compared with one that has the same mutation.
        Assert.IsGreaterThan(0.015f, GetDistance(never, working));
        Assert.IsGreaterThan(0.015f, GetDistance(dormant, working));
    }

    [TestMethod]
    public void WhichMutationAStomachCameFromMakesNoDifference()
    {
        Random random = new(1);
        var (first, second) = (WithFins(Create(1)).Mutate<GainStomachMutation>(SabpoleBody.UniqueId, random), WithFins(Create(1)).Mutate<GainStomachMutation>(SabpoleBody.UniqueId, random));

        Assert.AreEqual(0, GetDistance(first, second), Tolerance);
    }

    [TestMethod]
    public void StomachsCountByHowMuchBiggerTheyAreThanTheSmallestThatWorks()
    {
        var world = Settings.CreateWorld();
        var gained = WithFins(Create(1)).Mutate<GainStomachMutation>(SabpoleBody.UniqueId, new Random(1));
        var most = world.Get<MeatSettings>().MostDistantStomach;
        var (big, small, dormant) = (WithStomach(gained, 0.6f), WithStomach(gained, StomachOrgan.LeastWorking), WithStomach(gained, 0.2f));

        // How much it adds to how different they are otherwise.
        float added(Phenotype first, Phenotype second)
        {
            world.Get<MeatSettings>().StomachSizeDistance = 0;
            var without = GeneticDistance.Between(first, second, world);
            world.Get<MeatSettings>().StomachSizeDistance = 0.5f;

            return GeneticDistance.Between(first, second, world) - without;
        }

        Assert.AreEqual(0.5f * (most - StomachOrgan.LeastWorking), added(big, small), Tolerance);
        Assert.AreEqual(0.5f * 0.1f, added(big, WithStomach(gained, most - 0.1f)), Tolerance);
        Assert.AreEqual(0, added(big, WithStomach(gained, 1)), Tolerance);
        Assert.AreEqual(added(big, small), added(big, dormant), Tolerance);
        Assert.AreEqual(added(big, dormant), added(Create(1), big), Tolerance);
        Assert.AreEqual(0, added(small, dormant), Tolerance);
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
