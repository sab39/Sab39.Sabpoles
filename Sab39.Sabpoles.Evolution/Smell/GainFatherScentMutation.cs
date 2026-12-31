using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Gains a <see cref="FatherScentOrgan"/>.
/// </summary>
[Mutation]
public sealed class GainFatherScentMutation(MutationOrigin origin, BlankWires directionWires, BlankWires strengthWires)
    : GainScentMutationBase<FatherScentOrgan>(origin, directionWires, strengthWires), IMutation<GainFatherScentMutation>
{
    public static string Name => "gain the scent of fathers";

    public static GainFatherScentMutation? Create(MutationContext context)
        => IsMissing(context) ? new(context.CreateOrigin(), BlankWires.PickFrom(context), BlankWires.PickFrom(context)) : null;
}
