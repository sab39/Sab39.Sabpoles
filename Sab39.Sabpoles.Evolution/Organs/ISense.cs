namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// A receptor that senses something for itself, rather than one that's an effector as well and has whatever signal the brain gives it.
/// </summary>
public interface ISense : IReceptor
{
    /// <summary>
    /// What it senses now, usually from -1 to 1 or from 0 to 1. Once for each step of the brain, just before it.
    /// </summary>
    /// <param name="sabpole">Whose it is.</param>
    float Read(Sabpole sabpole);
}

/// <summary>
/// A type of organ that does something for all of a sabpole's organs of that type together, just before its brain reads its senses.
/// </summary>
/// <remarks>
/// For when it would be a waste for each to do it separately.
/// </remarks>
public interface ISensingOrganType : IOrganType
{
    /// <param name="sabpole">Whose they are.</param>
    /// <param name="organs">Every one it has.</param>
    void Sense(Sabpole sabpole, IReadOnlyList<IOrgan> organs);
}
