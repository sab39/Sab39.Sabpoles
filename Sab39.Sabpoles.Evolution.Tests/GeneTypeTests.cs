using Sab39.Sabpoles.Evolution.Genes;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class GeneTypeTests
{
    // A roll of 0.25 or 0.75 makes a random number from a normal distribution 0, give or take rounding.
    private const float PicksMother = 0.25f;
    private const float PicksFather = 0.75f;

    private static readonly GeneType straight = new("Straight", new() { Min = 0, Max = 10, DriftSize = 0.1f });
    private static readonly GeneType circular = new("Circular", new() { Min = 0, Max = 360, DriftSize = 5, IsCircular = true });
    private static readonly GeneType blended = new("Blended", new() { DriftSize = 0.1f, HasDimorphism = false });
    private static readonly GeneType unscaled = new("Unscaled", new() { Min = 0, Max = 10, DriftSize = 0.1f, IgnoresMutability = true });

    [TestMethod]
    [DataRow(-1f, 0f)]
    [DataRow(5f, 5f)]
    [DataRow(11f, 10f)]
    public void ValuesAreClamped(float value, float expected) => Assert.AreEqual(expected, straight.Normalize(value));

    [TestMethod]
    [DataRow(-10f, 350f)]
    [DataRow(360f, 0f)]
    [DataRow(730f, 10f)]
    public void CircularValuesWrapAround(float value, float expected) => Assert.AreEqual(expected, circular.Normalize(value));

    [TestMethod]
    [DataRow(350f, 20f, 5f)]
    [DataRow(20f, 350f, 5f)]
    [DataRow(100f, 200f, 150f)]
    public void CircularValuesBlendTheShortWayRound(float a, float b, float expected) => Assert.AreEqual(expected, circular.Lerp(a, b, 0.5f), 0.001f);

    [TestMethod]
    [DataRow(0f, PicksMother, 4f)]
    [DataRow(0f, PicksFather, 4f)]
    [DataRow(0.5f, PicksMother, 3f)]
    [DataRow(0.5f, PicksFather, 5f)]
    [DataRow(1f, PicksMother, 2f)]
    [DataRow(1f, PicksFather, 6f)]
    public void DimorphismLeansTowardsThePickedParent(float dimorphism, float roll, float expected)
        => Assert.AreEqual(expected, straight.Blend(new(2, dimorphism), new(6, dimorphism), 0.2f, new FixedRandom(roll)).Value, 0.001f);

    [TestMethod]
    public void DimorphismItselfIsTheMidpoint()
        => Assert.AreEqual(0.4f, straight.Blend(new(2, 0.2f), new(6, 0.6f), 0.2f, new Random(1)).Dimorphism, 0.001f);

    [TestMethod]
    public void WithoutDimorphismValuesAreTheMidpoint()
        => Assert.AreEqual(4, blended.Blend(new(2, 1), new(6, 1), 0.2f, new Random(1)).Value);

    [TestMethod]
    public void DriftIsAsBigAsItSaysTimesMutability()
    {
        Assert.AreEqual(0.1f, GetDeviation(straight, 1), 0.005f);
        Assert.AreEqual(0.05f, GetDeviation(straight, 0.5f), 0.0025f);
        Assert.AreEqual(0.1f, GetDeviation(unscaled, 0.5f), 0.005f);
    }

    private static float GetDeviation(GeneType type, float mutability)
    {
        Random random = new(1);
        return float.Sqrt(Enumerable.Range(0, 10_000).Average(_ => float.Pow(type.Drift(new(5), type.DriftSize, mutability, random).Value - 5, 2)));
    }

    [TestMethod]
    public void DriftStaysInRange()
    {
        Random random = new(1);
        Gene gene = new(10, 1);

        for (var i = 0; i < 1000; i++)
        {
            gene = straight.Drift(gene, straight.DriftSize, 1, random);
            Assert.IsInRange(0f, 10f, gene.Value);
            Assert.IsInRange(0f, 1f, gene.Dimorphism);
        }

        Assert.AreNotEqual(1, gene.Dimorphism);
    }
}
