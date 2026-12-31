using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Healing;

/// <summary>
/// How healthy a sabpole is: -1 for nearly dead, 0 for half, 1 for perfect health, which it can only have while it's young.
/// </summary>
[Organ]
public sealed class HealthReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<HealthReceptor>, ISense
{
    public static string Name => "health";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "health";

    public static OrganId? BuiltInId => UniqueId;

    public static HealthReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => (2 * sabpole.Health) - 1;
}