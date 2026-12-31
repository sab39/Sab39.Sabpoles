using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class BrainTests
{
    private const float Tolerance = 0.0001f;

    private readonly Random random = new(1);

    private static readonly OrganId energyToEat = ConnectionOrgan.GetId("energy", "eat");

    /// <summary>
    /// Has a connection from <c>energy</c> to <c>eat</c>.
    /// </summary>
    private readonly Phenotype connected = new Phenotype(new(new([])), TestWorld.Default).Connect("connections", ("energy", "eat", 0.5f));

    private Phenotype Form<TMutation>()
        where TMutation : class, IMutation<TMutation>
        => this.connected.Mutate<TMutation>(energyToEat, this.random);

    private static NeuronBase GetNeuron(Phenotype sabpole) => Assert.ContainsSingle(sabpole.Body.GetOrgans<NeuronBase>());

    [TestMethod]
    public void ConnectionIsPartOfWhatItGoesTo()
    {
        var connection = this.connected.GetConnection("energy", "eat");

        Assert.IsNotNull(connection);
        Assert.AreEqual<OrganId>("energy", connection.Source);
        Assert.AreEqual<OrganId>("eat", connection.Parent.Id);
        Assert.AreEqual(0.5f, connection.Weight.Value);
        Assert.AreEqual(0.175f, connection.Plasticity.Value, Tolerance);
    }

    [TestMethod]
    public void WhatIsLearnedIsPassedOn()
    {
        this.connected.GetConnection("energy", "eat")!.PassedOnChange = 0.1f;

        var child = Phenotype.ChildOf(this.connected, this.connected, TestWorld.Default, [], new FixedRandom(0));

        Assert.AreEqual(0.6f, child.Genome.Genes[new(energyToEat, nameof(ConnectionOrgan.Weight))].Value, Tolerance);
    }

    [TestMethod]
    public void NewConnectionGoesSomewhereItDidNot()
    {
        var sabpole = this.connected;
        var count = sabpole.Body.GetOrgans<IEffector>().Count();

        // Until it's connected to every effector.
        for (var i = 1; i < count; i++) sabpole = sabpole.Mutate<GainConnectionMutation>("energy", this.random);

        Assert.AreEqual(count, sabpole.Body.GetOrgans<ConnectionOrgan>().Count(connection => connection.Source == "energy"));
        Assert.IsNull(NewConnection.Pick(TestWorld.Default, sabpole.Body, (IReceptor)sabpole.Body.Find("energy")!, this.random));
    }

    [TestMethod]
    public void AlwaysOffOnlyConnectsToHighestAndLowest()
    {
        Assert.IsNull(NewConnection.Pick(TestWorld.Default, this.connected.Body, (IReceptor)this.connected.Body.Find("off")!, this.random));

        var highest = Form<FormHighestNeuronMutation>();
        Assert.AreEqual(GetNeuron(highest).Id, NewConnection.Pick(TestWorld.Default, highest.Body, (IReceptor)highest.Body.Find("off")!, this.random)?.Target);
    }

    [TestMethod]
    [DataRow(0.04f, true)]
    [DataRow(-0.04f, true)]
    [DataRow(0.06f, false)]
    public void OnlyWeakConnectionsAreLost(float weight, bool isLost)
    {
        var sabpole = new Phenotype(new(new([])), TestWorld.Default).Connect("connections", ("energy", "eat", weight));
        var type = MutationType<LoseConnectionMutation>.Instance;
        var mutation = type.GetMutationFor(new(type, TestWorld.Default, sabpole, sabpole.Body.Find(energyToEat)!, new FixedRandom(0)));

        Assert.AreEqual(isLost, mutation is not null);
        if (mutation is not null) Assert.IsNull(sabpole.With(mutation).GetConnection("energy", "eat"));
    }

    [TestMethod]
    public void NeuronReplacesTheConnectionItFormsOn()
    {
        var formed = Form<FormAddingNeuronMutation>();
        var neuron = GetNeuron(formed);

        Assert.IsNull(formed.GetConnection("energy", "eat"));
        Assert.AreEqual(1, formed.GetConnection("energy", neuron.Id)?.Weight.Value);
        Assert.AreEqual(0.5f, formed.GetConnection(neuron.Id, "eat")?.Weight.Value);
    }

    [TestMethod]
    public void ChangeNeuronFormsBesideTheConnection()
    {
        var formed = Form<FormChangeNeuronMutation>();
        var neuron = GetNeuron(formed);

        Assert.IsNotNull(formed.GetConnection("energy", "eat"));
        Assert.IsNotNull(formed.GetConnection("energy", neuron.Id));
        Assert.IsNotNull(formed.GetConnection(neuron.Id, "eat"));
    }

    [TestMethod]
    public void EveryOtherKindOfNeuronStartsOutTheSame()
    {
        (OrganId, float) input = ("energy", 0.8f);
        var adding = Form<FormAddingNeuronMutation>().GetOutput("eat", input);

        Assert.AreEqual(float.Tanh(0.5f * float.Tanh(0.8f)), adding, Tolerance);
        Assert.AreEqual(adding, Form<FormMultiplyingNeuronMutation>().GetOutput("eat", input), Tolerance);
        Assert.AreEqual(adding, Form<FormHighestNeuronMutation>().GetOutput("eat", input), Tolerance);
        Assert.AreEqual(adding, Form<FormLowestNeuronMutation>().GetOutput("eat", input), Tolerance);
    }

    private static NeuronInput[] GetInputs(Phenotype sabpole, params (OrganId Source, float Signal)[] inputs)
        => [.. inputs.Select(input => new NeuronInput((IReceptor)sabpole.Body.Find(input.Source)!, input.Signal))];

    [TestMethod]
    public void NeuronsCombineTheirInputs()
    {
        check(Form<FormAddingNeuronMutation>(), 0.4f);
        check(Form<FormMultiplyingNeuronMutation>(), 0.5f * (1 - 0.3f + 0.2f));
        check(Form<FormHighestNeuronMutation>(), 0.5f);
        check(Form<FormLowestNeuronMutation>(), -0.3f);

        static void check(Phenotype sabpole, float expected)
            => Assert.AreEqual(expected, GetNeuron(sabpole).Combine(GetInputs(sabpole, ("energy", 0.5f), ("plants", -0.3f), ("speed", 0.2f)), TestWorld.Default), Tolerance);
    }

    [TestMethod]
    public void NeuronsWithNothingComingInDoNothing()
    {
        foreach (var sabpole in new[] { Form<FormAddingNeuronMutation>(), Form<FormMultiplyingNeuronMutation>(), Form<FormHighestNeuronMutation>(), Form<FormLowestNeuronMutation>(), Form<FormChangeNeuronMutation>() })
        {
            Assert.AreEqual(0, GetNeuron(sabpole).Combine([], TestWorld.Default));
        }
    }

    [TestMethod]
    public void ChangeNeuronGoesByChange()
    {
        var sabpole = Form<FormChangeNeuronMutation>();
        var neuron = GetNeuron(sabpole);
        var (low, high) = (GetInputs(sabpole, ("energy", 0.2f)), GetInputs(sabpole, ("energy", 0.7f)));

        Assert.AreEqual(0, neuron.Combine(low, TestWorld.Default));
        Assert.AreEqual(0.5f, neuron.Combine(high, TestWorld.Default), Tolerance);

        for (var i = 0; i < 1000; i++) neuron.Combine(high, TestWorld.Default);
        Assert.AreEqual(0, neuron.Combine(high, TestWorld.Default), Tolerance);
    }

    /// <summary>
    /// Has a neuron with other things coming in, itself included, and going to two places.
    /// </summary>
    private Phenotype CreateTangle<TMutation>()
        where TMutation : class, IMutation<TMutation>
    {
        var formed = Form<TMutation>();
        var neuron = GetNeuron(formed).Id;

        return formed.Connect("tangle", ("plants", neuron, -0.7f), (neuron, neuron, 0.3f), (neuron, "father", -0.6f), (neuron, "mother", 0.4f), ("mother", neuron, 0.2f));
    }

    private static readonly (OrganId, float)[] inputs = [("energy", 0.8f), ("plants", 0.5f)];

    private static void AssertSameOutputs(Phenotype expected, Phenotype actual)
    {
        foreach (var effector in new OrganId[] { "eat", "father", "mother" })
        {
            Assert.AreEqual(expected.GetOutput(effector, inputs), actual.GetOutput(effector, inputs), Tolerance);
        }
    }

    [TestMethod]
    public void SplittingAndMergingMakeNoDifferenceToWhatNeuronsDo()
    {
        check<FormAddingNeuronMutation>();
        check<FormMultiplyingNeuronMutation>();
        check<FormHighestNeuronMutation>();
        check<FormLowestNeuronMutation>();

        void check<TMutation>()
            where TMutation : class, IMutation<TMutation>
        {
            var whole = CreateTangle<TMutation>();

            var split = whole.Mutate<SplitNeuronMutation>(GetNeuron(whole).Id, this.random);
            Assert.AreEqual(2, split.Body.GetOrgans<NeuronBase>().Count());
            AssertSameOutputs(whole, split);

            var again = split.Mutate<SplitNeuronMutation>(split.Body.GetOrgans<NeuronBase>().First().Id, this.random);
            Assert.AreEqual(3, again.Body.GetOrgans<NeuronBase>().Count());
            AssertSameOutputs(whole, again);

            // The one that hasn't split again, so they're all merged.
            var merged = again.Mutate<LoseNeuronMutation>(again.Body.GetOrgans<NeuronBase>().First(neuron => neuron.Lineage.Path.Length == 1).Id, this.random);
            Assert.IsFalse(GetNeuron(merged).Lineage.IsHalf);
            AssertSameOutputs(whole, merged);
        }
    }

    [TestMethod]
    public void SplittingWhatComesInMakesNoDifferenceToAnyNeuron()
    {
        check<FormMultiplyingNeuronMutation>();
        check<FormHighestNeuronMutation>();
        check<FormLowestNeuronMutation>();

        void check<TMutation>()
            where TMutation : class, IMutation<TMutation>
        {
            // The neuron being tested forms on the connection from another.
            var first = Form<FormAddingNeuronMutation>();
            var source = GetNeuron(first).Id;
            var whole = first.Mutate<TMutation>(ConnectionOrgan.GetId(source, "eat"), this.random);
            var neuron = whole.Body.GetOrgans<NeuronBase>().First(neuron => neuron.Id != source).Id;
            whole = whole.Connect("others", ("plants", neuron, 0.6f));

            AssertSameOutputs(whole, whole.Mutate<SplitNeuronMutation>(source, this.random));
        }
    }

    [TestMethod]
    public void LosingANeuronBringsBackTheConnection()
    {
        var formed = Form<FormAddingNeuronMutation>();
        var lost = formed.Mutate<LoseNeuronMutation>(GetNeuron(formed).Id, this.random);

        Assert.IsEmpty(lost.Body.GetOrgans<NeuronBase>());
        Assert.AreEqual(0.5f, lost.GetConnection("energy", "eat")?.Weight.Value);
    }

    [TestMethod]
    public void SplitNeuronIsInheritedAsItIs()
    {
        var whole = CreateTangle<FormAddingNeuronMutation>();
        var split = whole.Mutate<SplitNeuronMutation>(GetNeuron(whole).Id, this.random);

        // Every value it has now is its own, rather than worked out from the neuron that split.
        Phenotype child = new(new(split.Mutations, split.Genome.Genes), TestWorld.Default);

        CollectionAssert.AreEquivalent(split.Genome.Genes, child.Genome.Genes);
        AssertSameOutputs(whole, child);
    }

    [TestMethod]
    public void NeuronsAreOnlyConnectedByWiresThatAreNotBlank()
    {
        var sabpole = new Phenotype(new(new([])), TestWorld.Default).With(new TestMutation("chain", (body, builder) =>
        {
            foreach (var id in new OrganId[] { "a", "b", "in", "out" }) builder.AddOrgan<AddingNeuron>(id, body);
            builder.Connect("energy", "a", 1);
            builder.Connect("a", "b", 0.01f);
            builder.Connect("b", "eat", -1);

            // Blank on one side or the other.
            builder.Connect("energy", "in", 0);
            builder.Connect("in", "eat", 1);
            builder.Connect("energy", "out", 1);
            builder.Connect("out", "eat", 0);
        }));

        CollectionAssert.AreEquivalent(new OrganId[] { "a", "b" }, sabpole.Body.GetOrgans<NeuronBase>().Where(neuron => neuron.IsConnected).Select(neuron => neuron.Id).ToArray());
        Assert.IsFalse(sabpole.Body.GetOrgans<NeuronBase>().Any(neuron => neuron.IsUseless));
        Assert.AreEqual(4, NeuronBase.Count.GetValue(sabpole.Body));
        Assert.AreEqual(2, NeuronBase.ConnectedCount.GetValue(sabpole.Body));
    }

    [TestMethod]
    public void NeuronsThatCannotDoAnythingAreUseless()
    {
        var sabpole = new Phenotype(new(new([])), TestWorld.Default).With(new TestMutation("loop", (body, builder) =>
        {
            // Nothing gets to the first two, and the third doesn't get anywhere.
            foreach (var id in new OrganId[] { "a", "b", "c", "used" }) builder.AddOrgan<AddingNeuron>(id, body);
            builder.Connect("a", "b", 1);
            builder.Connect("b", "a", 1);
            builder.Connect("off", "a", 1);
            builder.Connect("b", "eat", 1);
            builder.Connect("energy", "c", 1);
            builder.Connect("energy", "used", 1);
            builder.Connect("used", "eat", 1);
        }));

        Assert.AreEqual<OrganId>("used", Assert.ContainsSingle(sabpole.Body.GetOrgans<NeuronBase>().Where(neuron => !neuron.IsUseless)).Id);
        Assert.AreEqual(2, sabpole.Body.GetOrgans<ConnectionOrgan>().Count(connection => !connection.IsUseless));

        // Until there's a way through them.
        var used = sabpole.Connect("way in", ("energy", "a", 1));
        Assert.IsFalse(((NeuronBase)used.Body.Find("a")!).IsUseless);
        Assert.IsFalse(((NeuronBase)used.Body.Find("b")!).IsUseless);
        Assert.IsTrue(((NeuronBase)used.Body.Find("c")!).IsUseless);
    }
}
