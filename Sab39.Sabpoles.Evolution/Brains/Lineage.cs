using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// How a neuron came about by splitting, if it did.
/// </summary>
/// <param name="Unsplit">The ID of the neuron that first split.</param>
/// <param name="Path">Which half it's from each time, <c>A</c> or <c>B</c>. Empty for one that's never split.</param>
public readonly record struct Lineage(OrganId Unsplit, string Path)
{
    public bool IsHalf => Path.Length > 0;

    public Lineage First => this with { Path = $"{Path}A" };

    public Lineage Second => this with { Path = $"{Path}B" };

    /// <summary>
    /// What this is a half of. Only for a half.
    /// </summary>
    public Lineage Whole => this with { Path = Path[..^1] };

    /// <summary>
    /// Whether this came from <paramref name="other"/> by splitting, however many times.
    /// </summary>
    public bool IsSplitFrom(Lineage other) => Unsplit == other.Unsplit && Path.Length > other.Path.Length && Path.StartsWith(other.Path, StringComparison.Ordinal);
}
