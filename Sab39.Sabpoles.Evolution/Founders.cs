using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// Makes sabpoles that have no parents.
/// </summary>
/// <remarks>
/// They're the same in every world for now, much like what <c>gentle</c>'s were. In the end that should come from a file.
/// </remarks>
public static class Founders
{
    public static Phenotype Create(Random random)
    {
        Dictionary<GeneId, Gene> genes = [];
        pick(nameof(SabpoleBody.AdultRadius), 0.9f, 1.1f);
        pick(nameof(SabpoleBody.GrowthRate), 0.4f, 0.6f);
        pick(nameof(SabpoleBody.BirthSize), 0.7f, 0.95f);

        return new(new(new([FounderMutation.Instance]), genes), Hues.RandomShift(random));

        void pick(string name, float min, float max) => genes.Add(new(SabpoleBody.UniqueId, name), new(float.Lerp(min, max, random.NextSingle())));
    }
}
