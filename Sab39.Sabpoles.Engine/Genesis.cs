using System.Text.Json;

using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What a new world can start from: its rules, and what a founder is.
/// </summary>
/// <remarks>
/// Just a saved world that hasn't got anything in it yet, so any saved file without sabpoles does as
/// one too. The ones here are built in, from the folders in Genesis.
/// </remarks>
public static class Genesis
{
    /// <summary>
    /// The one that's used unless another is asked for.
    /// </summary>
    public const string Default = "classic";

    /// <summary>
    /// The built-in ones, the default first: <c>classic</c> has the same drop of nourishment every
    /// time and founders five at a time well away from any other sabpole, and <c>gentle</c> has more
    /// frequent drops that are all different, and minimal founders one at a time wherever there's
    /// food.
    /// </summary>
    public static IReadOnlyList<string> Names { get; } = [Default, "gentle"];

    internal static SavedWorld Read(string name, IReadOnlyDictionary<string, float>? rules)
        => Names.Contains(name)
            ? SavedWorld.Read(file => Open($"{name}/{file}"), [], rules)
            : throw new ArgumentException($"There's no genesis called {name}.", nameof(name));

    /// <summary>
    /// What a founder is where nothing says.
    /// </summary>
    internal static GenomeFile DefaultFounder { get; } = ReadDefaultFounder();

    private static GenomeFile ReadDefaultFounder()
    {
        using var stream = Open($"{Default}/{SavedWorld.FounderName}")!;
        return JsonSerializer.Deserialize(stream, FilesContext.Default.GenomeFile)!;
    }

    private static Stream? Open(string path)
    {
        var assembly = typeof(Genesis).Assembly;

        // The folders in the names are however the machine it was built on writes them.
        var name = assembly.GetManifestResourceNames().FirstOrDefault(name => name.Replace('\\', '/') == $"Genesis/{path}");
        return name is null ? null : assembly.GetManifestResourceStream(name);
    }
}
