using System.Collections.Immutable;
using System.Reflection;

using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Genes;

/// <summary>
/// The properties of a <typeparamref name="TOrgan"/> that are marked with <see cref="GeneAttribute"/>, and how to set them. Its type has one of these.
/// </summary>
/// <remarks>
/// Finding them takes reflection, but setting them doesn't.
/// </remarks>
public sealed class GeneProperties<TOrgan>
    where TOrgan : class, IOrgan
{
    private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private readonly ImmutableArray<(GeneType Type, Action<TOrgan, Gene> Set)> properties =
    [
        .. from property in typeof(TOrgan).GetProperties(AnyInstance)
           let attribute = property.GetCustomAttribute<GeneAttribute>()
           where attribute is not null
           orderby property.Name
           select (new GeneType(property.Name, attribute), GetSetter(property)),
    ];

    public GeneProperties()
    {
        Types = [.. this.properties.Select(property => property.Type)];
    }

    /// <summary>
    /// What each gene is, always in the same order.
    /// </summary>
    public IReadOnlyList<GeneType> Types { get; }

    /// <summary>
    /// Sets every gene of a new organ to its value in <paramref name="genes"/>, which has to have them all.
    /// </summary>
    public void Set(TOrgan organ, IReadOnlyDictionary<GeneId, Gene> genes)
    {
        foreach (var (type, set) in this.properties)
        {
            GeneId id = new(organ.Id, type.Name);
            set(organ, genes.TryGetValue(id, out var gene) ? gene : throw new ArgumentException($"There's no value for {id}.", nameof(genes)));
        }
    }

    private static Action<TOrgan, Gene> GetSetter(PropertyInfo property)
    {
        if (property.PropertyType != typeof(Gene)) throw new InvalidOperationException($"{typeof(TOrgan)}.{property.Name} is marked as a gene, but isn't a {nameof(Gene)}.");

        // A private setter is only there on the property of the class that declares it, not a derived one's.
        var setter = property.DeclaringType!.GetProperty(property.Name, AnyInstance)!.SetMethod
            ?? throw new InvalidOperationException($"{typeof(TOrgan)}.{property.Name} is a gene, so it has to have a setter, which can be private init.");

        return setter.CreateDelegate<Action<TOrgan, Gene>>();
    }
}
