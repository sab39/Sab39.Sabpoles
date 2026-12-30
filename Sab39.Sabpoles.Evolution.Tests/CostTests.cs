using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class CostTests
{
    private readonly Random random = new(1);

    private Phenotype CreateFounder() => Founders.Create(TestWorld.Default, this.random);

    private static BodyCosts GetCosts(Phenotype phenotype) => new(TestWorld.Default, phenotype.Body, sabpole: null);

    [TestMethod]
    public void EveryKindOfNeuronIsCountedTogether()
    {
        Assert.AreEqual(typeof(NeuronBase), OrganType<AddingNeuron>.Instance.CostGroup);
        Assert.AreEqual(OrganType<AddingNeuron>.Instance.CostGroup, OrganType<ChangeNeuron>.Instance.CostGroup);
        Assert.AreNotEqual(OrganType<FinsOrgan>.Instance.CostGroup, OrganType<TailOrgan>.Instance.CostGroup);
    }

    [TestMethod]
    public void ComplexityCountsParts()
    {
        var founder = CreateFounder();
        Assert.AreEqual(0, GetCosts(founder).Complexity);

        // A tail comes with a neuron.
        Assert.AreEqual(1, GetCosts(founder.Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random)).Complexity);
        Assert.AreEqual(2, GetCosts(founder.Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random)).Complexity);
    }

    [TestMethod]
    public void EachEyeCostsTwiceTheOneBefore()
    {
        var none = CreateFounder();
        var one = none.Mutate<GainEyeMutation>(SabpoleBody.UniqueId, this.random);
        var two = one.Mutate<GainEyeMutation>(SabpoleBody.UniqueId, this.random);

        // Each eye has one thing to see by. Two eyes cost three times what one does, shared between them.
        Assert.AreEqual(1, GetCosts(one).Complexity);
        Assert.AreEqual(3, GetCosts(two).Complexity);
    }

    [TestMethod]
    public void EverythingAnOrganCostsIsForSomethingThatIsCounted()
    {
        foreach (var type in OrganTypes.All)
        {
            Assert.Contains(type.UpkeepUse, EnergyUses.All);
            Assert.Contains(type.ExertionUse, EnergyUses.All);
        }

        Assert.HasCount(EnergyUses.All.Length, EnergyUses.All.Select(use => use.Name).Distinct());
    }
}
