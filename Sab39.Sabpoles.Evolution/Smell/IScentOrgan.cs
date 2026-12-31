using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Smell;

/// <summary>
/// A sense of smell that a sabpole only ever has one of.
/// </summary>
public interface IScentOrgan<TSelf> : IOrgan<TSelf>
    where TSelf : ScentOrganBase, IScentOrgan<TSelf>
{
    /// <summary>
    /// The ID it always has.
    /// </summary>
    static abstract OrganId UniqueId { get; }
}
