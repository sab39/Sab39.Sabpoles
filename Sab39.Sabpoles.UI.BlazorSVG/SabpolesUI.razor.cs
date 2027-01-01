using System.Diagnostics;
using System.Numerics;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

using Sab39.Sabric.UI;
using Sab39.Sabric.UI.BlazorSVG;
using Sab39.Sabpoles.Engine;
using Sab39.Sabpoles.Universe;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// One run of the simulation: the session, the loop that ticks it, and the SVG it draws into,
/// looked at through a camera that can be dragged to pan and wheeled to zoom.
/// </summary>
public sealed partial class SabpolesUI : GameUIBase<SabpolesSession>
{
    [Inject]
    private IJSRuntime js { get; set; } = default!;

    private Camera camera = null!;

    private WorldDrawing drawing = null!;

    private ElementReference svg;

    /// <summary>
    /// The id of the group holding the sabpoles, which the copies of them drawn across the world's
    /// edges use.
    /// </summary>
    private const string SabpolesId = "sabpoles-sabpoles";

    private IJSObjectReference? viewModule;

    /// <summary>
    /// The window the camera looks through, centred on it, as an SVG viewBox.
    /// </summary>
    /// <remarks>
    /// Invariant formatting because SVG attribute values are not localised and Blazor WASM takes its
    /// culture from the browser.
    /// </remarks>
    private static string viewBox
        => FormattableString.Invariant($"{-ArenaLayout.Extent.X / 2} {-ArenaLayout.Extent.Y / 2} {ArenaLayout.Extent.X} {ArenaLayout.Extent.Y}");

    /// <summary>
    /// The run to show, not started yet: a new one or one carrying on from a saved world.
    /// </summary>
    [Parameter]
    [EditorRequired]
    public SabpolesSession Run { get; set; } = default!;

    /// <summary>
    /// How fast it's going when it starts.
    /// </summary>
    [Parameter]
    public RunSpeed StartingSpeed { get; set; } = RunSpeed.Normal;

    /// <summary>
    /// What's on screen when it starts.
    /// </summary>
    [Parameter]
    public RunDisplay StartingDisplay { get; set; } = RunDisplay.World;

    /// <summary>
    /// Raised to leave this run for the start screen.
    /// </summary>
    [Parameter]
    public EventCallback OnExit { get; set; }

    protected override SabpolesSession CreateSession() => Run;

    /// <remarks>
    /// The camera needs the frame tracker the base built. It starts out over the middle of the
    /// world, zoomed out to see all of it.
    /// </remarks>
    protected override void OnInitialized()
    {
        base.OnInitialized();

        this.camera = new(Frames)
        {
            Extent = ArenaLayout.Extent,
            Position = Torus.Size / 2,
            Zoom = ArenaLayout.MinZoom,
        };

        this.drawing = new(Frames);
        (this.speed, this.display) = (StartingSpeed, StartingDisplay);
    }

    /// <remarks>
    /// A simulation has no game over: it runs for as long as it is on screen.
    /// </remarks>
    protected override bool IsGameOver => false;

    protected override void NotifyGameOver() { }

    private bool isRenderDue;

    /// <remarks>
    /// Only when something here has changed, rather than after every key and pointer event.
    /// </remarks>
    protected override bool ShouldRender()
    {
        var isDue = this.isRenderDue;
        this.isRenderDue = false;

        return isDue;
    }

    private void RenderAgain()
    {
        this.isRenderDue = true;
        StateHasChanged();
    }

    // Speed, and what's on screen.

    private static readonly (RunSpeed, string, string)[] speeds =
    [
        (RunSpeed.Paused, "Pause", "Stop the world (P)"),
        (RunSpeed.Half, "½×", "Half speed"),
        (RunSpeed.Normal, "1×", "Normal speed"),
        (RunSpeed.Double, "2×", "Double speed"),
        (RunSpeed.Warp, "Warp", "As fast as it can go, drawing the world only once a second"),
    ];

    private static readonly (RunDisplay, string, string)[] displays =
    [
        (RunDisplay.World, "World", "Show the world itself"),
        (RunDisplay.Dashboard, "Dashboard", "Show how the population is doing"),
    ];

    private RunSpeed speed;

    private RunDisplay display;

    /// <summary>
    /// The speed it was at before it was paused, to go back to.
    /// </summary>
    private RunSpeed speedBeforePause = RunSpeed.Normal;

    /// <summary>
    /// P pauses the simulation, and resumes it at the speed it was at. Panning and zooming still work while
    /// paused.
    /// </summary>
    protected override void OnKeyPressed(string code)
    {
        if (code == "KeyP") SetSpeed(this.speed is RunSpeed.Paused ? this.speedBeforePause : RunSpeed.Paused);
    }

    private void SetSpeed(RunSpeed speed)
    {
        if (speed == this.speed) return;

        if (speed is RunSpeed.Paused) this.speedBeforePause = this.speed;
        this.speed = speed;

        ApplySpeed();
        RenderAgain();
    }

