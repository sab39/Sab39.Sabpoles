using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// How genetically different two sabpoles are: 0 for the same, with no limit to how much it can be.
/// </summary>
/// <remarks>
/// Mostly that's by which mutations only one of them has, added up. Each mutation counts for its own amount (<see cref="IMutation.Distance"/>), which can go by
/// the sabpole that has it (<see cref="IMutation.GetDistanceIn"/>). One that both have counts for the difference between what it does in each, which is usually none.
///
/// The values of genes that both have count a little too, by how far apart they are on average. An average rather than adding up, because otherwise the more
/// there is to sabpoles, the more they'd differ just by drifting. It's the values they were born with, so what they've learned makes no difference. Those of an organ that's
/// useless in either don't count, as if it weren't there.
///
/// How big their stomachs are can count as well, by <see cref="MeatSettings.StomachSizeDistance"/>.
/// </remarks>
public static class GeneticDistance
{
    public static float Between(Phenotype first, Phenotype second, World world)
    {
        var rules = world.Get<InheritanceSettings>();

        return (GetMutationDifference(first, second) * rules.MutationDistance)
            + (GetGeneDifference(first, second, world) * rules.GeneDistance)
            + (float.Abs(GetStomachSize(first, world) - GetStomachSize(second, world)) * world.Get<MeatSettings>().StomachSizeDistance);
    }

    // How much bigger it is than the smallest that works, so that there's no sudden difference between one that only just does and none.
    private static float GetStomachSize(Phenotype sabpole, World world)
        => sabpole.Body.Stomach is { } stomach ? float.Min(stomach.Size.Value, world.Get<MeatSettings>().MostDistantStomach) - StomachOrgan.LeastWorking : 0;

    /// <summary>
    /// How much more each mutation counts for in one than in the other, added up. It counts for nothing in one that doesn't have it.
    /// </summary>
    private static float GetMutationDifference(Phenotype first, Phenotype second)
    {
        var total = 0f;
        foreach (var mutation in first.Mutations.Mutations)
        {
            var inSecond = second.Mutations.Contains(mutation.Id) ? mutation.GetDistanceIn(second) : 0;
            total += float.Abs(mutation.GetDistanceIn(first) - inSecond);
        }

        foreach (var mutation in second.Mutations.Mutations)
        {
            if (!first.Mutations.Contains(mutation.Id)) total += mutation.GetDistanceIn(second);
        }

        return total;
    }

    /// <summary>
    /// How different the genes that both have are on average, from 0 to 1, leaving out those of anything that's useless in either.
    /// </summary>
    private static float GetGeneDifference(Phenotype first, Phenotype second, World world)
    {
        var (total, count) = (0f, 0);
        foreach (var organ in first.Body.GetOrgans<IOrgan>().Prepend(first.Body))
        {
            if (organ.Type.Genes.Count == 0 || organ.IsUseless || second.Body.Find(organ.Id) is not { IsUseless: false }) continue;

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
