using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// One of the rules every world has a value of its own for: what it's called, what it does, and what it
/// can be.
/// </summary>
/// <remarks>
/// They're the properties of <see cref="WorldRules"/> and <see cref="FixedForNow"/> that can be set, so
/// adding a rule is only adding a property. What each does is read from the comments on it, which is why
/// the source of those two classes is embedded in the assembly.
///
/// Every value is a float here, whatever type the rule is: 1 or 0 for one that's on or off.
/// </remarks>
public sealed partial class RuleDescriptor
{
    private readonly PropertyInfo property;

    private RuleDescriptor(PropertyInfo property, (string Summary, string Remarks) comments)
    {
        this.property = property;

        var attribute = property.GetCustomAttribute<RuleAttribute>() ?? throw new InvalidOperationException($"{property.Name} has no {nameof(RuleAttribute)}.");
        Group = attribute.Group;
        Min = attribute.Min;
        Max = attribute.Max;
        IsFixedOnceBuilt = attribute.IsFixedOnceBuilt;

        FileName = Files.Name(property.Name);
        Label = InWords(property.Name);
        (Summary, Remarks) = comments;
    }

    /// <summary>
    /// Every rule, in the order they're declared, which is the order they're saved in.
    /// </summary>
    public static ImmutableArray<RuleDescriptor> All { get; } = [.. In(typeof(WorldRules)), .. In(typeof(FixedForNow))];

    private static readonly FrozenDictionary<string, RuleDescriptor> byName = All.ToFrozenDictionary(rule => rule.FileName);

    /// <summary>
    /// The rule with this name in a saved world, or null if there isn't one.
    /// </summary>
    public static RuleDescriptor? Named(string fileName) => byName.GetValueOrDefault(fileName);

    private static IEnumerable<RuleDescriptor> In([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type)
    {
        var comments = CommentsIn(type.Name);

        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanWrite)
            .Select(property => new RuleDescriptor(property, comments.GetValueOrDefault(property.Name, ("", ""))));
    }

    /// <summary>
    /// What it's called in the code.
    /// </summary>
    public string Name => this.property.Name;

    /// <summary>
    /// What it's called in a saved world.
    /// </summary>
    public string FileName { get; }

    /// <summary>
    /// What to call it on screen: its name as separate words.
    /// </summary>
    public string Label { get; }

    /// <summary>
    /// What it does.
    /// </summary>
    public string Summary { get; }

    /// <summary>
    /// Anything more there is to say about it, or nothing.
    /// </summary>
    public string Remarks { get; }

    /// <inheritdoc cref="RuleAttribute.Group"/>
    public string Group { get; }

    /// <inheritdoc cref="RuleAttribute.Min"/>
    public float Min { get; }

    /// <inheritdoc cref="RuleAttribute.Max"/>
    public float Max { get; }

    /// <inheritdoc cref="RuleAttribute.IsFixedOnceBuilt"/>
    public bool IsFixedOnceBuilt { get; }

    /// <summary>
    /// Whether it can only be a whole number.
    /// </summary>
    public bool IsWhole => this.property.PropertyType == typeof(int);

    /// <summary>
    /// Whether it's just on or off.
    /// </summary>
    public bool IsSwitch => this.property.PropertyType == typeof(bool);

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
    public float this[World world]
    {
        get => Convert.ToSingle(this.property.GetValue(OwnerIn(world)), CultureInfo.InvariantCulture);
        set => this.property.SetValue(OwnerIn(world), Convert.ChangeType(value, this.property.PropertyType, CultureInfo.InvariantCulture));
    }

    private object OwnerIn(World world) => this.property.DeclaringType == typeof(WorldRules) ? world.Rules : world.FixedForNow;

    // What it does, from the comments.

    /// <summary>
    /// What the comments on each settable property in one of the embedded source files say.
    /// </summary>
    private static Dictionary<string, (string Summary, string Remarks)> CommentsIn(string typeName)
    {
        using var stream = typeof(RuleDescriptor).Assembly.GetManifestResourceStream($"Rules/{typeName}.cs")
            ?? throw new InvalidOperationException($"The source of {typeName} isn't embedded.");
        using StreamReader reader = new(stream);

        Dictionary<string, (string, string)> comments = [];
        List<string> comment = [];

        while (reader.ReadLine()?.Trim() is { } line)
        {
            if (line.StartsWith("///", StringComparison.Ordinal))
            {
                comment.Add(line[3..]);
                continue;
            }

            // Between the comment and what it's on.
            if (line.StartsWith('[')) continue;

            if (SettableProperty.Match(line) is { Success: true } match && comment.Count > 0)
            {
                var xml = XElement.Parse($"<comment>{string.Join('\n', comment)}</comment>");
                comments[match.Groups["name"].Value] = (AsText(xml.Element("summary")), AsText(xml.Element("remarks")));
            }

            comment.Clear();
        }

        return comments;
    }

    [GeneratedRegex(@"^public \w+ (?<name>\w+) \{ get; set; \}")]
    private static partial Regex SettableProperty { get; }

    /// <summary>
    /// What a part of a comment says, with whatever it refers to by name in words.
    /// </summary>
    private static string AsText(XElement? part)
    {
        if (part is null) return "";

        var text = string.Concat(part.DescendantNodes().Select(node => node switch
        {
            XText words => words.Value,
            XElement { Name.LocalName: "see" } reference => $"\"{InWords(LastPart(reference.Attribute("cref")?.Value ?? ""))}\"",
            _ => "",
        }));

        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static string LastPart(string reference) => reference[(reference.LastIndexOf('.') + 1)..];

    /// <summary>
    /// A name from the code as words, with only the first one starting with a capital.
    /// </summary>
    private static string InWords(string name)
        => string.Concat(name.Select((letter, index) => index > 0 && char.IsUpper(letter) ? $" {char.ToLowerInvariant(letter)}" : $"{letter}"));
}
