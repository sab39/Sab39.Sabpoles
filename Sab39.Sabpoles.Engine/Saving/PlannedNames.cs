using System.Collections.Frozen;

using Sab39.Sabpoles.Engine.Brains;

namespace Sab39.Sabpoles.Engine.Saving;

/// <summary>
/// What each neuron and connection in a brain is called in a saved file, which is by the planned
/// names (see Docs/WIP/brains.md) rather than by today's <see cref="NodeId"/>s.
/// </summary>
/// <remarks>
/// An eye's connections are planned to come from its rods and each of its cones rather than from the
/// eye, so today's come from its one cone, and from its rods as well if it has any.
/// </remarks>
internal sealed class PlannedNames(BrainBlueprint brain)
{
    /// <summary>
    /// The planned input that's always at maximum: a node's bias is saved as a connection from it.
    /// </summary>
    public const string Fix = "fix";

    /// <summary>
    /// The one cone each eye has today.
    /// </summary>
    public const string Cone = "1C";

    public const string Rods = "R";

    // hidden4 does nothing in the founders, so its planned name is arbitrary.
    private static readonly FrozenDictionary<string, string> plannedRoots = new Dictionary<string, string>
    {
        ["eye1"] = "1E",
        ["eye2"] = "2E",
        ["eye3"] = "3E",
        ["energy"] = "nrg",
        ["food"] = "plt",
        ["hidden1"] = "nrgsat1N",
        ["hidden2"] = "fixmov1N",
        ["hidden3"] = "fixtrn1N",
        ["hidden4"] = "plteat1N",
        ["thrust"] = "mov",
        ["turn"] = "trn",
        ["father"] = "dad",
        ["mother"] = "mom",
        ["birth"] = "bab",
        ["eat"] = "eat",
        ["satisfaction"] = "sat",
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<string, string> todaysRoots = plannedRoots.ToFrozenDictionary(pair => pair.Value, pair => pair.Key);

    /// <summary>
    /// The planned name of a node, or of an eye as a whole.
    /// </summary>
    public static string Of(NodeId id)
    {
        var root = Root(id);
        return $"{plannedRoots[root]}{id.Path[root.Length..].ToUpperInvariant()}";
    }

    /// <summary>
    /// The node, or the eye as a whole, with a planned name.
    /// </summary>
    public static NodeId Parse(string name)
    {
        var root = name.TrimEnd('A', 'B');
        if (!todaysRoots.TryGetValue(root, out var todays)) throw new InvalidDataException($"This version can't have a neuron or eye called {name}.");

        return new($"{todays}{name[root.Length..].ToLowerInvariant()}");
    }

    /// <summary>
    /// The path of what a node was split from to begin with, or its own if it never was.
    /// </summary>
    public static string Root(NodeId id) => id.Path.TrimEnd('a', 'b');

    private readonly FrozenDictionary<NodeId, string> neurons = brain.Nodes.ToFrozenDictionary(
        node => node.Id,
        node => brain.Eyes.Any(eye => eye.Id == node.Id) ? $"{Of(node.Id)}{Cone}" : Of(node.Id));

    private readonly FrozenSet<NodeId> withRods = brain.Eyes.Where(eye => eye.Rods != 0).Select(eye => eye.Id).ToFrozenSet();

    /// <summary>
    /// The planned name of a node in this brain: an eye's being its cone's.
    /// </summary>
    public string this[NodeId id] => this.neurons[id];

    public string BiasOf(NodeId id) => $"{Fix}-{this[id]}";

    /// <summary>
    /// The connections one of today's is saved as: the same as it is, and from an eye's rods too if
    /// it has any.
    /// </summary>
    public IEnumerable<string> ConnectionsOf(ConnectionGene connection)
    {
        yield return $"{this[connection.From]}-{this[connection.To]}";
        if (this.withRods.Contains(connection.From)) yield return $"{Of(connection.From)}{Rods}-{this[connection.To]}";
    }
}
