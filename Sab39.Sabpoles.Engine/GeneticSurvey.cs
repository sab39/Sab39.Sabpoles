using Sab39.Sabpoles.Evolution;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// How genetically different a population's sabpoles are from each other, and whether they fall into separate groups,
/// as they would if species were emerging. Only for watching.
/// </summary>
/// <remarks>
/// Comparing sabpoles takes a while, so it only compares some of the population with each other, and only a few pairs at a
/// time. What it has to say is from the last time it finished.
/// </remarks>
internal sealed class GeneticSurvey
{
    /// <summary>
    /// How many sabpoles are compared with each other.
    /// </summary>
    private const int MostCompared = 30;

    /// <summary>
    /// How many pairs are compared each time it's advanced.
    /// </summary>
    private const int PairsAtOnce = 15;

    /// <summary>
    /// The fewest there can be in a group for it to count as one, rather than as a few odd ones out.
    /// </summary>
    private const int FewestInGroup = 3;

    /// <summary>
    /// How many times as different two groups have to be from each other as either is within itself to count as
    /// separate.
    /// </summary>
    private const float Separation = 2;

    /// <summary>
    /// How different two groups have to be to count as separate however alike each is within itself.
    /// </summary>
    private const float LeastDistance = 0.05f;

    /// <summary>
    /// How different any two are on average: see <see cref="GeneticDistance"/>. 0 until it's finished once.
    /// </summary>
    public float Distance { get; set; }

    /// <summary>
    /// How many separate groups there are, or 0 until it's finished once.
    /// </summary>
    public int Groups { get; set; }

    private readonly List<Phenotype> compared = [];
    private readonly float[,] distances = new float[MostCompared, MostCompared];

    // The next pair to compare, the second always after the first.
    private (int First, int Second) next;

    /// <summary>
    /// Compares a few more pairs, starting again with the population as it is now if it had finished.
    /// </summary>
    public void Advance(World world, List<Sabpole> sabpoles)
    {
        if (this.compared.Count == 0)
        {
            if (sabpoles.Count < 2)
            {
                (Distance, Groups) = (0, sabpoles.Count);
                return;
            }

            // Evenly spread through the order they came into the world in. Not at random, so as not to use up any of
            // the world's random numbers.
            var count = int.Min(MostCompared, sabpoles.Count);
            this.compared.AddRange(Enumerable.Range(0, count).Select(i => sabpoles[i * sabpoles.Count / count].Phenotype));
            this.next = (0, 1);
        }

        for (var i = 0; i < PairsAtOnce; i++)
        {
            var (first, second) = this.next;
            var (one, other) = (this.compared[first], this.compared[second]);
            this.distances[first, second] = this.distances[second, first] = GeneticDistance.Between(one, other, world);

            this.next = second + 1 < this.compared.Count ? (first, second + 1) : (first + 1, first + 2);
            if (this.next.Second < this.compared.Count) continue;

            List<int> everyone = [.. Enumerable.Range(0, this.compared.Count)];
            (Distance, Groups) = (Within(everyone), CountGroups(everyone));
            this.compared.Clear();
            return;
        }
    }

    /// <summary>
    /// Puts the two nearest groups together, starting with everyone in one of their own, until they're all in one,
    /// and counts how many times it had to put together two that were separate.
    /// </summary>
    private int CountGroups(List<int> everyone)
    {
        List<List<int>> groups = [.. everyone.Select<int, List<int>>(one => [one])];
        var separate = 1;

        while (groups.Count > 1)
        {
            var pairs = from i in Enumerable.Range(0, groups.Count)
                        from j in Enumerable.Range(i + 1, groups.Count - i - 1)
                        select (First: groups[i], Second: groups[j], Distance: Between(groups[i], groups[j]));
            var (first, second, distance) = pairs.MinBy(pair => pair.Distance);

            var isSeparate = int.Min(first.Count, second.Count) >= FewestInGroup
                && distance >= float.Max(LeastDistance, Separation * float.Max(Within(first), Within(second)));
            if (isSeparate) separate++;

            first.AddRange(second);
            groups.Remove(second);
        }

        return separate;
    }

    private float Between(List<int> first, List<int> second) => first.Average(one => second.Average(other => this.distances[one, other]));

    private float Within(List<int> group)
    {
        var total = 0f;
        foreach (var one in group)
        {
            foreach (var other in group)
            {
                if (one < other) total += this.distances[one, other];
            }
        }

        return total / int.Max(1, group.Count * (group.Count - 1) / 2);
    }
}
