using Sab39.Sabpoles.Evolution.Movement;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Tests;

[TestClass]
public sealed class MovementMutationTests
{
    [TestMethod]
    public void FinsCanBeGainedLostAndGainedAgain()
        => CheckGainingAndLosing<GainFinsMutation, LoseFinsMutation, FinsOrgan>(FinsOrgan.UniqueId);

    [TestMethod]
    public void TailCanBeGainedLostAndGainedAgain()
        => CheckGainingAndLosing<GainTailMutation, LoseTailMutation, TailOrgan>(TailOrgan.UniqueId);

    private static void CheckGainingAndLosing<TGain, TLose, TOrgan>(OrganId id)
        where TGain : class, IMutation<TGain>
        where TLose : class, IMutation<TLose>
        where TOrgan : class, IOrgan<TOrgan>
    {
        Random random = new FixedRandom(0);
        Sabpole without = new(new(new([])));

        var gained = mutate<TGain>(without, without.Body);
        var organ = gained.Body.GetOrgan<TOrgan>();
        Assert.IsNotNull(organ);
        Assert.AreEqual(id, organ.Id);

        Assert.IsNull(getMutation<TGain>(gained, gained.Body), "It already has one, so it can't gain another.");
        Assert.IsNull(getMutation<TLose>(gained, gained.Body), "Only the organ itself can be lost, not the body.");

        var lost = mutate<TLose>(gained, organ);
        Assert.IsNull(lost.Body.GetOrgan<TOrgan>());

        var regained = mutate<TGain>(lost, lost.Body);
        Assert.IsNotNull(regained.Body.GetOrgan<TOrgan>());

        IMutation? getMutation<TMutation>(Sabpole sabpole, IOrgan target)
            where TMutation : class, IMutation<TMutation>
        {
            var type = MutationType<TMutation>.Instance;
            return type.GetMutationFor(new(type, sabpole, target, random));
        }

        Sabpole mutate<TMutation>(Sabpole sabpole, IOrgan target)
            where TMutation : class, IMutation<TMutation>
        {
            var mutation = getMutation<TMutation>(sabpole, target);
            Assert.IsNotNull(mutation);

            return new(sabpole.Genome.With(mutation));
        }
    }
}
