using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Gains a <see cref="MotherScentOrgan"/>.
/// </summary>
[Mutation]
public sealed class GainMotherScentMutation(MutationOrigin origin, BlankWires directionWires, BlankWires strengthWires)
    : GainScentMutationBase<MotherScentOrgan>(origin, directionWires, strengthWires), IMutation<GainMotherScentMutation>
{
    public static string Name => "gain the scent of mothers";

    public static GainMotherScentMutation? Create(MutationContext context)
        => IsMissing(context) ? new(context.CreateOrigin(), BlankWires.PickFrom(context), BlankWires.PickFrom(context)) : null;
}
