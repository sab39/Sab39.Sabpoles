using Sab39.Sabpoles.Evolution.Brains;
using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// What gaining any sense of smell has in common. Both of its receptors come with some <see cref="BlankWires"/>.
/// </summary>
public abstract class GainScentMutationBase<TScent>(MutationOrigin origin, BlankWires directionWires, BlankWires strengthWires) : MutationBase<SabpoleBody>(origin)
    where TScent : ScentOrganBase, IScentOrgan<TScent>
{
    public static float Likelihood => 0.04f;

    public static float DistanceWeight => 1.5f;

    public static float HueShiftScale => 2;

    /// <summary>
    /// Whether it could happen, which is only if there isn't one already.
    /// </summary>
    protected static bool IsMissing(MutationContext context) => context.Sabpole.Body.Find(TScent.UniqueId) is null;

    /// <summary>
    /// The blank connections from its <see cref="ScentDirectionReceptor"/>.
    /// </summary>
    public BlankWires DirectionWires { get; } = directionWires;

    /// <summary>
    /// The blank connections from its <see cref="ScentStrengthReceptor"/>.
    /// </summary>
    public BlankWires StrengthWires { get; } = strengthWires;

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        var scent = builder.AddOrgan<TScent>(TScent.UniqueId, body);
        DirectionWires.Connect(builder.AddOrgan<ScentDirectionReceptor>(ScentDirectionReceptor.GetId(scent.Id), scent).Id, builder);
        StrengthWires.Connect(builder.AddOrgan<ScentStrengthReceptor>(ScentStrengthReceptor.GetId(scent.Id), scent).Id, builder);
    }
}
