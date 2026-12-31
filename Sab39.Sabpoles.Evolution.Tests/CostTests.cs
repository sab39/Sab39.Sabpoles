using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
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

        // The smallest there are, which count for less than one part. A tail comes with a neuron.
        Assert.AreEqual(FinsOrgan.Weakest * FinsOrgan.Weakest, GetCosts(founder.Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random)).Complexity, 0.0001f);
        Assert.AreEqual(1 + (TailOrgan.Shortest * TailOrgan.Shortest), GetCosts(founder.Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random)).Complexity, 0.0001f);
    }

    [TestMethod]
    public void SmallFinsAndGentleSwimmingCostMuchLess()
    {
        var world = Settings.CreateWorld();
        var rules = world.Get<MovementSettings>();

        float cost(float strength)
        {
            var body = new Phenotype(new(new([])), world).With(new TestMutation("fins", (body, builder) => builder.AddOrgan<FinsOrgan>(FinsOrgan.UniqueId, body, (nameof(FinsOrgan.Strength), new(strength))))).Body;
            return FinsOrgan.GetFullExertion(new(world, body, [body.GetOrgan<FinsOrgan>()!], null));
        }

        var squared = new[] { 0.1f, 0.5f, 1, 2 }.Select(cost).ToList();
        rules.SizeCostExponent = 1;
        var evenly = new[] { 0.1f, 0.5f, 1, 2 }.Select(cost).ToList();

        Assert.AreEqual(evenly[0] / 10, squared[0], 0.000001f);
        Assert.AreEqual(evenly[1] / 2, squared[1], 0.000001f);
        Assert.AreEqual(evenly[2], squared[2], 0.000001f);
        Assert.AreEqual(evenly[3] * 2, squared[3], 0.000001f);

        Assert.AreEqual(0.25f, MovementSettings.Raise(0.5f, rules.EffortCostExponent), 0.0001f);
        Assert.AreEqual(1, MovementSettings.Raise(1, rules.EffortCostExponent), 0.0001f);
        Assert.AreEqual(0.125f, MovementSettings.Raise(0.5f, 3), 0.0001f);
    }

    [TestMethod]
    public void NewFinsAndTailsOnlyWorkGently()
    {
        var able = CreateFounder().Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random).Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random);

        var thrust = able.GetOutput(ThrustEffector.UniqueId, [(PlantsReceptor.UniqueId, -1)]);
        Assert.IsInRange(0.2f, 0.35f, thrust);

        // As hard as it can ever be asked to turn: starving, with nourishment as far to one side as can be.
        Assert.IsInRange(0.15f, 0.35f, able.GetOutput(TurnEffector.UniqueId, [(NourishmentReceptor.UniqueId, 1), (EnergyReceptor.UniqueId, -1)]));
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
