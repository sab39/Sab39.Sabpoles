using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Smells how willing others nearby are to father.
/// </summary>
[Organ<ScentOrganType<FatherScentOrgan>>]
public sealed class FatherScentOrgan(OrganContext context) : PheromoneOrganBase(context), IScentOrgan<FatherScentOrgan>
{
    public static string Name => "scent of fathers";

    public static OrganId UniqueId { get; } = "fatherScent";

    public static FatherScentOrgan Create(OrganContext context) => new(context);

    protected override float GetWillingness(SabpoleBody other) => other.WillingnessToFather;

    protected override SabpoleBody GetMother(SabpoleBody self, SabpoleBody other) => self;
}
