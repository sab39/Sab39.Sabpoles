using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

using Sab39.Sabpoles.Engine.Saving;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Every settable rule in <see cref="WorldRules"/> and <see cref="FixedForNow"/> together, by the
/// name it has in a saved world.
/// </summary>
/// <remarks>
/// The rules belong to the whole process, as <see cref="Randomness"/> does, so loading a world changes
/// them for any other session running in it.
/// </remarks>
public static class Rules
{
    private static readonly List<PropertyInfo> properties = [.. Settable(typeof(WorldRules)), .. Settable(typeof(FixedForNow))];

    // As they are the first time anything here is used, which has to be before anything changes them.
    private static readonly OrderedDictionary<string, float> defaults = Values;

    private static IEnumerable<PropertyInfo> Settable([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type)
        => type.GetProperties(BindingFlags.Public | BindingFlags.Static).Where(property => property.CanWrite);

    /// <summary>
    /// Every rule's value now.
    /// </summary>
    internal static OrderedDictionary<string, float> Values
    {
        get
        {
            OrderedDictionary<string, float> values = [];
            foreach (var property in properties) values[Files.Name(property.Name)] = Convert.ToSingle(property.GetValue(null), CultureInfo.InvariantCulture);

            return values;
        }
    }

    /// <summary>
    /// Rules that an older save can have and there's nothing for now, so they're ignored.
    /// </summary>
    private static readonly HashSet<string> retired =
    [
        "infertilityPerDistance",
        "founderHue", "founderMuscleStrength", "founderTailLength", "founderEyeFieldOfView", "founderSightRange", "founderConeHueWidth",
        "nourishmentDropInterval", "nourishmentDropPeak", "nourishmentDropSpread",
    ];

    /// <summary>
    /// The rules given, later ones over earlier, and the default for every other.
    /// </summary>
    internal static OrderedDictionary<string, float> WithDefaults(params IEnumerable<IReadOnlyDictionary<string, float>> given)
    {
        OrderedDictionary<string, float> all = [with(defaults)];
        foreach (var (name, value) in given.SelectMany(values => values))
        {
            if (retired.Contains(name)) continue;
            if (!all.ContainsKey(name)) throw new InvalidDataException($"This version has no rule called {name}.");

            all[name] = value;
        }

        return all;
    }

    /// <summary>
    /// Sets the rules given, and puts every other back to its default.
    /// </summary>
    internal static void Set(OrderedDictionary<string, float> values)
    {
        var all = WithDefaults(values);
        foreach (var property in properties)
        {
            property.SetValue(null, Convert.ChangeType(all[Files.Name(property.Name)], property.PropertyType, CultureInfo.InvariantCulture));
        }
    }
}
