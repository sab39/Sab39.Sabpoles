using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// Loses a sense of smell, whichever that is.
/// </summary>
[Mutation]
public sealed class LoseScentMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<ScentOrganBase>(origin), IMutation<LoseScentMutation>, IUndoingMutation
{
    public static string Name => "lose a scent";

    public static float Likelihood => 0.01f;

    public static float DistanceWeight => 1.5f;

    public static LoseScentMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    public override void ApplyTo(ScentOrganBase scent, BodyBuilder builder) => builder.RemoveOrgan(scent, Undone);
}
