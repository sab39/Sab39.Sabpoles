using System.Numerics;

using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Smells corpses.
/// </summary>
/// <remarks>
/// Each smells stronger the more meat there is in it, but never of more than 1: see <see cref="ScentSettings.HalfScentMeat"/>. That fades with distance, and several add up, in the same way as for
/// <see cref="PheromoneOrganBase"/>.
/// </remarks>
[Organ<ScentOrganType<MeatScentOrgan>>]
public sealed class MeatScentOrgan(OrganContext context) : ScentOrganBase(context), IScentOrgan<MeatScentOrgan>
{
    public static string Name => "scent of meat";

    public static OrganId UniqueId { get; } = "meatScent";

    public static MeatScentOrgan Create(OrganContext context) => new(context);

    /// <summary>
    /// Only with a stomach that works, or herbivores would learn to go after corpses.
    /// </summary>
    protected override float GetAppeal(Sabpole sabpole) => sabpole.Body.Stomach is null ? 0 : 1;

    protected override void Smell(Sabpole sabpole)
    {
        var rules = sabpole.World.Get<ScentSettings>();
        var (missing, source) = (1f, Vector2.Zero);
        var (reach, half) = (rules.MeatScentReach, rules.HalfScentMeat);

        // A little further than that, so that rounding makes no difference to who's ruled out.
        var farthest = reach * reach * 1.001f;

        foreach (var (corpse, offset) in sabpole.World.Grid.CorpsesNear(sabpole.Position, reach))
        {
            // Nothing smells from further than that, however much meat there is, so that's ruled out before working out how much there is.
            if (offset.LengthSquared() > farthest) continue;

            var distance = offset.Length();
            var smelt = 1 - float.Exp2(-corpse.Meat / half) - (distance / reach);
            if (smelt <= 0) continue;

            missing *= 1 - smelt;
            if (distance > 0) source += offset * (smelt / distance);
        }

        (Strength, Source) = (1 - missing, source);
    }
}