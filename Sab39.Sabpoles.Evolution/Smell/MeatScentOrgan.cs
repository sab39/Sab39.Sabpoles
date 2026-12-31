using System.Numerics;

using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Smells corpses.
/// </summary>
/// <remarks>
/// Each smells stronger the more there is to get out of it, but never of more than 1: see <see cref="ScentSettings.HalfMeatScent"/>. That fades with distance, and several add up, in the same way as for
/// <see cref="PheromoneOrganBase"/>.
/// </remarks>
[Organ<ScentOrganType<MeatScentOrgan>>]
public sealed class MeatScentOrgan(OrganContext context) : ScentOrganBase(context), IScentOrgan<MeatScentOrgan>
{
    public static string Name => "scent of meat";

    public static OrganId UniqueId { get; } = "meatScent";

    public static MeatScentOrgan Create(OrganContext context) => new(context);

    protected internal override void Smell(Sabpole sabpole)
    {
        var rules = sabpole.World.Get<ScentSettings>();
        var (missing, source) = (1f, Vector2.Zero);

        foreach (var (corpse, offset) in sabpole.World.Grid.CorpsesNear(sabpole.Position, rules.MeatScentReach))
        {
            var distance = offset.Length();
            var smelt = 1 - float.Exp2(-corpse.Sustenance / rules.HalfMeatScent) - (distance / rules.MeatScentReach);
            if (smelt <= 0) continue;

            missing *= 1 - smelt;
            if (distance > 0) source += offset * (smelt / distance);
        }

        (Strength, Source) = (1 - missing, source);
    }
}