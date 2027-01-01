using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Smell;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class HuesTests
{
    [TestMethod]
    [DataRow(0f, 0f)]
    [DataRow(270f, 270f)]
    [DataRow(360f, 0f)]
    [DataRow(370f, 10f)]
    [DataRow(-10f, 350f)]
    [DataRow(-360f, 0f)]
    [DataRow(-730f, 350f)]
    public void NormalizeBringsHuesIntoRange(float hue, float expected)
        => Assert.AreEqual(expected, Hues.Normalize(hue));

    [TestMethod]
    public void RandomShiftsAreNormallyDistributed()
    {
        Random random = new(1);
        float[] shifts = [.. Enumerable.Range(0, 100_000).Select(_ => Hues.RandomShift(random))];

        var mean = shifts.Average();
        var deviation = float.Sqrt(shifts.Average(shift => (shift - mean) * (shift - mean)));
        var withinOneDeviation = shifts.Count(shift => float.Abs(shift) < Hues.ShiftSize) / (float)shifts.Length;

        Assert.AreEqual(0, mean, 0.02f * Hues.ShiftSize);
        Assert.AreEqual(Hues.ShiftSize, deviation, 0.02f * Hues.ShiftSize);
        Assert.AreEqual(0.683f, withinOneDeviation, 0.01f);
    }

    [TestMethod]
    [DataRow(0f)]
    [DataRow(0.99999994f)]
    public void RandomShiftsAreFiniteAtTheExtremes(float roll)
        => Assert.IsTrue(float.IsFinite(Hues.RandomShift(new FixedRandom(roll))));

    [TestMethod]
    public void LosingABlankConnectionDoesNotChangeHueOrCountForAnything()
    {
        Random random = new(1);
        var finned = Founders.Create(TestWorld.Default, random).Mutate<GainFinsMutation>(SabpoleBody.UniqueId, random);
        var blank = finned.Body.GetOrgans<ConnectionOrgan>().First(connection => connection.IsBlank);
        var lost = finned.Mutate<LoseBlankConnectionMutation>(blank.Id, random);

        Assert.AreEqual(finned.Hue, lost.Hue);
        Assert.AreEqual(0, GeneticDistance.Between(finned, lost, TestWorld.Default), 0.0001f);
    }

    [TestMethod]
    public void BiggerChangesToWhatThereIsChangeHueMore()
    {
        Random random = new(1);
        var founder = Founders.Create(TestWorld.Default, random);

        float spread<TMutation>(IOrgan organ)
            where TMutation : class, IMutation<TMutation>
        {
            var type = (MutationType<TMutation>)MutationType<TMutation>.Instance;
            return float.Sqrt(Enumerable.Range(0, 4000).Average(_ => float.Pow(type.Create(new(type, TestWorld.Default, founder, organ, random))!.HueShift, 2)));
        }

        var body = founder.Body;
        Assert.AreEqual(3 * Hues.ShiftSize, spread<GainFinsMutation>(body), 0.15f * Hues.ShiftSize);
        Assert.AreEqual(3 * Hues.ShiftSize, spread<GainTailMutation>(body), 0.15f * Hues.ShiftSize);
        Assert.AreEqual(3 * Hues.ShiftSize, spread<GainEyeMutation>(body), 0.15f * Hues.ShiftSize);
        Assert.AreEqual(2 * Hues.ShiftSize, spread<GainMotherScentMutation>(body), 0.1f * Hues.ShiftSize);
        Assert.AreEqual(2 * Hues.ShiftSize, spread<FormAddingNeuronMutation>(body.GetOrgans<ConnectionOrgan>().First()), 0.1f * Hues.ShiftSize);
        Assert.AreEqual(Hues.ShiftSize, spread<LoseFinsMutation>(founder.Mutate<GainFinsMutation>(SabpoleBody.UniqueId, random).Body.Find(FinsOrgan.UniqueId)!), 0.05f * Hues.ShiftSize);
        Assert.AreEqual(Hues.ShiftSize / 2, spread<GainConnectionMutation>(body.Find("energy")!), 0.05f * Hues.ShiftSize);
    }
}
