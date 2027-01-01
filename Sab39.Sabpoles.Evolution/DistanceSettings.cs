using System.Runtime.CompilerServices;

using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Eating;
using Sab39.Sabpoles.Evolution.Genes;
using Sab39.Sabpoles.Evolution.Reproduction;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.Evolution;

/// <summary>
/// The settings that how different and how fertile two sabpoles are goes by, numbered so that it's quick to tell whether any of them have changed since that was worked out.
/// </summary>
internal sealed class DistanceSettings
{
    // Kept for as long as the world is.
    private static readonly ConditionalWeakTable<World, DistanceSettings> all = [];

    private (float, float, float, float, float, float) settings;

    // Not 0, which is what a sabpole that hasn't worked anything out yet has.
    private int version = 1;

    /// <summary>
    /// A number that's only the same as it was before if none of them have changed since.
    /// </summary>
    public static int GetVersion(World world)
    {
        var (inheritance, brains) = (world.Get<InheritanceSettings>(), world.Get<BrainSettings>());
        var settings = (inheritance.MutationDistance, inheritance.GeneDistance, brains.BrainMutationSize, brains.PlasticityMutationSize, world.Get<MeatSettings>().StomachDistance, world.Get<ReproductionSettings>().FertilitySteepness);

        var known = all.GetValue(world, _ => new());
        if (settings != known.settings) (known.settings, known.version) = (settings, known.version + 1);

        return known.version;
    }
}
