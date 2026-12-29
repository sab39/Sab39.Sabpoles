using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// How hard a sabpole swims forward, or if it's negative, how hard it holds still over the ground.
/// </summary>
/// <remarks>
/// It can't swim backwards. <see cref="FinsOrgan"/> do the swimming, and holding still takes those and its <see cref="TailOrgan"/>
/// between them.
/// </remarks>
[Organ]
public sealed class ThrustEffector(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<ThrustEffector>, IEffector
{
    public static string Name => "thrust";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "thrust";

    public static ThrustEffector Create(OrganContext context) => new(context);
}
