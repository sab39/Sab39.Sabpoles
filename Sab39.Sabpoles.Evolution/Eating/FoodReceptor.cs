using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// How much there is to eat where a sabpole is: -1 for none, 0 for as much as half its own area, 1 for all of it or more. Whichever of plants and meat it's worse at eating counts for less: see <see cref="SabpoleBody.FoodOverlap"/>.
/// </summary>
[Organ]
public sealed class FoodReceptor(OrganContext context) : OrganBase<SabpoleBody>(context), IOrgan<FoodReceptor>, ISense
{
    public static string Name => "food";

    /// <summary>
    /// The ID it always has, since a sabpole only ever has one.
    /// </summary>
    public static OrganId UniqueId { get; } = "food";

    public static OrganId? BuiltInId => UniqueId;

    public static FoodReceptor Create(OrganContext context) => new(context);

    public float Read(Sabpole sabpole) => (2 * Parent.FoodOverlap) - 1;
}
