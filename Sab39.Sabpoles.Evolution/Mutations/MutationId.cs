using System.Text.Json.Serialization;

using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// Which mutation one is. Every sabpole that's inherited the same mutation has it under the same ID, and no other mutation has that ID.
/// </summary>
[JsonConverter(typeof(Converter))]
public readonly record struct MutationId(string Value)
{
    private sealed class Converter() : IdConverter<MutationId>(value => new(value), id => id.Value);

    public static implicit operator MutationId(string value) => new(value);

    /// <summary>
    /// An ID for a new mutation: 8 letters, so it's very unlikely that there's another the same.
    /// </summary>
    public static MutationId Create(Random random) => new(string.Concat(random.GetItems<char>("abcdefghijklmnopqrstuvwxyz", 8)));

    /// <summary>
    /// An ID for the only organ this mutation adds: the same as its own.
    /// </summary>
    public OrganId GetOrganId() => new(Value);

    /// <summary>
    /// An ID for one of the organs this mutation adds, by number.
    /// </summary>
    public OrganId GetOrganId(int index) => new($"{Value}/{index}");

    /// <summary>
    /// An ID for one of the organs this mutation adds, by a name that means something.
    /// </summary>
    public OrganId GetOrganId(string name) => new($"{Value}/{name}");

    public override string ToString() => Value;
}
