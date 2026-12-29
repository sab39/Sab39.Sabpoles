namespace Sab39.Sabpoles.Evolution.Tests;

/// <summary>
/// Always rolls the same number, to decide for certain whether something that's up to chance happens. 0 always does, unless it's impossible.
/// </summary>
/// <remarks>
/// Only for <see cref="NextSingle"/>. Anything else, such as making IDs, is as random as usual, from a fixed seed.
/// </remarks>
public sealed class FixedRandom(float value) : Random(0)
{
    private readonly float value = value;

    public override float NextSingle() => this.value;
}
