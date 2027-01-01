using System.Numerics;
using System.Runtime.InteropServices;

using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// What the senses that smell how willing others are to mate have in common.
/// </summary>
/// <remarks>
/// Each other sabpole smells as strongly as it's willing, times how likely the two would be to be fertile together, and never quite of nothing: see
/// <see cref="ScentSettings.LeastPheromone"/>. That fades evenly with distance, by as much for a weak smell as for a strong one, so how far away it can be
/// smelt from is in proportion to how strong it is: see <see cref="ScentSettings.PheromoneReach"/>.
///
/// Smells from several add up, but never to more than 1, and seem to come from the average of where they are, the strongest counting most.
/// </remarks>
public abstract class PheromoneOrganBase(OrganContext context) : ScentOrganBase(context)
{
    /// <summary>
    /// How strongly somebody smells of what this smells, close up and perfectly matched, and the chance that the two would be infertile like that.
    /// </summary>
    protected abstract (float Willing, float Infertility) GetSmell(in NearbyMate mate);

    protected override void Smell(Sabpole sabpole)
    {
        var (missing, source) = (1f, Vector2.Zero);

        foreach (ref readonly var mate in CollectionsMarshal.AsSpan(sabpole.NearbyMates.Find(sabpole)))
        {
            var (willing, infertility) = GetSmell(mate);
            if (mate.Faded >= willing) continue;

            var match = 1 - infertility;
            var smelt = (willing * match) - mate.Faded;
            if (smelt <= 0) continue;

            missing *= 1 - smelt;
            if (mate.Distance > 0) source += mate.Offset * (smelt / mate.Distance);
        }

        (Strength, Source) = (1 - missing, source);
    }
}