    /// <summary>
    /// Shows the world or the dashboard, at whatever speed it's running.
    /// </summary>
    private void SetDisplay(RunDisplay display)
    {
        if (display == this.display) return;

        this.display = display;
        this.drawing.Restart();
        RenderAgain();
    }

    private void ToggleCurrents()
    {
        this.drawing.ShowsCurrents = !this.drawing.ShowsCurrents;
        RenderAgain();
    }

    protected override void OnParametersSet() => ApplySpeed();

    private void ApplySpeed()
    {
        Clock.IsPaused = this.speed is RunSpeed.Paused;
        Clock.TimeScale = this.speed switch
        {
            RunSpeed.Half => 0.5f,
            RunSpeed.Double => 2,
            _ => 1,
        };

        this.drawing.IsSlow = this.speed is RunSpeed.Warp;
        if (this.speed is RunSpeed.Warp && !this.isWarping) _ = Warp();
    }

    private bool isWarping;
    private bool isDisposed;

    /// <summary>
    /// How long to run ticks for at a time in warp, before seeing to anything else: short enough that
    /// buttons still answer quickly.
    /// </summary>
    private static readonly TimeSpan warpBurst = TimeSpan.FromMilliseconds(50);

    /// <summary>
    /// Runs the world as fast as it can go for as long as it's meant to be in warp, whether or not the browser
    /// is asking for frames, and draws it once a second if it's on screen.
    /// </summary>
    /// <remarks>
    /// On the same thread as everything else here, so nothing else ever sees a tick half done. Each tick
    /// goes through the clock, as if just the time it's worth had passed, so that its time carries on from
    /// there afterwards.
    /// </remarks>
    private async Task Warp()
    {
        this.isWarping = true;

        try
        {
            while (true)
            {
                // In a browser, yielding alone never gets as far as letting it draw.
                if (OperatingSystem.IsBrowser()) await Task.Delay(1); else await Task.Yield();

                if (this.isDisposed || this.speed is not RunSpeed.Warp) return;

                var started = Stopwatch.GetTimestamp();
                while (Stopwatch.GetElapsedTime(started) < warpBurst) Clock.Advance(Clock.TickMillis);

                if (this.display is RunDisplay.World) this.drawing.DrawIfDue();
            }
        }
        catch (Exception exception)
        {
            // Nothing is waiting for this, so it would never be seen otherwise.
            await DispatchExceptionAsync(exception);
        }
        finally
        {
            this.isWarping = false;
        }
    }

    // Settings.

    private bool showsSettings;

    /// <remarks>
    /// Closing takes focus away with it, so the container gets it back, to go on hearing keys.
    /// </remarks>
    private async Task ToggleSettings()
    {
        this.showsSettings = !this.showsSettings;
        RenderAgain();

        if (!this.showsSettings) await this.ContainerDiv.FocusAsync();
    }

    // Dragging: where the pointer was last, in screen pixels, while a drag is under way, and how many
    // view units a pixel was worth when it started.
    private Vector2? dragFrom;
    private float viewUnitsPerPixel;

    private async Task OnPointerDown(PointerEventArgs args)
    {
        if (args.Button != 0) return;

        if (await ViewGeometry() is not (_, var perPixel)) return;

        this.dragFrom = new((float)args.ClientX, (float)args.ClientY);
        this.viewUnitsPerPixel = perPixel;
    }

    /// <summary>
    /// Moves the camera with the pointer, so the world under it stays under it.
    /// </summary>
    private void OnPointerMove(PointerEventArgs args)
    {
        if (this.dragFrom is not { } from) return;

        Vector2 to = new((float)args.ClientX, (float)args.ClientY);
        this.dragFrom = to;

        this.camera.Position = Wrapped(this.camera.Position - ((to - from) * this.viewUnitsPerPixel / this.camera.Zoom));
    }

    private void OnPointerUp(PointerEventArgs args) => this.dragFrom = null;

    /// <summary>
    /// Zooms in or out about the pointer: the world point under it stays under it.
    /// </summary>
    private async Task OnWheel(WheelEventArgs args)
    {
        if (await ViewGeometry() is not ((var centreX, var centreY), var viewUnitsPerPixel)) return;

        Vector2 pointer = new(((float)args.ClientX - centreX) * viewUnitsPerPixel, ((float)args.ClientY - centreY) * viewUnitsPerPixel);

        var before = this.camera.ToWorld(pointer);
        this.camera.Zoom = float.Clamp(this.camera.Zoom * float.Exp(-(float)args.DeltaY * WheelZoomRate), ArenaLayout.MinZoom, ArenaLayout.MaxZoom);
        this.camera.Position = Wrapped(this.camera.Position + (before - this.camera.ToWorld(pointer)));
    }

