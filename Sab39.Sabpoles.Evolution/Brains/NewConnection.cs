using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// Where a new connection goes, picked at random, and how strong it is, which is never very.
/// </summary>
public sealed record NewConnection(OrganId Target, float Weight)
{
    public static float PickWeight(World world, Random random) => random.NextGaussian() * world.Get<BrainSettings>().NewConnectionWeightSize;

    /// <summary>
    /// Picks where a connection could go from a new receptor, or null if there's nowhere.
    /// </summary>
    public static NewConnection? Pick(World world, SabpoleBody body, Random random) => Pick(world, [.. body.GetOrgans<IEffector>().Where(effector => !effector.IsUseless)], random);

    /// <summary>
    /// Picks where another connection could go from a receptor, or null if there's nowhere.
    /// </summary>
    public static NewConnection? Pick(World world, SabpoleBody body, IReceptor source, Random random)
        => Pick(
            world,
            [
                .. from effector in body.GetOrgans<IEffector>()
                   where !effector.IsUseless
                   where source.Constant != 0 || effector.NoticesZero
                   where body.Find(ConnectionOrgan.GetId(source.Id, effector.Id)) is null
                   select effector,
            ],
            random);

    private static NewConnection? Pick(World world, IReadOnlyList<IEffector> targets, Random random)
        => targets.Count == 0 ? null : new(targets[random.Next(targets.Count)].Id, PickWeight(world, random));
}
