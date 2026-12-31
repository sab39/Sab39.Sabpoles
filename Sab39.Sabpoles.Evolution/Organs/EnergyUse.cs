using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// Something sabpoles spend energy on, for telling how much goes on what. Those that are only for some organs are with those.
/// </summary>
/// <remarks>
/// Not a record, since they're looked up several times a tick, which is much quicker when each is only the same as itself.
/// </remarks>
/// <param name="name">What it's called in the code, and in a saved world.</param>
/// <param name="label">What to call it on screen. Any with the same label are shown as one.</param>
public sealed class EnergyUse(string name, string label)
{
    public string Name { get; } = name;

    public string Label { get; } = label;

    private const string BirthLabel = "pregnancy and birth";

    /// <summary>
    /// Being alive, and having whatever organs don't say otherwise.
    /// </summary>
    public static EnergyUse Upkeep { get; } = new(nameof(Upkeep), "being alive");

    public static EnergyUse Growth { get; } = new(nameof(Growth), "growing");
    public static EnergyUse Healing { get; } = new(nameof(Healing), "healing");
    public static EnergyUse Mating { get; } = new(nameof(Mating), "mating");
    public static EnergyUse Pregnancy { get; } = new(nameof(Pregnancy), BirthLabel);
    public static EnergyUse Birth { get; } = new(nameof(Birth), BirthLabel);

    public override string ToString() => Name;
}

/// <summary>
/// Finds everything there is to spend energy on.
/// </summary>
public static class EnergyUses
{
    /// <summary>
    /// Everything, once each: what every sabpole does, and whatever any type of organ says its costs are for.
    /// </summary>
    public static ImmutableArray<EnergyUse> All { get; } =
    [
        .. OrganTypes.All
            .SelectMany(type => new[] { type.UpkeepUse, type.ExertionUse })
            .Prepend(EnergyUse.Upkeep)
            .Concat([EnergyUse.Growth, EnergyUse.Healing, EnergyUse.Mating, EnergyUse.Pregnancy, EnergyUse.Birth])
            .Distinct(),
    ];

    private static readonly FrozenDictionary<EnergyUse, int> indices = All.Index().ToFrozenDictionary(pair => pair.Item, pair => pair.Index);

    /// <summary>
    /// Where something is in <see cref="All"/>.
    /// </summary>
    public static int IndexOf(EnergyUse use) => indices[use];
}
