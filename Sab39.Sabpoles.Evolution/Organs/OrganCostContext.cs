using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// What there is to go on for what a sabpole's organs of one type cost it, all of them together.
/// </summary>
/// <param name="world">The world it's in, or its mother is.</param>
/// <param name="body">The body they're in.</param>
/// <param name="organs">Every organ of the type, or of all the types that are counted together: see <see cref="IOrganType.CostGroup"/>. Not any that are useless.</param>
/// <param name="sabpole">Whose they are, or null if it hasn't been born yet.</param>
public sealed class OrganCostContext(World world, SabpoleBody body, IReadOnlyList<IOrgan> organs, Sabpole? sabpole)
{
    public World World { get; } = world;

    public SabpoleBody Body { get; } = body;

    public IReadOnlyList<IOrgan> Organs { get; } = organs;

    public Sabpole? Sabpole { get; } = sabpole;

    // Ways that costs commonly go up.

    /// <summary>
    /// How many organs there are, with each counting for more the more there are: see <see cref="SuperLinear"/>.
    /// </summary>
    /// <param name="steepAt">About how many it takes to get a lot dearer.</param>
    public float CountSuperLinearly(float steepAt) => SuperLinear.Of(Organs.Count, steepAt);

    /// <summary>
    /// How many organs there are, with each counting for this many times as much as the one before. The first counts for 1.
    /// </summary>
    public float CountMultiplying(float growth)
    {
        var (total, next) = (0f, 1f);
        for (var i = 0; i < Organs.Count; i++)
        {
            total += next;
            next *= growth;
        }

        return total;
    }
}

/// <summary>
/// What it costs a second to have something, whatever it's doing.
/// </summary>
/// <param name="PerArea">For each unit of body area.</param>
/// <param name="FullGrown">
/// For a full-grown sabpole, however big that is. One that's still growing pays less, in proportion to how much of its full-grown area it has.
/// </param>
public readonly record struct OrganUpkeep(float PerArea = 0, float FullGrown = 0);
