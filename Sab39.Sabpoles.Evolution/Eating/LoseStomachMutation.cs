using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Mutations;

namespace Sab39.Sabpoles.Evolution.Eating;

/// <summary>
/// Loses its <see cref="StomachOrgan"/>, whether or not that's big enough to work.
/// </summary>
[Mutation]
public sealed class LoseStomachMutation(MutationOrigin origin, ImmutableArray<MutationId> undone) : MutationBase<StomachOrgan>(origin), IMutation<LoseStomachMutation>, IUndoingMutation
{
    public static string Name => "lose a stomach";

    public static float Likelihood => 0.01f;

    public static bool HappensToUseless => true;

    public static LoseStomachMutation? Create(MutationContext context) => new(context.CreateOrigin(), context.AddedBy);

    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    public ImmutableArray<MutationId> Undone { get; } = undone;

    /// <summary>
    /// Nothing without a stomach that works, the same as for gaining one. So it only counts where another mutation has added a stomach that this didn't get rid of.
    /// </summary>
    public override float GetDistanceIn(Phenotype sabpole) => sabpole.Body.Stomach is null ? 0 : Distance;

    public override void ApplyTo(StomachOrgan stomach, BodyBuilder builder) => builder.RemoveOrgan(stomach, Undone);
}