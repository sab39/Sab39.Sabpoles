using System.Text.Json.Serialization;

using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// What mutations have in common, for one that always happens to a <typeparamref name="TOrgan"/>.
/// </summary>
/// <remarks>
/// That's the organ it does something to: the <see cref="SabpoleBody"/> for one that adds an organ to that, or the organ itself for one that
/// removes it.
///
/// A derived class implements <see cref="IMutation{TSelf}"/>, which this can't do for it, since it has no way to leave the static members
/// for a derived class to supply. This has everything else that takes.
///
/// Mutations are saved by serializing them as they are. So a derived class has one constructor, which takes the origin and whatever else there is to
/// it, and a public property with the same name as each parameter. Anything random is picked before that, in
/// <see cref="IMutation{TSelf}.Create"/>. Any other public property needs <see cref="JsonIgnoreAttribute"/>.
/// </remarks>
public abstract class MutationBase<TOrgan>(MutationOrigin origin)
    where TOrgan : class, IOrgan
{
    public MutationOrigin Origin { get; } = origin;

    [JsonIgnore]
    public MutationId Id => Origin.Id;

    /// <inheritdoc cref="IMutation.HueShift"/>
    [JsonIgnore]
    public float HueShift => Origin.HueShift;

    /// <inheritdoc cref="IMutation.Distance"/>
    [JsonIgnore]
    public float Distance => Origin.Distance;

    /// <inheritdoc cref="IMutation.GetDistanceIn"/>
    public virtual float GetDistanceIn(Phenotype sabpole) => Distance;

    /// <inheritdoc cref="IMutation.Sequence"/>
    [JsonIgnore]
    public int Sequence => Origin.Sequence;

    /// <inheritdoc cref="IMutation.OrganId"/>
    [JsonIgnore]
    public OrganId OrganId => Origin.Organ;

    /// <summary>
    /// Whether this type of mutation is for organs like <paramref name="organ"/>.
    /// </summary>
    public static bool AppliesTo(IOrgan organ) => organ is TOrgan;

    /// <inheritdoc cref="IMutation.ApplyTo"/>
    public abstract void ApplyTo(TOrgan organ, BodyBuilder builder);

    /// <inheritdoc cref="IMutation.ApplyTo"/>
    public void ApplyTo(IOrgan organ, BodyBuilder builder) => ApplyTo((TOrgan)organ, builder);
}
