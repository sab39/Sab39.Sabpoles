using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class PregnancyTests
{
    private const float Step = 0.05f;

    private static (Sabpole Mother, Pregnancy Pregnancy) Conceive(float energy, float patience = 1)
    {
        var world = Settings.CreateWorld();
        world.Get<ReproductionSettings>().PregnancyPatienceFraction = patience;

        Random random = new(1);
        var phenotype = Founders.Create(world, random);
        Sabpole mother = new(world, phenotype, phenotype.Body.AdultRadius.Value, energy);
        mother.Body.Conceive(Founders.Create(world, random), 0);

        return (mother, mother.Body.Pregnancy!);
    }

    /// <summary>
    /// How long it is until the child's due, for a mother who always has the same energy.
    /// </summary>
    private static float GetLength(Sabpole mother, Pregnancy pregnancy)
    {
        var seconds = 0f;
        while (!pregnancy.IsDue(mother))
        {
            pregnancy.Advance(Step, mother);
            seconds += Step;
            Assert.IsLessThan(1000, seconds);
        }

        return seconds;
    }

    [TestMethod]
    [DataRow(0.5f)]
    [DataRow(1f)]
    [DataRow(3f)]
    public void HungryMothersWaitExactlyAsLongAsTheyHavePatienceFor(float patience)
    {
        var (mother, pregnancy) = Conceive(0.01f, patience);

        Assert.AreEqual(pregnancy.Duration * (1 + patience), GetLength(mother, pregnancy), 2 * Step);
    }

    [TestMethod]
    public void WellFedMothersDoNotWait()
    {
        var (mother, pregnancy) = Conceive(100);

        Assert.AreEqual(pregnancy.Duration, GetLength(mother, pregnancy), 2 * Step);
        Assert.IsGreaterThan(4, pregnancy.Duration);
        Assert.IsLessThan(16, pregnancy.Duration);
    }

    [TestMethod]
    public void MothersWithoutPatienceNeverWait()
    {
        var (mother, pregnancy) = Conceive(0.01f, patience: 0);

        Assert.AreEqual(pregnancy.Duration, GetLength(mother, pregnancy), 2 * Step);
    }

    [TestMethod]
    public void HoldsMostOfWhatBirthTakesOnTop()
    {
        var (mother, pregnancy) = Conceive(100);
        GetLength(mother, pregnancy);

        Assert.AreEqual(0.8f * (pregnancy.DeliveryCost + pregnancy.ChildCapacity), mother.Capacity - mother.UsualCapacity, 0.001f);
    }
}
