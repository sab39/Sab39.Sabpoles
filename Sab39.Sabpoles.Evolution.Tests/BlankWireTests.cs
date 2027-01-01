using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Smell;
using Sab39.Sabpoles.Evolution.Vision;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class BlankWireTests
{
    private readonly Random random = new(1);

    private readonly BrainSettings rules = TestWorld.Default.Get<BrainSettings>();

    private Phenotype CreateFounder() => Founders.Create(TestWorld.Default, this.random);

    private static List<ConnectionOrgan> GetBlank(Phenotype sabpole) => [.. sabpole.Body.GetOrgans<ConnectionOrgan>().Where(connection => connection.IsBlank)];

    [TestMethod]
    public void NewReceptorsAndEffectorsComeWithNothingButBlankWires()
    {
        for (var i = 0; i < 50; i++)
        {
            var founder = CreateFounder();
            var fins = founder.Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random);
            Assert.HasCount(this.rules.BlankConnections, GetBlank(fins));
            Assert.IsTrue(GetBlank(fins).All(wire => wire.Target == ThrustEffector.UniqueId));
            Assert.IsTrue(GetBlank(fins).All(wire => wire.Plasticity.Value == this.rules.BlankPlasticity));

            var both = fins.Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random);
            Assert.HasCount(this.rules.BlankConnections, GetBlank(both).Where(wire => wire.Target == TurnEffector.UniqueId).ToList());
            Assert.HasCount(this.rules.BlankConnections, GetBlank(both).Where(wire => wire.Target == ThrustEffector.UniqueId).ToList(), "It had thrust already.");

            var eye = both.Mutate<GainEyeMutation>(SabpoleBody.UniqueId, this.random);
            var smelling = eye.Mutate<GainNourishmentScentMutation>(SabpoleBody.UniqueId, this.random);
            foreach (var receptor in smelling.Body.GetOrgans<ISense>().Where(sense => founder.Body.Find(sense.Id) is null))
            {
                Assert.HasCount(this.rules.BlankConnections, GetBlank(smelling).Where(wire => wire.Source == receptor.Id).ToList(), receptor.Id.Value);
            }

            Assert.HasCount(GetBlank(smelling).Count + founder.Body.GetOrgans<ConnectionOrgan>().Count(), smelling.Body.GetOrgans<ConnectionOrgan>().ToList());
        }
    }

    [TestMethod]
    public void NeuronsThatNoticeZeroGetNoBlankWiresIn()
    {
        var founder = CreateFounder().Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random);
        var on = founder.Body.GetOrgans<ConnectionOrgan>().First(connection => !connection.IsBlank).Id;

        void check<TMutation, TNeuron>(int into)
            where TMutation : class, IMutation<TMutation>
            where TNeuron : NeuronBase
        {
            var formed = founder.Mutate<TMutation>(on, this.random);
            var neuron = formed.Body.GetOrgans<TNeuron>().Single();
            Assert.HasCount(into, GetBlank(formed).Where(wire => wire.Target == neuron.Id).ToList());
            Assert.HasCount(this.rules.NeuronBlankConnections, GetBlank(formed).Where(wire => wire.Source == neuron.Id).ToList());
        }

        check<FormAddingNeuronMutation, AddingNeuron>(this.rules.NeuronBlankConnections);
        check<FormHighestNeuronMutation, HighestNeuron>(0);
        check<FormLowestNeuronMutation, LowestNeuron>(0);
    }

    [TestMethod]
    public void BlankWiresStayBlankUnlessEnoughIsLearned()
    {
        var parent = CreateFounder().Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random);
        var blank = GetBlank(parent).Select(wire => wire.Id).ToList();
        Brain brain = new(TestWorld.Default, parent.Body);

        Phenotype have(float weight, float push)
        {
            brain.Restore(new([], [.. blank.Select(id => (id, weight, 0f, push))], null, new(0.04f, 0, [])));
            brain.NoteWhatToPassOn();
            return Phenotype.ChildOf(parent, parent, TestWorld.Default, [], this.random);
        }

        var unlearned = have(this.rules.BlankKeptWeight * 0.9f, 1);
        Assert.HasCount(blank.Count, GetBlank(unlearned));

        // Chance would typically push it 0.2, so this is nothing special. Nor is anything that's gone the other way from where it was pushed.
        Assert.HasCount(blank.Count, GetBlank(have(0.4f, 0.2f * this.rules.BlankKeptBeyondChance * 0.99f)));
        Assert.HasCount(blank.Count, GetBlank(have(0.4f, -1)));

        var learned = have(0.4f, 0.2f * this.rules.BlankKeptBeyondChance * 1.01f);
        Assert.IsEmpty(GetBlank(learned));
        Assert.AreEqual(0.4f * this.rules.LearnedInheritance, blank.Average(id => ((ConnectionOrgan)learned.Body.Find(id)!).Weight.Value), 0.1f);
    }

    [TestMethod]
    public void BlankWiresAreLikelierToBeLostAndNeuronsRarelyFormOnThem()
    {
        var sabpole = CreateFounder().Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random);
        var blank = GetBlank(sabpole)[0];
        var used = sabpole.Body.GetOrgans<ConnectionOrgan>().First(connection => !connection.IsBlank);

        float likelihood<TMutation>(ConnectionOrgan connection)
            where TMutation : class, IMutation<TMutation>
        {
            var type = (MutationType<TMutation>)MutationType<TMutation>.Instance;
            return type.GetLikelihood(new(type, TestWorld.Default, sabpole, connection, this.random));
        }

        Assert.AreEqual(LoseBlankConnectionMutation.Likelihood, likelihood<LoseBlankConnectionMutation>(blank), 0.0001f);
        Assert.AreEqual(0, likelihood<LoseConnectionMutation>(blank));
        Assert.AreEqual(LoseConnectionMutation.Likelihood, likelihood<LoseConnectionMutation>(used), 0.0001f);
        Assert.AreEqual(0, likelihood<LoseBlankConnectionMutation>(used));
        Assert.IsGreaterThan(LoseConnectionMutation.Likelihood, LoseBlankConnectionMutation.Likelihood);

        // It never did anything, so not having it doesn't make a sabpole any different.
        var lost = sabpole.Mutate<LoseBlankConnectionMutation>(blank.Id, this.random);
        Assert.IsNull(lost.Body.Find(blank.Id));
        Assert.AreEqual(0, GeneticDistance.Between(sabpole, lost, TestWorld.Default), 0.0001f);

        var form = (MutationType<FormAddingNeuronMutation>)MutationType<FormAddingNeuronMutation>.Instance;
        Assert.AreEqual(
            form.GetLikelihood(new(form, TestWorld.Default, sabpole, used, this.random)) * this.rules.BlankNeuronChance,
            form.GetLikelihood(new(form, TestWorld.Default, sabpole, blank, this.random)),
            0.00001f);

        // It's still blank on the way out, and as easily learned.
        var formed = sabpole.Mutate<FormAddingNeuronMutation>(blank.Id, this.random);
        var neuron = Assert.ContainsSingle(formed.Body.GetOrgans<NeuronBase>());
        Assert.AreEqual(1, formed.GetConnection(blank.Source, neuron.Id)!.Weight.Value);

        var output = formed.GetConnection(neuron.Id, blank.Target)!;
        Assert.IsTrue(output.IsBlank);
        Assert.AreEqual(blank.Plasticity.Value, output.Plasticity.Value);
        Assert.IsFalse(neuron.IsUseless);
        Assert.IsFalse(neuron.IsConnected);
    }
}