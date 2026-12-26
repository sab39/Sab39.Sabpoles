namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// How fast a world runs. <see cref="Warp"/> is as fast as it can.
/// </summary>
public enum RunSpeed { Paused, Half, Normal, Double, Warp }

/// <summary>
/// What's on screen of a run: the world itself, or how its population is doing.
/// </summary>
public enum RunDisplay { World, Dashboard }
