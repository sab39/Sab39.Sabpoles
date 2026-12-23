using System.Collections.Immutable;
using System.Numerics;

namespace Sab39.Sabpoles.Engine;

/// <summary>
/// How the water is moving: a steady flow over the whole world, with a pattern of eddies on top that
/// changes over time.
/// </summary>
/// <remarks>
/// The pattern is a few waves added together, each pushing the water back and forth along a line of
/// its own, with whole numbers of wavelengths across the world so that it wraps. It isn't only
/// swirls: there are places where the water comes together and places where it spreads apart, so
/// what drifts in it gathers.
///
/// It depends only on the seed and the time, so there's nothing about it to save.
///
/// Worked out for the middle of each square of the grid, once a second, and blended between them,
/// since it changes slowly over both space and time.
/// </remarks>
public sealed class Currents
{
    private const int WaveCount = 6;

    /// <summary>
    /// The most wavelengths any wave has across the world either way.
    /// </summary>
    private const int MostWavelengths = 3;

    /// <summary>
    /// Mixed into the seed, so that the pattern has nothing to do with the simulation's own random
    /// numbers.
    /// </summary>
    private const int SeedMixer = 0x43757272;

    /// <param name="Across">How the phase changes across the world, in radians per world unit.</param>
    /// <param name="Push">Which way it pushes the water, as a unit vector.</param>
    /// <param name="Phase">Where in the wave it starts, in radians.</param>
    /// <param name="Turns">How many times it goes round per <see cref="WorldRules.CurrentPeriod"/>.</param>
    private readonly record struct Wave(Vector2 Across, Vector2 Push, float Phase, float Turns);

    private readonly ImmutableArray<Wave> waves;
    private readonly Vector2[] flows = new Vector2[WorldGrid.Columns * WorldGrid.Rows];

    private long second = -1;

    public Currents(int seed)
    {
        SeededRandom random = new(seed ^ SeedMixer);
        this.waves = [.. Enumerable.Range(0, WaveCount).Select(_ => NewWave(random))];
    }

    private static Wave NewWave(SeededRandom random)
    {
        int across, down;
        do
        {
            across = random.Next((2 * MostWavelengths) + 1) - MostWavelengths;
            down = random.Next((2 * MostWavelengths) + 1) - MostWavelengths;
        }
        while (across == 0 && down == 0);

        var (sin, cos) = float.SinCos(random.NextSingle() * float.Tau);

        return new(
            new Vector2(across, down) * float.Tau / SabpolesSpace.WorldSize,
            new(cos, sin),
            random.NextSingle() * float.Tau,
            0.5f + random.NextSingle());
    }

    /// <summary>
    /// Whether the water moves at all in this world.
    /// </summary>
    public static bool IsMoving => WorldRules.CurrentSpeed != 0 || WorldRules.CurrentVariation != 0;

    /// <summary>
    /// Brings the pattern up to date with how long the world has been running, if it's been a second
    /// since the last time.
    /// </summary>
    public void Update(long millis)
    {
        if (!IsMoving || millis / 1000 == this.second) return;

        this.second = millis / 1000;

        var (sin, cos) = float.SinCos(float.DegreesToRadians(WorldRules.CurrentDirection));
        var steady = new Vector2(cos, sin) * WorldRules.CurrentSpeed;

        // So that the variation's average size, as a root mean square, is what the rule says.
        var size = WorldRules.CurrentVariation * float.Sqrt(2f / WaveCount);

        for (var i = 0; i < this.flows.Length; i++)
        {
            var middle = new Vector2((i % WorldGrid.Columns) + 0.5f, (i / WorldGrid.Columns) + 0.5f) * WorldRules.GridSquareSize;
            var flow = steady;

            foreach (var wave in this.waves)
            {
                var phase = wave.Phase + Vector2.Dot(wave.Across, middle) + (float.Tau * wave.Turns * this.second / WorldRules.CurrentPeriod);
                flow += wave.Push * (size * float.Sin(phase));
            }

            this.flows[i] = flow;
        }
    }

    /// <summary>
    /// How fast the water is moving in the middle of a square, wrapping round the world's edges, in
    /// world units per second.
    /// </summary>
    public Vector2 this[int column, int row] => this.flows[(Wrap(row, WorldGrid.Rows) * WorldGrid.Columns) + Wrap(column, WorldGrid.Columns)];

    /// <summary>
    /// How fast the water is moving at <paramref name="position"/>, in world units per second.
    /// </summary>
    public Vector2 At(Vector2 position)
    {
        if (!IsMoving) return Vector2.Zero;

        var x = (position.X / WorldRules.GridSquareSize) - 0.5f;
        var y = (position.Y / WorldRules.GridSquareSize) - 0.5f;

        var column = (int)float.Floor(x);
        var row = (int)float.Floor(y);

        var top = Vector2.Lerp(this[column, row], this[column + 1, row], x - column);
        var bottom = Vector2.Lerp(this[column, row + 1], this[column + 1, row + 1], x - column);

        return Vector2.Lerp(top, bottom, y - row);
    }

    /// <summary>
    /// How fast the water at <paramref name="position"/> carries something of this mass along: as
    /// fast as it's moving up to <see cref="WorldRules.CurrentMass"/>, and past that in inverse
    /// proportion to its mass.
    /// </summary>
    public Vector2 Drift(Vector2 position, float mass) => At(position) * float.Min(1, WorldRules.CurrentMass / mass);

    private static int Wrap(int value, int size) => ((value % size) + size) % size;
}
