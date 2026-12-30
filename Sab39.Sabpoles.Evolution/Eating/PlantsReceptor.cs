using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// How much plant a sabpole is overlapping: -1 for none, 0 for half its own area, 1 for all of it or more.
/// </summary>
[Organ]
public sealed class PlantsReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<PlantsReceptor>, ISense
{
    public static string Name => "plants";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "plants";

    public static OrganId? BuiltInId => UniqueId;

    public static PlantsReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => (2 * Parent.FoodOverlap) - 1;
}
