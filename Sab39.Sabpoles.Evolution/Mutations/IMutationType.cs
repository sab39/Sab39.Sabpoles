using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// A type of mutation, for anything that doesn't know which at compile time. There's only one of these for each type.
/// </summary>
public interface IMutationType : IEntityType<IMutation, IMutationType>
{
    /// <summary>
    /// The class that every mutation of this type is.
    /// </summary>
    Type MutationClass { get; }

    /// <summary>
    /// Gives an organ its chance of a mutation of this type: a new one if it happens, or null if it doesn't, for whatever reason.
    /// </summary>
    IMutation? GetMutationFor(MutationContext context);
}
