using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// What a new world can start from: its rules.
/// </summary>
/// <remarks>
/// Just a saved world that hasn't got anything in it yet, so any saved file without sabpoles does as
/// one too. The ones here are built in, from the folders in Genesis.
/// </remarks>
public static class Genesis
{
    /// <summary>
    /// The one that's used unless another is asked for, whose rules are all just the defaults.
    /// </summary>
    public const string Default = "lively";

    /// <summary>
    /// The built-in ones, the default first.
    /// </summary>
    public static IReadOnlyList<string> Names { get; } = [Default];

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
