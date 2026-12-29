using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Vision;

internal static class EyeRarity
{
    /// <summary>
    /// What to multiply the chance of another eye by: each one a sabpole has already halves it.
    /// </summary>
    public static float GetFactor(MutationContext context) => float.Exp2(-context.Sabpole.Body.GetOrgans<EyeOrgan>().Count());
}
