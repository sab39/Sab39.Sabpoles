using System.Collections.Immutable;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// A mutation that undoes what some others did to add an organ.
/// </summary>
public interface IUndoingMutation : IMutation
{
    /// <summary>
    /// The mutations that had added what this gets rid of, as far as it knows.
    /// </summary>
    ImmutableArray<MutationId> Undone { get; }
}
