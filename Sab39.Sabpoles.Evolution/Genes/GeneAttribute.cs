namespace Sab39.Sabpoles.Evolution.Genes;

/// <summary>
/// Makes a property of an organ one of its genes. It has to be a <see cref="Gene"/>, with a setter, which can be <c>private init</c>.
/// </summary>
/// <remarks>
/// It's set just after the organ is made, so the organ's constructor and initializers can't use it.
/// </remarks>
[AttributeUsage(AttributeTargets.Property)]
public sealed class GeneAttribute : Attribute
{
    public float Min { get; set; } = float.NegativeInfinity;

    public float Max { get; set; } = float.PositiveInfinity;

    /// <summary>
    /// The standard deviation of how much it changes in each child.
    /// </summary>
    public float DriftSize { get; set; }

    /// <summary>
    /// Whether its range wraps around, so that <see cref="Max"/> is the same as <see cref="Min"/>.
    /// </summary>
    public bool IsCircular { get; set; }

    /// <summary>
    /// Whether it can be inherited from one parent more than the other. If not, it's always the midpoint.
    /// </summary>
    public bool HasDimorphism { get; set; } = true;

    /// <summary>
    /// Whether it drifts just as much however low <see cref="Organs.SabpoleBody.Mutability"/> is.
    /// </summary>
    public bool IgnoresMutability { get; set; }
}
