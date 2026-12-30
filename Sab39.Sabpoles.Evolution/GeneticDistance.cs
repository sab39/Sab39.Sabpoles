using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// How genetically different two sabpoles are: 0 for the same, with no limit to how much it can be.
/// </summary>
/// <remarks>
/// Mostly that's by which mutations only one of them has, added up. Each type of mutation counts for its own amount
/// (<see cref="IMutationType.DistanceWeight"/>), give or take a little for each mutation (<see cref="IMutation.DistanceFactor"/>).
///
/// The values of genes that both have count a little too, by how far apart they are on average. An average rather than adding up, because otherwise the more
/// there is to sabpoles, the more they'd differ just by drifting. It's the values they were born with, so what they've learned makes no difference.
/// </remarks>
public static class GeneticDistance
{
    public static float Between(Phenotype first, Phenotype second, World world)
    {
        var rules = world.Get<InheritanceSettings>();

        var mutations = 0f;
        foreach (var mutation in first.Mutations.GetDifferences(second.Mutations)) mutations += mutation.Type.DistanceWeight * mutation.DistanceFactor;

        return (mutations * rules.MutationDistance) + (GetGeneDifference(first, second, world) * rules.GeneDistance);
    }

    /// <summary>
    /// How different the genes that both have are on average, from 0 to 1.
    /// </summary>
    private static float GetGeneDifference(Phenotype first, Phenotype second, World world)
    {
        var (total, count) = (0f, 0);
        foreach (var organ in first.Body.GetOrgans<IOrgan>().Prepend(first.Body))
        {
            if (organ.Type.Genes.Count == 0 || second.Body.Find(organ.Id) is null) continue;

            foreach (var type in organ.Type.Genes)
            {
                GeneId id = new(organ.Id, type.Name);
                if (!second.Genes.TryGetValue(id, out var other)) continue;

                total += type.GetDifference(first.Genes[id].Value, other.Value, organ.Type.GetDriftSize(world, type));
                count++;
            }
        }

        return count == 0 ? 0 : total / count;
    }
}
