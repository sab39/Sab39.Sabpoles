namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// An organ that does something of its own all the time.
/// </summary>
public interface IActiveOrgan : IOrgan
{
    /// <summary>
    /// Does it for this long: however long it's been since the last time. That's several times a second rather than every tick, once the sabpole has moved, bumped
    /// into anything it's going to, paid for having and using its organs, and grown: see <see cref="Sabpole.Live"/>.
    /// </summary>
    void Act(Sabpole sabpole, float seconds);
}

/// <summary>
/// An organ that takes some notice of its sabpole touching another.
/// </summary>
public interface ITouchingOrgan : IOrgan
{
    /// <summary>
    /// They've just started touching. The other's organs get to do the same.
    /// </summary>
    void Touch(Sabpole sabpole, Sabpole other);
}
