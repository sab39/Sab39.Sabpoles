using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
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
    public void NewFinsTailsAndEyesComeWithBlankWires()
    {
        for (var i = 0; i < 50; i++)
        {
            var fins = CreateFounder().Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random);
            Assert.HasCount(this.rules.BlankConnections, GetBlank(fins));
            Assert.IsTrue(GetBlank(fins).All(wire => wire.Target == ThrustEffector.UniqueId));
            Assert.IsTrue(GetBlank(fins).All(wire => wire.Plasticity.Value == this.rules.BlankPlasticity));

            var both = fins.Mutate<GainTailMutation>(SabpoleBody.UniqueId, this.random);
            Assert.HasCount(this.rules.BlankConnections, GetBlank(both).Where(wire => wire.Target == TurnEffector.UniqueId).ToList());

            // The other wire it comes with can be to any of them, and these are all to somewhere else.
            var eye = both.Mutate<GainEyeMutation>(SabpoleBody.UniqueId, this.random);
            var sensor = eye.Body.GetOrgans<SensorBase>().Single();
            Assert.HasCount(this.rules.BlankConnections, GetBlank(eye).Where(wire => wire.Source == sensor.Id).ToList());
            Assert.HasCount(this.rules.BlankConnections + 1, eye.Body.GetOrgans<ConnectionOrgan>().Where(wire => wire.Source == sensor.Id).ToList());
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

        Phenotype have(float weight)
        {
            brain.Restore(new([], [.. blank.Select(id => (id, weight, 0f, weight))], null));
            brain.NoteWhatToPassOn();
            return Phenotype.ChildOf(parent, parent, TestWorld.Default, [], this.random);
        }

        var unlearned = have(this.rules.BlankKeptWeight * 0.9f);
        Assert.HasCount(blank.Count, GetBlank(unlearned));

        var learned = have(0.4f);
        Assert.IsEmpty(GetBlank(learned));
        Assert.AreEqual(0.4f * this.rules.LearnedInheritance, blank.Average(id => ((ConnectionOrgan)learned.Body.Find(id)!).Weight.Value), 0.1f);
    }

    [TestMethod]
    public void BlankWiresAreLikelierToBeLostAndNothingFormsOnThem()
    {
        var sabpole = CreateFounder().Mutate<GainFinsMutation>(SabpoleBody.UniqueId, this.random);
        var blank = GetBlank(sabpole)[0];
        var lose = (MutationType<LoseConnectionMutation>)MutationType<LoseConnectionMutation>.Instance;

        Assert.AreEqual(LoseConnectionMutation.Likelihood * this.rules.BlankLossBoost, lose.GetLikelihood(new(lose, TestWorld.Default, sabpole, blank, this.random)), 0.0001f);

        var form = (MutationType<FormAddingNeuronMutation>)MutationType<FormAddingNeuronMutation>.Instance;
        Assert.IsNull(form.Create(new(form, TestWorld.Default, sabpole, blank, this.random)));
    }
}