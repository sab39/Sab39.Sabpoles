using Sab39.Sabpoles.Evolution.Organs;

namespace Sab39.Sabpoles.Evolution.Brains;

/// <summary>
/// What comes into a neuron from one connection.
/// </summary>
/// <param name="Source">What it's from.</param>
/// <param name="Signal">The signal from that, times the connection's weight.</param>
public readonly record struct NeuronInput(IReceptor Source, float Signal);
