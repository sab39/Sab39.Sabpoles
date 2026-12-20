namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// A neural network node's identity, recording how it descends.
/// </summary>
/// <remarks>
/// The starting nodes have fixed names, and splitting a node gives its halves the parent's ID with
/// <c>.0</c> and <c>.1</c> on the end. That is what lets two parents' networks be lined up even
/// after mutation has split nodes in one and not the other: a node matches its own descendants by
/// prefix.
/// </remarks>
public readonly record struct NodeId(string Path)
{
    public override string ToString() => Path;
}
