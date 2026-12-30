using System.Diagnostics;

using Sab39.Sabric.UI;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// When the world is drawn: once a frame, or while it's running as fast as it can, only once a second so that
/// drawing it doesn't slow it down.
/// </summary>
/// <remarks>
/// Views of things in the world ask it before redrawing for a change (<see cref="IsDue"/>), and catch up when
/// it says to (<see cref="CaughtUp"/>), so that everything drawn is as of the same moment.
/// </remarks>
public sealed class WorldDrawing : IDisposable
{
    private readonly FrameTracker frames;

    public WorldDrawing(FrameTracker frames)
    {
        this.frames = frames;
        frames.Framed += HandleFramed;
    }

    /// <summary>
    /// How often the world is drawn while <see cref="IsSlow"/>.
    /// </summary>
    private static readonly TimeSpan slowInterval = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Whether the world is only drawn once a second, by <see cref="DrawIfDue"/>. Turning it off draws whatever
    /// had been held back.
    /// </summary>
    public bool IsSlow
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            Restart();
            if (!value) CaughtUp?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Whether something in the world that's changed can redraw now, rather than waiting for
    /// <see cref="CaughtUp"/>.
    /// </summary>
    public bool IsDue
    {
        get => !IsSlow || field;
        private set;
    }

    /// <summary>
    /// Raised each time the world is drawn, however often that is.
    /// </summary>
    public event EventHandler? Drawn;

    /// <summary>
    /// Raised when anything that's been holding back from redrawing should do it now.
    /// </summary>
    public event EventHandler? CaughtUp;

    /// <summary>
    /// Whether how the water is moving is drawn over the world.
    /// </summary>
    public bool ShowsCurrents
    {
        get;
        set
        {
            if (field == value) return;

            field = value;
            ShowsCurrentsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Raised when <see cref="ShowsCurrents"/> changes.
    /// </summary>
    public event EventHandler? ShowsCurrentsChanged;

    /// <summary>
    /// Draws the world if it's only being drawn once a second and it's been that long.
    /// </summary>
    public void DrawIfDue()
    {
        if (!IsSlow || Stopwatch.GetElapsedTime(this.lastDrawn) < slowInterval) return;

        IsDue = true;
        try
        {
            CaughtUp?.Invoke(this, EventArgs.Empty);
            NoteDrawn();
        }
        finally
        {
            IsDue = false;
        }
    }

    private void HandleFramed(object? sender, EventArgs args)
    {
        if (!IsSlow) NoteDrawn();
    }

    private void NoteDrawn()
    {
        this.lastDrawn = Stopwatch.GetTimestamp();
        this.drawnInWindow++;

        var elapsed = Stopwatch.GetElapsedTime(this.windowStarted, this.lastDrawn);
        if (elapsed >= measuringWindow)
        {
            PerSecond = this.drawnInWindow / elapsed.TotalSeconds;
            (this.windowStarted, this.drawnInWindow) = (this.lastDrawn, 0);
        }

        Drawn?.Invoke(this, EventArgs.Empty);
    }

    // How often that comes to.

    private static readonly TimeSpan measuringWindow = TimeSpan.FromSeconds(0.5);

    private long lastDrawn = Stopwatch.GetTimestamp();
    private long windowStarted = Stopwatch.GetTimestamp();
    private int drawnInWindow;

    /// <summary>
    /// How many times a second the world has been being drawn lately, or null if it hasn't been long enough to
    /// tell.
    /// </summary>
    public double? PerSecond { get; private set; }

    /// <summary>
    /// Measures how often it's drawn from now, since it's just started being drawn or changed how often it is.
    /// </summary>
    public void Restart()
    {
        this.lastDrawn = this.windowStarted = Stopwatch.GetTimestamp();
        this.drawnInWindow = 0;
        PerSecond = null;
    }

    public void Dispose() => this.frames.Framed -= HandleFramed;
}
