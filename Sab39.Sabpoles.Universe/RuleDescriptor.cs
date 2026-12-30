using System.Text.Json;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// One of the rules every world has a value of its own for: what it's called, what it does, and what it
/// can be.
/// </summary>
/// <remarks>
/// Every value is a float here, whatever type the rule is: 1 or 0 for one that's on or off.
/// </remarks>
/// <param name="name">What it's called in the code.</param>
public abstract class RuleDescriptor(string name)
{
    /// <summary>
    /// What it's called in the code.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// What it's called in a saved world.
    /// </summary>
    public string FileName { get; } = JsonNamingPolicy.CamelCase.ConvertName(name);

    /// <summary>
    /// What to call it on screen: its name as separate words.
    /// </summary>
    public string Label { get; } = InWords(name);

    /// <summary>
    /// What it does.
    /// </summary>
    public required string Summary { get; init; }

    /// <summary>
    /// Anything more there is to say about it, or nothing.
    /// </summary>
    public string Remarks { get; init; } = "";

    /// <inheritdoc cref="RuleAttribute.Group"/>
    public required string Group { get; init; }

    /// <inheritdoc cref="RuleAttribute.Min"/>
    public float Min { get; init; }

    /// <inheritdoc cref="RuleAttribute.Max"/>
    public float Max { get; init; } = float.PositiveInfinity;

    /// <inheritdoc cref="RuleAttribute.IsFixedOnceBuilt"/>
    public bool IsFixedOnceBuilt { get; init; }

    /// <summary>
    /// Whether it can only be a whole number.
    /// </summary>
    public virtual bool IsWhole => false;

    /// <summary>
    /// Whether it's just on or off.
    /// </summary>
    public virtual bool IsSwitch => false;

    /// <summary>
    /// Whether it makes sense for it to be changed to this.
    /// </summary>
    /// <remarks>
    /// Some values would hang the simulation or fill the world with NaNs. A saved world isn't held to it,
    /// so that whatever it was running with it can carry on with.
    /// </remarks>
    public bool IsValid(float value)
        => float.IsFinite(value) && value >= Min && value <= Max && (!IsWhole || (float.IsInteger(value) && value <= MaxWhole));

    /// <summary>
    /// The most a whole number can be: as far as a float can hold every one exactly.
    /// </summary>
    private const float MaxWhole = 1 << 24;

    /// <summary>
    /// What it is in a world.
    /// </summary>
    public abstract float this[World world] { get; set; }

    /// <summary>
    /// A name from the code as words, with only the first one starting with a capital.
    /// </summary>
    internal static string InWords(string name)
        => string.Concat(name.Select((letter, index) => index > 0 && char.IsUpper(letter) ? $" {char.ToLowerInvariant(letter)}" : $"{letter}"));
}
