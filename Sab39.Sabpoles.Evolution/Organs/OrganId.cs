using System.Text.Json.Serialization;

namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// Which of a sabpole's organs one is. Organs with the same ID in two sabpoles are the same organ, whichever mutations they came from.
/// </summary>
/// <remarks>
/// The mutation that adds an organ picks its ID, and can pick any. One made from its own ID, by <c>MutationId.GetOrganId</c>,
/// is for an organ that only it can add. A fixed one is for an organ there's only ever one of, and one that
/// says what the organ is made from lets different mutations add the same thing.
/// </remarks>
[JsonConverter(typeof(Converter))]
public readonly record struct OrganId(string Value)
{
    private sealed class Converter() : IdConverter<OrganId>(value => new(value), id => id.Value);

    public static implicit operator OrganId(string value) => new(value);

    public override string ToString() => Value;
}