    /// <summary>
    /// How much a pixel of wheel movement zooms by, as a power of e.
    /// </summary>
    private const float WheelZoomRate = 0.0015f;

    /// <summary>
    /// Keeps the middle of the view over the world by wrapping round it, as everything else in it
    /// does.
    /// </summary>
    private static Vector2 Wrapped(Vector2 position)
        => new(Wrapped(position.X, Torus.Size.X), Wrapped(position.Y, Torus.Size.Y));

    // Modulo that comes out non-negative, since C#'s % takes the sign of the dividend.
    private static float Wrapped(float value, float size) => ((value % size) + size) % size;

    /// <summary>
    /// Where the middle of the view is on screen, in pixels, and how many view units a pixel is.
    /// </summary>
    /// <remarks>
    /// With the viewBox centred and fitted inside the element rather than covering it, the middle
    /// of the element is the middle of the view, and a pixel is worth the larger of the two
    /// view-to-element ratios.
    /// </remarks>
    private async Task<((float X, float Y) Centre, float ViewUnitsPerPixel)?> ViewGeometry()
    {
        float[] rect;

        try
        {
            this.viewModule ??= await this.js.InvokeAsync<IJSObjectReference>("import", "./_content/Sab39.Sabpoles.UI.BlazorSVG/sabpolesView.js");
            rect = await this.viewModule.InvokeAsync<float[]>("screenRect", this.svg);
        }
        catch (JSDisconnectedException)
        {
            // The browser went away mid-gesture, so there's nothing left to pan or zoom.
            return null;
        }

        var (left, top, width, height) = (rect[0], rect[1], rect[2], rect[3]);
        var perPixel = ViewUnitsPerPixel(width, height);

        return ((left + (width / 2), top + (height / 2)), perPixel);
    }

    /// <summary>
    /// How many view units a pixel is worth, for an element this many pixels across and down: the
    /// larger of the two view-to-element ratios, since the view is fitted inside it.
    /// </summary>
    private static float ViewUnitsPerPixel(float width, float height)
        => float.Max(ArenaLayout.Extent.X / width, ArenaLayout.Extent.Y / height);

    /// <summary>
    /// How much of the view is actually on screen at zoom 1, in view units: at least the nominal
    /// extent, and more one way when the element isn't the same shape, since the view is fitted
    /// inside it rather than cropped.
    /// </summary>
    private Vector2 visibleExtent = ArenaLayout.Extent;

    /// <summary>
    /// The same, shared with every sabpole so that one off screen can skip redrawing: updated in
    /// place, so a resize re-renders none of them by itself.
    /// </summary>
    private readonly VisibleArea visibleArea = new();

    private IJSObjectReference? sizeObserver;
    private DotNetObjectReference<SabpolesUI>? selfReference;

    /// <remarks>
    /// Starts watching the view's size once it's on screen, which is the first moment there's an
    /// element to watch.
    /// </remarks>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender) return;

        try
        {
            this.viewModule ??= await this.js.InvokeAsync<IJSObjectReference>("import", "./_content/Sab39.Sabpoles.UI.BlazorSVG/sabpolesView.js");
            this.selfReference = DotNetObjectReference.Create(this);
            this.sizeObserver = await this.viewModule.InvokeAsync<IJSObjectReference>("observeSize", this.svg, this.selfReference);
        }
        catch (JSDisconnectedException)
        {
            // The browser went away before it could be watched; there's nothing to draw for.
        }
    }

    /// <summary>
    /// Called from the page whenever the view's element changes size, in CSS pixels.
    /// </summary>
    /// <remarks>
    /// Re-renders this root, which otherwise seldom does, so that what's drawn round the edges
    /// covers the new shape. Rare enough not to matter.
    /// </remarks>
    [JSInvokable]
    public void OnViewResized(float width, float height)
    {
        if (width <= 0 || height <= 0) return;

        var extent = new Vector2(width, height) * ViewUnitsPerPixel(width, height);
        if (extent == this.visibleExtent) return;

        this.visibleExtent = extent;
        this.visibleArea.Extent = extent;
        RenderAgain();
    }

    /// <remarks>
    /// The base stops the loop and releases what it built; the camera, the size observer and the
    /// script module are this component's own. Base first, so the loop is stopped before anything
    /// it might still be driving goes away.
    /// </remarks>
    public override async ValueTask DisposeAsync()
    {
        this.isDisposed = true;
        await base.DisposeAsync();

        this.camera.Dispose();
        this.drawing.Dispose();

        try
        {
            if (this.sizeObserver is not null && this.viewModule is not null)
            {
                await this.viewModule.InvokeVoidAsync("stopObserving", this.sizeObserver);
                await this.sizeObserver.DisposeAsync();
            }

            if (this.viewModule is not null) await this.viewModule.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // Nothing to release: the browser that held it is already gone.
        }

        this.selfReference?.Dispose();
    }
}
