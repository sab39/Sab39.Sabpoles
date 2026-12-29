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

        Assert.AreEqual(0, mean, 0.2f);
        Assert.AreEqual(Hues.ShiftSize, deviation, 0.2f);
        Assert.AreEqual(0.683f, withinOneDeviation, 0.01f);
    }

    [TestMethod]
    [DataRow(0f)]
    [DataRow(0.99999994f)]
    public void RandomShiftsAreFiniteAtTheExtremes(float roll)
        => Assert.IsTrue(float.IsFinite(Hues.RandomShift(new FixedRandom(roll))));
}
