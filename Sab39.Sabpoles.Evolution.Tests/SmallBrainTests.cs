using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class SmallBrainTests
{
    private readonly Random random = new(1);

    private float GetLikelihood<TMutation>(World world, Phenotype sabpole, IOrgan organ)
        where TMutation : class, IMutation<TMutation>
    {
        var type = (MutationType<TMutation>)MutationType<TMutation>.Instance;
        return type.GetLikelihood(new(type, world, sabpole, organ, this.random));
    }

    [TestMethod]
    public void NeuronsFormMoreReadilyTheFewerThereAre()
    {
        var world = Settings.CreateWorld();
        var rules = world.Get<BrainSettings>();
        var sabpole = Founders.Create(world, this.random);

        float likelihood() => GetLikelihood<FormAddingNeuronMutation>(world, sabpole, sabpole.Body.GetOrgans<ConnectionOrgan>().First());

        var before = likelihood();
        for (var count = 0; count < 24; count++)
        {
            if (count <= rules.FullBoostNeurons)
            {
                Assert.AreEqual(FormAddingNeuronMutation.Likelihood * rules.FirstNeuronBoost, likelihood(), 0.0001f);
            }
            else
            {
                Assert.IsLessThan(before, likelihood());
            }

            before = likelihood();
            sabpole = sabpole.Mutate<FormAddingNeuronMutation>(sabpole.Body.GetOrgans<ConnectionOrgan>().First().Id, this.random);
        }

        // Next to no difference by then.
        Assert.AreEqual(FormAddingNeuronMutation.Likelihood, likelihood(), FormAddingNeuronMutation.Likelihood * 0.02f);
    }

    [TestMethod]
    public void ConnectionsFormMoreReadilyTheFewerThereAre()
    {
        var world = Settings.CreateWorld();
        var founder = Founders.Create(world, this.random);
        var receptor = founder.Body.GetOrgans<IReceptor>().First();
        var count = founder.Body.GetOrgans<ConnectionOrgan>().Count();

        var rules = world.Get<BrainSettings>();
        var expected = 1 + ((rules.FirstConnectionBoost - 1) * float.Exp2(-count / rules.ConnectionBoostHalving));
        Assert.AreEqual(GainConnectionMutation.Likelihood * expected, GetLikelihood<GainConnectionMutation>(world, founder, receptor), 0.0001f);

        rules.FirstConnectionBoost = 1;
        Assert.AreEqual(GainConnectionMutation.Likelihood, GetLikelihood<GainConnectionMutation>(world, founder, receptor), 0.0001f);
    }
}
