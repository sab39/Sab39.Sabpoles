using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Organs;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// Makes sabpoles that have no parents.
/// </summary>
/// <remarks>
/// They're the same in every world for now, apart from what's a setting.
/// </remarks>
public static class Founders
{
    public static Phenotype Create(World world, Random random)
    {
        Dictionary<GeneId, Gene> genes = [];
        pick(nameof(SabpoleBody.AdultRadius), 0.9f, 1.1f);
        pick(nameof(SabpoleBody.GrowthRate), 0.4f, 0.6f);
        pick(nameof(SabpoleBody.BirthSize), 0.7f, 0.95f);
        genes.Add(new(SabpoleBody.UniqueId, nameof(SabpoleBody.HalfFertileDistance)), new(world.Get<ReproductionSettings>().FoundersHalfFertileDistance));

        return new(new(new([FounderMutation.Instance]), genes), world, Hues.RandomShift(random));

        void pick(string name, float min, float max) => genes.Add(new(SabpoleBody.UniqueId, name), new(float.Lerp(min, max, random.NextSingle())));
    }
}
