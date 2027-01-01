using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution.Genes;

/// <summary>
/// How children come to differ from their parents, and how much that counts for.
/// </summary>
[Settings]
public sealed class InheritanceSettings
{
    /// <summary>
    /// How much each trait's dimorphism varies from child to child: the standard deviation of the
    /// noise added to it each time a trait is inherited.
    /// </summary>
    [Rule("Inheritance and mutation")]
    public float DimorphismSpread { get; set; } = 0.2f;

    /// <summary>
    /// How genetically different two sabpoles are for each mutation that only one of them has, if it's an ordinary one. Some types count for more than others.
    /// How different they can be and still be fertile half the time is a gene: see <see cref="Reproduction.ReproductionSettings.FoundersHalfFertileDistance"/>.
    /// </summary>
    [Rule("Mating")]
    public float MutationDistance { get; set; } = 0.01f;

    /// <summary>
    /// How much each mutation varies in how much it counts for, whatever its type: the standard deviation of the log of what that's multiplied by. It only
    /// makes a difference to new ones.
    /// </summary>
    [Rule("Mating")]
    public float MutationDistanceSpread { get; set; } = 0.2f;

    /// <summary>
    /// How genetically different two sabpoles are if they have the same mutations, but their genes' values are as far apart as could be. It's in
    /// proportion to how far apart they are on average, so it doesn't get any more for having more genes.
    /// </summary>
    /// <remarks>
    /// Small, since it's mostly mutations that count. Two genes are as far apart as could be when they're further than one could drift in hundreds of generations.
    /// </remarks>
    [Rule("Mating")]
    public float GeneDistance { get; set; } = 0.1f;
}