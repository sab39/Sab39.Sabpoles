using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brain;

/// <summary>
/// Always 0.
/// </summary>
/// <remarks>
/// Only any use to a neuron that takes the highest or lowest of what comes in, to stop it going below or above 0.
/// </remarks>
[Organ]
public sealed class AlwaysOffReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<AlwaysOffReceptor>, IReceptor
{
    public static string Name => "always off";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "off";

    public static AlwaysOffReceptor Create(OrganContext context) => new(context);
}
