using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Genes;

/// <summary>
/// One of a sabpole's genes on its own, apart from the organ it's for: on its way to a child, or for an organ that isn't in the body.
/// </summary>
/// <param name="Id">Which gene it is.</param>
/// <param name="OrganType">The type of organ it's for.</param>
/// <param name="Type">What the gene is, which is one of that type's.</param>
/// <param name="Gene">Its value.</param>
/// <param name="AddedBy">The mutations that added the organ it's for, or none for the body.</param>
public sealed record InheritedGene(GeneId Id, IOrganType OrganType, GeneType Type, Gene Gene, ImmutableArray<MutationId> AddedBy)
{
    /// <summary>
    /// What a child gets from two parents that both have this.
    /// </summary>
    /// <param name="mother">The mother's.</param>
    /// <param name="father">The father's.</param>
    /// <param name="dimorphismSpread">See <see cref="InheritanceSettings.DimorphismSpread"/>.</param>
    /// <param name="random">Where every bit of chance comes from.</param>
    public static InheritedGene Blend(InheritedGene mother, InheritedGene father, float dimorphismSpread, Random random)
        => mother with
        {
            Gene = mother.Type.Blend(mother.Gene, father.Gene, dimorphismSpread, random),
            AddedBy = [.. mother.AddedBy.Union(father.AddedBy)],
        };
}
