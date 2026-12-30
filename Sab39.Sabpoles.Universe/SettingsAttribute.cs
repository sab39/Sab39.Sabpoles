namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Marks a class whose properties are some of a world's settings, those with a <see cref="RuleAttribute"/>. Every world has one of its own, which
/// <see cref="World.Get"/> gives.
/// </summary>
/// <remarks>
/// It has to have a constructor without parameters, which leaves everything as it is unless a world says otherwise. It can have more settings than its
/// properties if it's an <see cref="IRuleSource"/>. Its source has to be embedded in its assembly, for what the comments say about each: see
/// <see cref="RuleCatalog"/>.
/// </remarks>
[AttributeUsage(AttributeTargets.Class)]
public sealed class SettingsAttribute : Attribute;

/// <summary>
/// A class of settings where some aren't properties, such as when there's one for each of something.
/// </summary>
public interface IRuleSource
{
    /// <summary>
    /// The rules that aren't properties. Every world's has the same ones.
    /// </summary>
    IEnumerable<RuleDescriptor> Rules { get; }
}
