using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// Which graphs are on the dashboard, in order, as it's kept in a file or by the browser.
/// </summary>
internal static class DashboardLayout
{
    private const int Format = 1;

    public static byte[] Write(IEnumerable<Graph> graphs)
        => JsonSerializer.SerializeToUtf8Bytes(new(Format, [.. graphs.Select(graph => graph.Id)]), DashboardLayoutContext.Default.DashboardLayoutFile);

    /// <returns>The graphs, and the names of any that this version doesn't have.</returns>
    /// <exception cref="InvalidDataException">It isn't a layout, or not one this version can read.</exception>
    public static (List<Graph> Graphs, List<string> Unknown) Read(ReadOnlySpan<byte> json)
    {
        try
        {
            var file = JsonSerializer.Deserialize(json, DashboardLayoutContext.Default.DashboardLayoutFile) ?? throw new InvalidDataException("There's nothing in it.");
            if (file.Format != Format) throw new InvalidDataException($"It's in format {file.Format}, and this version can only read format {Format}.");

            List<string> ids = [.. file.Graphs.Distinct()];
            var known = Graph.All.ToDictionary(graph => graph.Id);

            return ([.. ids.Where(known.ContainsKey).Select(id => known[id])], [.. ids.Where(id => !known.ContainsKey(id))]);
        }
        catch (JsonException problem)
        {
            throw new InvalidDataException("It isn't a dashboard layout.", problem);
        }
    }
}

internal sealed record DashboardLayoutFile(int Format, string[] Graphs);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(DashboardLayoutFile))]
internal sealed partial class DashboardLayoutContext : JsonSerializerContext;
