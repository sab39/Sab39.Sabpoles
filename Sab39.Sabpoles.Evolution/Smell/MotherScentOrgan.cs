using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Smells how willing others nearby are to mother.
/// </summary>
[Organ<ScentOrganType<MotherScentOrgan>>]
public sealed class MotherScentOrgan(OrganContext context) : PheromoneOrganBase(context), IScentOrgan<MotherScentOrgan>
{
    public static string Name => "scent of mothers";

    public static OrganId UniqueId { get; } = "motherScent";

    public static MotherScentOrgan Create(OrganContext context) => new(context);

    protected override float GetWillingness(SabpoleBody other) => other.WillingnessToMother;

    protected override Sabpole GetMother(Sabpole self, Sabpole other) => other;

    /// <summary>
    /// As far as it's ready to father, since a mother's no use to it otherwise.
    /// </summary>
    protected override float GetAppeal(Sabpole sabpole) => sabpole.Body.ReadinessToFather;
}
