namespace Sab39.Sabpoles.Evolution.Organs;

/// <summary>
/// An organ that a connection in the brain can go to: something that does as it's told.
/// </summary>
/// <remarks>
/// Every effector is a receptor too, since a connection can come from anything that one can go to. A neuron is an effector that
/// nothing but the brain takes any notice of.
/// </remarks>
public interface IEffector : IReceptor
{
    /// <summary>
    /// Whether a signal that's always 0 makes any difference to it. If not, nothing like that is ever connected to it.
    /// </summary>
    bool NoticesZero => false;
}
