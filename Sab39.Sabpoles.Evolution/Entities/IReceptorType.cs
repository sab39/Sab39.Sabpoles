using Sab39.Core.Entities;

namespace Sab39.Sabpoles.Evolution.Entities;

/// <summary>
/// A type of receptor, for anything that doesn't know which at compile time. There's only one of these for each type.
/// </summary>
public interface IReceptorType : IEntityType<IReceptor, IReceptorType>
{
    IReceptor CreateReceptor();
}
