namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// An organ that a connection in the brain can come from: something with a signal to pass on.
/// </summary>
public interface IReceptor : IOrgan
{
    /// <summary>
    /// The ID of what this was before it was ever split, or its own if it never was. So it's the same for both halves of anything.
    /// </summary>
    OrganId Unsplit => Id;

    /// <summary>
    /// What its signal always is, or null if it changes.
    /// </summary>
    float? Constant => null;
}
