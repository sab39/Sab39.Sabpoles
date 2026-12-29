using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Always 1. A connection from it is how a neuron or effector leans when nothing else is coming in.
/// </summary>
[Organ]
public sealed class AlwaysOnReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<AlwaysOnReceptor>, IReceptor
{
    public static string Name => "always on";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "on";

    public static AlwaysOnReceptor Create(OrganContext context) => new(context);
}
