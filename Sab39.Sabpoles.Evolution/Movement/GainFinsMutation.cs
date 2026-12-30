using Sab39.Sabpoles.Evolution.Mutations;
using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Movement;

/// <summary>
/// Gains <see cref="FinsOrgan"/>, as weak as fins can be, and a <see cref="ThrustEffector"/> to use them with.
/// </summary>
[Mutation]
public sealed class GainFinsMutation(MutationOrigin origin) : MutationBase<SabpoleBody>(origin), IMutation<GainFinsMutation>
{
    public static string Name => "gain fins";

    public static float Likelihood => 0.04f;

    public static float DistanceWeight => 3;

    public static GainFinsMutation? Create(MutationContext context)
        => context.Sabpole.Body.GetOrgan(FinsOrgan.UniqueId) is not null ? null : new(context.CreateOrigin());

    public override void ApplyTo(SabpoleBody body, BodyBuilder builder)
    {
        builder.AddOrgan<FinsOrgan>(FinsOrgan.UniqueId, body, (nameof(FinsOrgan.Strength), new(FinsOrgan.Weakest)));
        builder.AddThrust();
    }
}
