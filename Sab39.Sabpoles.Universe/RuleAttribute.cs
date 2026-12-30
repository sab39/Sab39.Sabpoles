namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Marks one of a world's rules that can be changed, and says what it's to be shown with and what it can
/// be changed to: see <see cref="RuleDescriptor"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RuleAttribute(string group) : Attribute
{
    /// <summary>
    /// What kind of rule it is, for showing it with others like it.
    /// </summary>
    public string Group { get; } = group;

    /// <summary>
    /// The least it can be: 0 unless it says, and just over it for something that gets divided by.
    /// </summary>
    public float Min { get; init; }

    /// <summary>
    /// The most it can be, or infinity if there's no limit.
    /// </summary>
    public float Max { get; init; } = float.PositiveInfinity;

    /// <summary>
    /// Whether it can't be changed once there's a world laid out by it.
    /// </summary>
    public bool IsFixedOnceBuilt { get; init; }
}
