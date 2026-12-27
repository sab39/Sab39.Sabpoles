namespace Sab39.Sabpoles.Probe.Searching;

/// <summary>
/// What a world has to do to count as a good one.
/// </summary>
/// <remarks>
/// Populations are averages over the last <see cref="AverageSeconds"/>, so that a brief wobble doesn't count.
/// </remarks>
internal sealed record Goals
{
    /// <summary>
    /// The range the population has to stay in.
    /// </summary>
    public int LeastSabpoles { get; init; } = 200;

    /// <inheritdoc cref="LeastSabpoles"/>
    public int MostSabpoles { get; init; } = 400;

    /// <summary>
    /// How far past either end of the range it has to get to count as having left it, as a fraction of that end.
    /// </summary>
    public float Edge { get; init; } = 0.05f;

    /// <summary>
    /// How few sabpoles count as falling back to founding, once there have been enough to be in range.
    /// </summary>
    public int FoundingSabpoles { get; init; } = 100;

    public float AverageSeconds { get; init; } = 60;

    /// <summary>
    /// How long it has to get into range for the first time.
    /// </summary>
    public float MinutesToReach { get; init; } = 45;

    /// <summary>
    /// How long it can take over its one peak, and over its one dip, before it's back in range.
    /// </summary>
    public float MinutesOutside { get; init; } = 60;

    /// <summary>
    /// How many sabpoles are so many that it isn't worth waiting for them to die down.
    /// </summary>
    public int TooManySabpoles { get; init; } = 1500;

    /// <summary>
    /// How well a straight line has to fit the median generation ever since the world got past founding: 1 is
    /// perfectly, and steadily speeding up from nothing would be about 0.94.
    /// </summary>
    /// <remarks>
    /// The world that nearly lasted, in Docs/WIP/ecosystem-stability.md, is what this is meant to look like. It was at 0.986 or
    /// more all along, until founders took over.
    /// </remarks>
    public float GenerationStraightness { get; init; } = 0.98f;

    /// <summary>
    /// How many hours in range it takes before the generations have to be that straight. Before that, a slow start is too much of
    /// the line to judge by.
    /// </summary>
    public float StraightAfterHours { get; init; } = 2;

    /// <summary>
    /// The share of sabpoles that have to have fins, and the same for tails and eyes.
    /// </summary>
    public float FinShare { get; init; } = 0.75f;

    /// <inheritdoc cref="FinShare"/>
    public float TailShare { get; init; } = 0.75f;

    /// <inheritdoc cref="FinShare"/>
    public float EyeShare { get; init; } = 0.75f;

    /// <summary>
    /// How complex brains have to be at the end, in neurons and in connections, compared with when the world first
    /// settled in range. A little under 1 still counts as steady.
    /// </summary>
    public float BrainGrowth { get; init; } = 0.95f;

    /// <summary>
    /// How many hours in range it takes before fins, tails, eyes and brains have to be as they should.
    /// </summary>
    public float TraitsAfterHours { get; init; } = 8;

    /// <summary>
    /// What settings have to get through, one after another.
    /// </summary>
    public Stage[] Stages { get; init; } = [new(1, 1), new(2, 2), new(4, 3), new(8, 4)];
}

/// <summary>
/// How many worlds, each from a seed of its own, have to last this many hours in range. They're the ones from the stage
/// before, carrying on, and as many more as it takes.
/// </summary>
internal sealed record Stage(float Hours, int Worlds);
