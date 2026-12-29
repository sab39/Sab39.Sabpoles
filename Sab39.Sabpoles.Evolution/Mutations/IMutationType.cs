using System;
using System.Collections.Generic;
using System.Text;

using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Mutations;

/// <summary>
/// A type of mutation, for anything that doesn't know which at compile time. There's only one of these for each type.
/// </summary>
public interface IMutationType : IEntityType<IMutation, IMutationType>
{
    /// <summary>
    /// How likely this type of mutation is compared with others, unless something else says otherwise.
    /// </summary>
    float DefaultLikelihood { get; }

    /// <summary>
    /// Makes a new mutation of this type, or null if it can't happen to a sabpole like this.
    /// </summary>
    IMutation? CreateMutation(MutationContext context);
}
