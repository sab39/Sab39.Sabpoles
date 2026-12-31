using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Smells how fertile the ground is where its sabpole is, and which way it gets more nourished fastest.
/// </summary>
[Organ<ScentOrganType<NourishmentScentOrgan>>]
public sealed class NourishmentScentOrgan(OrganContext context) : ScentOrganBase(context), IScentOrgan<NourishmentScentOrgan>
{
    public static string Name => "scent of nourishment";

    public static OrganId UniqueId { get; } = "nourishmentScent";

    public static NourishmentScentOrgan Create(OrganContext context) => new(context);

    protected internal override void Smell(Sabpole sabpole)
    {
        var grid = sabpole.World.Grid;
        (Strength, Source) = (grid.FertilityAt(sabpole.Position), grid.NourishmentGradient(sabpole.Position));
    }
}
