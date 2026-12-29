using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Where a new connection goes, picked at random, and how strong it is, which is never very.
/// </summary>
public sealed record NewConnection(OrganId Target, float Weight)
{
    /// <summary>
    /// The standard deviation of a new connection's weight.
    /// </summary>
    private const float WeightSize = 0.1f;

    public static float PickWeight(Random random) => random.NextGaussian() * WeightSize;

    /// <summary>
    /// Picks where a connection could go from a new receptor, or null if there's nowhere.
    /// </summary>
    public static NewConnection? Pick(SabpoleBody body, Random random) => Pick([.. body.GetOrgans<IEffector>().Where(effector => !effector.IsUseless)], random);

    /// <summary>
    /// Picks where another connection could go from a receptor, or null if there's nowhere.
    /// </summary>
    public static NewConnection? Pick(SabpoleBody body, IReceptor source, Random random)
        => Pick(
            [
                .. from effector in body.GetOrgans<IEffector>()
                   where !effector.IsUseless
                   where source is not AlwaysOffReceptor || effector is HighestNeuron or LowestNeuron
                   where body.Find(ConnectionOrgan.GetId(source.Id, effector.Id)) is null
                   select effector,
            ],
            random);

    private static NewConnection? Pick(IReadOnlyList<IEffector> targets, Random random)
        => targets.Count == 0 ? null : new(targets[random.Next(targets.Count)].Id, PickWeight(random));
}
