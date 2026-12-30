using System.Collections.Immutable;

using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// Every setting that a world with sabpoles in it has: the world's own, and every class here that's marked with <see cref="SettingsAttribute"/>.
/// </summary>
public static class Settings
{
    public static RuleCatalog Catalog { get; } = new(typeof(World).Assembly, typeof(Settings).Assembly);

    /// <inheritdoc cref="RuleCatalog.All"/>
    public static ImmutableArray<RuleDescriptor> All => Catalog.All;

    /// <inheritdoc cref="RuleCatalog.Named"/>
    public static RuleDescriptor? Named(string fileName) => Catalog.Named(fileName);

    /// <summary>
    /// A new world that sabpoles can live in.
    /// </summary>
    /// <param name="rules">What's different about it, by the names rules have in a saved world.</param>
    /// <exception cref="InvalidDataException">There's no rule by one of the names.</exception>
    public static World CreateWorld(params IEnumerable<KeyValuePair<string, float>> rules) => new(Catalog, rules);
}
