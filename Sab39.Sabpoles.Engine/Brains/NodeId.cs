namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// A neural network node's identity, recording how it descends.
/// </summary>
/// <remarks>
/// A node that forms from scratch is named for its kind and numbered, the number going up each time
/// one forms: the founders' eyes are <c>eye1</c> and <c>eye2</c>, and their hidden nodes
/// <c>hidden1</c> to <c>hidden4</c>. Splitting a node gives its halves its ID with <c>a</c> and
/// <c>b</c> on the end, so <c>eye1</c> splits into <c>eye1a</c> and <c>eye1b</c>, and
/// <c>eye1a</c> into <c>eye1aa</c> and <c>eye1ab</c>. That is what lets two parents' networks be
/// lined up even after mutation has split nodes in one and not the other: a node matches its own
/// descendants by prefix.
/// </remarks>
public readonly record struct NodeId(string Path)
{
    /// <summary>
    /// The IDs of the two halves this node splits into.
    /// </summary>
    public (NodeId First, NodeId Second) Halves => (new($"{Path}a"), new($"{Path}b"));

    public override string ToString() => Path;
}
