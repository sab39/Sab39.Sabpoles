using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

internal static class EyeRarity
{
    /// <summary>
    /// What to multiply the chance of another eye by: it's less for each one a sabpole has already, as <see cref="VisionSettings.EyeRarityExponent"/> says.
    /// </summary>
    public static float GetFactor(MutationContext context) => float.Exp2(-context.World.Get<VisionSettings>().EyeRarityExponent * context.Sabpole.Body.GetOrgans<EyeOrgan>().Count());
}
