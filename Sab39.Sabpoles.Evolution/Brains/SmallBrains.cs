using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// How much likelier it is for a brain to gain anything while there's hardly any of it.
/// </summary>
/// <remarks>
/// Each organ gets its own chance at a mutation, and new neurons come from the connections and neurons there are already. So without this, a brain with hardly any of either
/// would hardly ever get any more.
/// </remarks>
internal static class SmallBrains
{
    /// <summary>
    /// What to multiply the chance of another hidden neuron by: see <see cref="BrainSettings.FirstNeuronBoost"/>.
    /// </summary>
    public static float GetNeuronFactor(MutationContext context)
    {
        var rules = context.World.Get<BrainSettings>();
        return GetFactor(rules.FirstNeuronBoost, rules.NeuronBoostHalving, int.Max(0, context.Sabpole.Body.GetOrgans<NeuronBase>().Count() - rules.FullBoostNeurons));
    }

    /// <summary>
    /// What to multiply the chance of another connection by: see <see cref="BrainSettings.FirstConnectionBoost"/>.
    /// </summary>
    public static float GetConnectionFactor(MutationContext context)
    {
        var rules = context.World.Get<BrainSettings>();
        return GetFactor(rules.FirstConnectionBoost, rules.ConnectionBoostHalving, context.Sabpole.Body.GetOrgans<ConnectionOrgan>().Count(connection => !connection.IsBlank));
    }

    private static float GetFactor(float boost, float halving, int count) => float.Lerp(1, boost, float.Exp2(-count / halving));
}
