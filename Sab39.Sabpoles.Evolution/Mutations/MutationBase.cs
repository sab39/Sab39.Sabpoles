using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// What mutations have in common, for one that always happens to a <typeparamref name="TOrgan"/>.
/// </summary>
/// <remarks>
/// That's the organ it does something to: the <see cref="SabpoleBody"/> for one that adds an organ to that, or the organ itself for one that
/// removes it.
///
/// This doesn't implement <see cref="IMutation"/>, only has most of what it takes. A derived class implements <see cref="IMutation{TSelf}"/>, which
/// supplies the rest.
/// </remarks>
public abstract class MutationBase<TOrgan>(MutationContext<TOrgan> context)
    where TOrgan : class, IOrgan
{
    public MutationId Id { get; } = MutationId.Create(context.Random);

    /// <summary>
    /// The ID of the organ this happened to.
    /// </summary>
    public OrganId OrganId { get; } = context.Organ.Id;

    /// <summary>
    /// Whether this type of mutation is for organs like <paramref name="organ"/>.
    /// </summary>
    public static bool AppliesTo(IOrgan organ) => organ is TOrgan;

    /// <inheritdoc cref="IMutation.Additions"/>
    public virtual IReadOnlyList<OrganAddition> Additions => [];

    /// <inheritdoc cref="IMutation.Removals"/>
    public virtual IReadOnlyList<OrganRemoval> Removals => [];
}
