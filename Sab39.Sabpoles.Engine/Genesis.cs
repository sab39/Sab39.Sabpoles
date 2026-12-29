using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What a new world can start from: its rules.
/// </summary>
/// <remarks>
/// Just a saved world that hasn't got anything in it yet, so any saved file without sabpoles does as
/// one too. The ones here are built in, from the folders in Genesis. What a founder is in each of them is there too, but nothing reads that:
/// for now they're all the same, from <see cref="Evolution.Founders"/>.
/// </remarks>
public static class Genesis
{
    /// <summary>
    /// The one whose rules are the defaults.
    /// </summary>
    public const string Classic = "classic";

    /// <summary>
    /// The one that's used unless another is asked for.
    /// </summary>
    public const string Default = "lively";

    /// <summary>
    /// The built-in ones, the default first: <c>gentle</c> has frequent drops of nourishment that are
    /// all different, and founders one at a time wherever there's food; <c>lively</c> is like it, but
    /// calmer water, with cheap growing, swimming and thinking, dearer resting, and aging by time as well; and
    /// <c>classic</c> has the same drop every time and founders five at a time well away from any other sabpole.
    /// </summary>
    public static IReadOnlyList<string> Names { get; } = [Default, "gentle", Classic];

    internal static SavedWorld Read(string name, IReadOnlyDictionary<string, float>? rules)
        => Names.Contains(name)
            ? SavedWorld.Read(file => Open($"{name}/{file}"), [], rules)
            : throw new ArgumentException($"There's no genesis called {name}.", nameof(name));

    private static Stream? Open(string path)
    {
        var assembly = typeof(Genesis).Assembly;

        // The folders in the names are however the machine it was built on writes them.
        var name = assembly.GetManifestResourceNames().FirstOrDefault(name => name.Replace('\\', '/') == $"Genesis/{path}");
        return name is null ? null : assembly.GetManifestResourceStream(name);
    }
}
