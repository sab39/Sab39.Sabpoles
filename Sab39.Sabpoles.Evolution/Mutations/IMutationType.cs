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
    /// The chance, from 0 to 1, of this type of mutation happening to any one organ it applies to in a new child, unless a world says otherwise: see
    /// <see cref="MutationSettings"/>. 0 if it's never by chance.
    /// </summary>
    float Likelihood => 0;

    /// <summary>
    /// How much a new mutation of this type usually counts towards how genetically different two sabpoles are if only one of them has it, compared with others: see
    /// <see cref="IMutation.Distance"/>. It usually changes hue by as many times more or less than others, too: see <see cref="Hues.ShiftSize"/>.
    /// </summary>
    /// <remarks>
    /// The same number for both, so that sabpoles look about as different as they are. A type can give any one mutation another instead, by
    /// <see cref="MutationContext.CreateOrigin"/>.
    /// </remarks>
    float DistanceWeight => 1;

    /// <summary>
    /// Whether it can happen to an organ that's useless: see <see cref="Organs.IOrgan.IsUseless"/>. Most don't.
    /// </summary>
    bool HappensToUseless => false;

    /// <summary>
    /// Gives an organ its chance of a mutation of this type: a new one if it happens, or null if it doesn't, for whatever reason.
    /// </summary>
    IMutation? GetMutationFor(MutationContext context);
}
