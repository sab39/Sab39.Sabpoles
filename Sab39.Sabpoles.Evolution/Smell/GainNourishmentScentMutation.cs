using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Gains a <see cref="NourishmentScentOrgan"/>.
/// </summary>
[Mutation]
public sealed class GainNourishmentScentMutation(MutationOrigin origin, BlankWires directionWires, BlankWires strengthWires)
    : GainScentMutationBase<NourishmentScentOrgan>(origin, directionWires, strengthWires), IMutation<GainNourishmentScentMutation>
{
    public static string Name => "gain the scent of nourishment";

    public static GainNourishmentScentMutation? Create(MutationContext context)
        => IsMissing(context) ? new(context.CreateOrigin(), BlankWires.PickFrom(context), BlankWires.PickFrom(context)) : null;
}
