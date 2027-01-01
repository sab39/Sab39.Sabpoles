using System.Numerics;

using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Somebody near enough to a sabpole to smell of being willing to mate with it, if they're well enough matched.
/// </summary>
/// <param name="Offset">The way to them.</param>
/// <param name="Distance">How far that is.</param>
/// <param name="Faded">How much of a smell is lost over that distance.</param>
/// <param name="AsFather">How strongly they smell of being willing to father, close up and to somebody they're perfectly matched with.</param>
/// <param name="AsMother">The same for mothering.</param>
/// <param name="InfertilityWithFather">The chance that the two would be infertile with them as the father.</param>
/// <param name="InfertilityWithMother">The same with them as the mother.</param>
public readonly record struct NearbyMate(Vector2 Offset, float Distance, float Faded, float AsFather, float AsMother, float InfertilityWithFather, float InfertilityWithMother);

/// <summary>
/// Everybody near enough to one sabpole to smell like that, looked for once for both of the senses that smell them, since nearly all sabpoles end up with both.
/// </summary>
internal sealed class NearbyMates
{
    private readonly List<NearbyMate> all = [];
    private bool isKnown;

    /// <summary>
    /// Has them looked for again the next time they're wanted, for when anybody might have moved or changed their mind.
    /// </summary>
    public void Forget() => this.isKnown = false;

    /// <summary>
    /// All of them, in the order of the world's squares.
    /// </summary>
    public List<NearbyMate> Find(Sabpole sabpole)
    {
        if (this.isKnown) return this.all;

        this.isKnown = true;
        this.all.Clear();

        var world = sabpole.World;
        var rules = world.Get<ScentSettings>();
        var (position, reach, least) = (sabpole.Position, rules.PheromoneReach, rules.LeastPheromone);
        var version = DistanceSettings.GetVersion(world);

        // A little further than that, so that rounding makes no difference to who's ruled out.
        var farthest = reach * reach * 1.001f;

        foreach (var thing in world.Grid.ThingsNear(position, reach))
        {
            if (thing == sabpole || thing is not Sabpole other) continue;

            // Most of what's near is too far away however well matched it is, so that's ruled out before working out how different it is.
            var offset = Torus.Offset(position, other.Position);
            if (offset.LengthSquared() > farthest) continue;

            var distance = offset.Length();
            var faded = distance / reach;
            if (faded >= 1) continue;

            var (asFather, asMother) = (float.Lerp(least, 1, other.WillingnessToFather), float.Lerp(least, 1, other.WillingnessToMother));
            if (faded >= asFather && faded >= asMother) continue;

            var (withFather, withMother) = sabpole.GetInfertilityWith(other, version);
            this.all.Add(new(offset, distance, faded, asFather, asMother, withFather, withMother));
        }

        return this.all;
    }
}
