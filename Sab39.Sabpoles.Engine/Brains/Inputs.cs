using System.Collections.Immutable;

namespace Sab39.Sabpoles.Engine.Brains;

/// <summary>
/// The inputs every brain has, and what each one senses. The rest are its eyes' rods and cones: see
/// <see cref="EyeGene.Sensors"/>.
/// </summary>
public static class Inputs
{
    /// <summary>
    /// Always 1. A connection from it is a neuron's bias: how it leans when nothing else is coming in.
    /// </summary>
    public static NeuronId Fix { get; } = new("fix");

    /// <summary>
    /// Always 0. Only any use to a neuron that takes the highest or lowest of what comes in, to stop it going below or
    /// above 0, so nothing else is ever connected to it by mutation.
    /// </summary>
    public static NeuronId Off { get; } = new("off");

    /// <summary>
    /// How full of energy it is: -1 empty, 0 half full, 1 full.
    /// </summary>
    public static NeuronId Energy { get; } = new("nrg");

    /// <summary>
    /// How much plant it is overlapping: -1 for none, 0 for half its own area, 1 for all of it or more.
    /// </summary>
    public static NeuronId Food { get; } = new("plt");

    /// <summary>
    /// Which way the ground gets more nourished fastest, relative to the way it's facing: 0 straight
    /// ahead, up to 1 clockwise and down to -1 anticlockwise for right behind. 0 where it's all the same.
    /// </summary>
    /// <remarks>
    /// So a positive connection to <see cref="Outputs.Turn"/> turns it that way. Plants tend to be
    /// where nourishment is, so it leads roughly towards food without needing an eye.
    ///
    /// Named for somewhere between nourishment and nose, being something like smell.
    /// </remarks>
    public static NeuronId Nourishment { get; } = new("nos");

    /// <summary>
    /// How mating last went: 1 the moment it works and -1 the moment it fails, fading to 0 within a few
    /// seconds. 0 for one that hasn't tried lately.
    /// </summary>
    public static NeuronId Mating { get; } = new("mat");

    /// <summary>
    /// How far along its pregnancy is: 0 if it isn't pregnant, up to 1 when it's about to give birth.
    /// </summary>
    public static NeuronId Pregnancy { get; } = new("prg");

    /// <summary>
    /// How fast it's moving over the ground, whichever way it's facing: 0 when it's still, and nearer 1 the faster it goes. See
    /// <see cref="FixedForNow.NoticeableSpeed"/>.
    /// </summary>
    public static NeuronId Speed { get; } = new("spd");

    /// <summary>
    /// How fast it's turning: 1 for as fast as it can ask to clockwise, -1 for that anticlockwise.
    /// </summary>
    public static NeuronId TurningSpeed { get; } = new("spn");

    /// <summary>
    /// Whether it's bumped into another sabpole lately: 1 the moment they touch, fading to 0 within a few seconds.
    /// </summary>
    public static NeuronId Bump { get; } = new("bmp");

    /// <summary>
    /// How fast it's eating: 0 for not at all, 1 for as fast as it can when it's young.
    /// </summary>
    public static NeuronId Eating { get; } = new("ate");

    /// <summary>
    /// Whether another sabpole has lately tried to mate with it and nothing came of it: 1 the moment that happens, fading to 0 within
    /// a few seconds.
    /// </summary>
    public static NeuronId Advance { get; } = new("adv");

    /// <remarks>
    /// Last, so the properties above are initialized by the time it reads them.
    /// </remarks>
    public static ImmutableArray<NeuronId> BuiltIn { get; }
        = [Fix, Off, Energy, Food, Nourishment, Mating, Pregnancy, Speed, TurningSpeed, Bump, Eating, Advance];
}
