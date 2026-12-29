using System.Collections.Immutable;

using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// An organ that a mutation removes, as added by the mutations it knew of.
/// </summary>
/// <remarks>
/// If some other mutation adds the same organ, this doesn't remove that. So it makes no difference what order mutations happened in, or which
/// parent each came from.
///
/// This undoes only what those mutations did to add this organ, and nothing else they do.
/// </remarks>
public sealed record OrganRemoval(OrganId Organ, ImmutableArray<MutationId> AddedBy);
