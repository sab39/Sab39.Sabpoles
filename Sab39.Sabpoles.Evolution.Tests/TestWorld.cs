using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Tests;

/// <summary>
/// Somewhere for tests to happen where it makes no difference where that is.
/// </summary>
internal static class TestWorld
{
    /// <summary>
    /// A world with nothing changed. The same one every time, so its settings have to be left alone.
    /// </summary>
    public static World Default { get; } = Settings.CreateWorld();
}
