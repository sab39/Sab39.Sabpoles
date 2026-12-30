using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// The connection that a neuron formed on.
/// </summary>
/// <param name="Source">What it was from.</param>
/// <param name="Target">What it was to.</param>
/// <param name="UnsplitSource">What <paramref name="Source"/> was before it was ever split: see <see cref="IReceptor.Unsplit"/>.</param>
public sealed record FormedOn(OrganId Source, OrganId Target, OrganId UnsplitSource);
