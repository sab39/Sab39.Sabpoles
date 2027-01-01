using System.Numerics;

using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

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
    /// How willing another sabpole is, from 0 to 1, in the way that this smells.
    /// </summary>
    protected abstract float GetWillingness(SabpoleBody other);

    /// <summary>
    /// Which of the two would be the mother.
    /// </summary>
    protected abstract Sabpole GetMother(Sabpole self, Sabpole other);

    protected internal override void Smell(Sabpole sabpole)
    {
        var rules = sabpole.World.Get<ScentSettings>();
        var (position, reach) = (sabpole.Position, rules.PheromoneReach);
        var (missing, source) = (1f, Vector2.Zero);

        // A little further than that, so that rounding makes no difference to who's ruled out.
        var farthest = reach * reach * 1.001f;

        foreach (var thing in sabpole.World.Grid.ThingsNear(position, reach))
        {
            if (thing == sabpole || thing is not Sabpole other) continue;

            // Most of what's near is too far away however well matched it is, so that's ruled out before working out how different it is.
            var offset = Torus.Offset(position, other.Position);
            if (offset.LengthSquared() > farthest) continue;

            var distance = offset.Length();
            var faded = distance / reach;
            if (faded >= 1) continue;

            var willing = float.Lerp(rules.LeastPheromone, 1, GetWillingness(other.Body));
            if (faded >= willing) continue;

            var mother = GetMother(sabpole, other);
            var match = 1 - mother.GetInfertilityWith(mother == sabpole ? other : sabpole);
            var smelt = (willing * match) - faded;
            if (smelt <= 0) continue;

            missing *= 1 - smelt;
            if (distance > 0) source += offset * (smelt / distance);
        }

        (Strength, Source) = (1 - missing, source);
    }
}
