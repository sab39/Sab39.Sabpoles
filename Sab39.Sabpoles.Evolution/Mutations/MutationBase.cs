using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// What mutations have in common, for one that always happens to a <typeparamref name="TOrgan"/>.
/// </summary>
/// <remarks>
/// That's the organ it does something to: the <see cref="SabpoleBody"/> for one that adds an organ to that, or the organ itself for one that
/// removes it.
///
/// A derived class implements <see cref="IMutation{TSelf}"/> as well, which this can't do for it, since it has no way to leave the static members
/// for a derived class to supply.
/// </remarks>
public abstract class MutationBase<TOrgan>(MutationContext<TOrgan> context) : IMutation
    where TOrgan : class, IOrgan
{
    public IMutationType Type { get; } = context.Type;

    public MutationId Id { get; } = MutationId.Create(context.Random);

    /// <inheritdoc cref="IMutation.HueShift"/>
    public float HueShift { get; } = Hues.RandomShift(context.Random);

    /// <inheritdoc cref="IMutation.Sequence"/>
    public int Sequence { get; } = context.Sabpole.Mutations.NextSequence;

    /// <inheritdoc cref="IMutation.OrganId"/>
    public OrganId OrganId { get; } = context.Organ.Id;

    /// <summary>
    /// Whether this type of mutation is for organs like <paramref name="organ"/>.
    /// </summary>
    public static bool AppliesTo(IOrgan organ) => organ is TOrgan;

    /// <inheritdoc cref="IMutation.ApplyTo"/>
    public abstract void ApplyTo(TOrgan organ, BodyBuilder builder);

    void IMutation.ApplyTo(IOrgan organ, BodyBuilder builder) => ApplyTo((TOrgan)organ, builder);
}
