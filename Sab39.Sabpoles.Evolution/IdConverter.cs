using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// Reads and writes an ID as just a string.
/// </summary>
internal abstract class IdConverter<TId>(Func<string, TId> create, Func<TId, string> getValue) : JsonConverter<TId>
{
    private readonly Func<string, TId> create = create;
    private readonly Func<TId, string> getValue = getValue;

    public override TId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => this.create(reader.GetString() ?? throw new JsonException("An ID can't be null."));

    public override void Write(Utf8JsonWriter writer, TId value, JsonSerializerOptions options) => writer.WriteStringValue(this.getValue(value));
}
