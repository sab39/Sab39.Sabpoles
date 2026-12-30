using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Sab39.Sabpoles.Universe;

/// <summary>
/// Every rule a world can have, from every class marked with <see cref="SettingsAttribute"/> in some assemblies.
/// </summary>
/// <remarks>
/// So adding a rule is only adding a property. What each does is read from the comments on it, which is why
/// the source of those classes is embedded in their assemblies.
/// </remarks>
public sealed partial class RuleCatalog
{
    /// <param name="assemblies">Where to look. The rules are in the order these are in, then in order of the names of their classes.</param>
    public RuleCatalog(params IEnumerable<Assembly> assemblies)
    {
        SettingsTypes =
        [
            .. from assembly in assemblies
               from type in assembly.GetTypes().Where(type => type.IsDefined(typeof(SettingsAttribute))).OrderBy(type => type.Name, StringComparer.Ordinal)
               select type,
        ];

        All = [.. SettingsTypes.SelectMany(In)];
        this.byName = All.ToFrozenDictionary(rule => rule.FileName);
    }

    /// <summary>
    /// The classes of settings, each of which every world has one of.
    /// </summary>
    public ImmutableArray<Type> SettingsTypes { get; }

    /// <summary>
    /// Every rule, which is the order they're saved in.
    /// </summary>
    public ImmutableArray<RuleDescriptor> All { get; }

    private readonly FrozenDictionary<string, RuleDescriptor> byName;

    /// <summary>
    /// The rule with this name in a saved world, or null if there isn't one.
    /// </summary>
    public RuleDescriptor? Named(string fileName) => this.byName.GetValueOrDefault(fileName);

    private static IEnumerable<RuleDescriptor> In(Type type)
    {
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.IsDefined(typeof(RuleAttribute))).ToList();
        var comments = properties.Count > 0 ? CommentsIn(type) : [];

        var rules = properties.Select<PropertyInfo, RuleDescriptor>(property =>
        {
            var attribute = property.GetCustomAttribute<RuleAttribute>()!;
            var (summary, remarks) = comments.GetValueOrDefault(property.Name, ("", ""));

            return new PropertyRule(property)
            {
                Group = attribute.Group,
                Min = attribute.Min,
                Max = attribute.Max,
                IsFixedOnceBuilt = attribute.IsFixedOnceBuilt,
                Summary = summary,
                Remarks = remarks,
            };
        });

        return typeof(IRuleSource).IsAssignableFrom(type) ? [.. rules, .. ((IRuleSource)Activator.CreateInstance(type)!).Rules] : rules;
    }

    /// <summary>
    /// A rule that's a property of a class of settings.
    /// </summary>
    private sealed class PropertyRule(PropertyInfo property) : RuleDescriptor(property.Name)
    {
        private readonly PropertyInfo property = property;

        public override bool IsWhole => this.property.PropertyType == typeof(int);

        public override bool IsSwitch => this.property.PropertyType == typeof(bool);

        public override float this[World world]
        {
            get => Convert.ToSingle(this.property.GetValue(world.Get(this.property.DeclaringType!)), CultureInfo.InvariantCulture);
            set => this.property.SetValue(world.Get(this.property.DeclaringType!), Convert.ChangeType(value, this.property.PropertyType, CultureInfo.InvariantCulture));
        }
    }

    // What they do, from the comments.

    /// <summary>
    /// What the comments on each settable property in the embedded source of a class say.
    /// </summary>
    private static Dictionary<string, (string Summary, string Remarks)> CommentsIn(Type type)
    {
        using var stream = type.Assembly.GetManifestResourceStream($"Rules/{type.Name}.cs")
            ?? throw new InvalidOperationException($"The source of {type.Name} isn't embedded.");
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
            XElement { Name.LocalName: "see" } reference => $"\"{RuleDescriptor.InWords(LastPart(reference.Attribute("cref")?.Value ?? ""))}\"",
            _ => "",
        }));

        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static string LastPart(string reference) => reference[(reference.LastIndexOf('.') + 1)..];
}
