using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// What every mutation has from when it happened.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Sequence">See <see cref="IMutation.Sequence"/>.</param>
/// <param name="HueShift">See <see cref="IMutation.HueShift"/>.</param>
/// <param name="Distance">See <see cref="IMutation.Distance"/>.</param>
/// <param name="Organ">The ID of the organ it happened to: see <see cref="IMutation.OrganId"/>.</param>
public sealed record MutationOrigin(MutationId Id, int Sequence, float HueShift, float Distance, OrganId Organ);
