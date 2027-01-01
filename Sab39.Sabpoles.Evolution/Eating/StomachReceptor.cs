using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// How full a sabpole's stomach is: -1 empty, 0 half full, 1 full.
/// </summary>
[Organ]
public sealed class StomachReceptor(OrganContext context) : OrganBase<StomachOrgan>(context), IOrgan<StomachReceptor>, ISense
{
    public static string Name => "stomach fullness";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "stomach/fullness";

    public static StomachReceptor Create(OrganContext context) => new(context);

    /// <summary>
    /// It goes with the stomach.
    /// </summary>
    public override bool IsUseless => Parent.IsUseless;

    public float Read(Sabpole sabpole) => (2 * Parent.GetFullness(sabpole)) - 1;
}