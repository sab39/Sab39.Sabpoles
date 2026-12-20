using System.Numerics;

using Sab39.Sabric.Engine;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// Runs every sabpole's brain on what its eyes see and does what it says - thrust along the way it
/// faces, and turning - along with the turning its tail does whatever the brain says.
/// </summary>
/// <remarks>
/// One effect for all of them rather than one each, so a birth or a death doesn't have to add or
/// remove an effect. The brains step at their own fixed rate; the forces are applied every tick,
/// because a force only lasts for the physics step it is applied in.
///
/// Facing and velocity are read from the context rather than the object, because the body is the
/// live copy mid-step.
/// </remarks>
public sealed class BrainEffect : GameEffectBase
{
    public override SabpolesSpace Space => (SabpolesSpace)base.Space;

    public override void Update(long delta, IEffectContext context)
    {
        var seconds = delta / 1000f;

        foreach (var sabpole in Space.GameObjects.OfType<Sabpole>())
        {
            var rotation = context.GetRotation(sabpole);
            sabpole.Think(seconds, () => Vision.See(sabpole, rotation, Space.GameObjects.OfType<SabpolesObjectBase>()));

            var (sin, cos) = float.SinCos(rotation);
            Vector2 facing = new(cos, sin);

            context.ApplyAcceleration(sabpole, facing * sabpole.Thrust * WorldRules.MaxSwimAcceleration);
            context.ApplyAngularAcceleration(
                sabpole,
                (sabpole.Turn * WorldRules.MaxTurnAcceleration) + TailTurn(facing, context.GetVelocity(sabpole)));
        }
    }

    /// <summary>
    /// The tail dragging behind swings the head round to face the way it is moving.
    /// </summary>
    /// <remarks>
    /// The cross product of facing and velocity is the sideways speed, signed by which side it's
    /// on - so it turns towards the motion, harder the faster and the further off-line it is, and
    /// not at all when it's already facing the way it's going.
    /// </remarks>
    private static float TailTurn(Vector2 facing, Vector2 velocity)
        => FixedForNow.TailStability * ((facing.X * velocity.Y) - (facing.Y * velocity.X));
}
