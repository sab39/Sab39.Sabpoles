using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Gains a <see cref="MeatScentOrgan"/>.
/// </summary>
[Mutation]
public sealed class GainMeatScentMutation(MutationOrigin origin, BlankWires directionWires, BlankWires strengthWires)
    : GainScentMutationBase<MeatScentOrgan>(origin, directionWires, strengthWires), IMutation<GainMeatScentMutation>
{
    public static string Name => "gain the scent of meat";

    public static GainMeatScentMutation? Create(MutationContext context)
        => IsMissing(context) ? new(context.CreateOrigin(), BlankWires.PickFrom(context), BlankWires.PickFrom(context)) : null;
}