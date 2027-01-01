using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Sab39.Sabpoles.UI.BlazorSVG.Web;

/// <summary>
/// Stops the server soon after the last page connected to it is closed, since otherwise it would be easy to forget, and building has to wait for it.
/// </summary>
/// <remarks>
/// Only for when the server runs the worlds. A world that runs in the browser isn't connected to the server at all, so there's no telling whether anybody's still watching it.
/// </remarks>
internal sealed partial class IdleShutdown(TimeSpan limit, IHostApplicationLifetime lifetime, ILogger<IdleShutdown> logger) : CircuitHandler, IHostedService, IDisposable
{
    private readonly Lock gate = new();

    private int connected;

    private Timer? timer;

    /// <summary>
    /// How long it waits for a page to connect to begin with, if that's longer. Opening a browser and loading the first page can take a while.
    /// </summary>
    private static readonly TimeSpan startingLimit = TimeSpan.FromMinutes(2);

    public Task StartAsync(CancellationToken cancellationToken)
    {
        lock (this.gate)
        {
            this.timer = new(_ => StopIfIdle());
            if (this.connected == 0) Wait(startingLimit > limit ? startingLimit : limit);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        lock (this.gate)
        {
            this.connected++;
            this.timer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        return Task.CompletedTask;
    }

    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        lock (this.gate)
        {
            this.connected--;
            if (this.connected == 0) Wait(limit);
        }

        return Task.CompletedTask;
    }

    private void Wait(TimeSpan time) => this.timer?.Change(time, Timeout.InfiniteTimeSpan);

    private void StopIfIdle()
    {
        // Something might have connected just as the time ran out.
        lock (this.gate)
        {
            if (this.connected > 0) return;
        }

        LogStopping(logger);
        lifetime.StopApplication();
    }

    [LoggerMessage(LogLevel.Information, "Stopping, since nothing's connected.")]
    private static partial void LogStopping(ILogger logger);

    public void Dispose() => this.timer?.Dispose();
}
