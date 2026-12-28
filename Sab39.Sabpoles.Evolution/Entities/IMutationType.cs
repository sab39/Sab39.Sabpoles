using System;
using System.Collections.Generic;
using System.Text;

using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// A type of mutation, for anything that doesn't know which at compile time. There's only one of these for each type.
/// </summary>
public interface IMutationType : IEntityType<IMutation, IMutationType>
{
    /// <summary>
    /// How likely this type of mutation is compared with others, unless something else says otherwise.
    /// </summary>
    float DefaultLikelihood { get; }

    IMutation CreateMutation();
}
