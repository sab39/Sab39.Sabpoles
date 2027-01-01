using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Sab39.Sabpoles.UI.BlazorSVG.Web;

/// <summary>
/// Stops the server once no page has been connected to it for a while, since it's easy to forget it's running after closing the browser.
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
    /// As long as this from starting, too, if nothing ever connects.
    /// </summary>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        lock (this.gate)
        {
            this.timer = new(_ => StopIfIdle());
            if (this.connected == 0) Wait();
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
            if (this.connected == 0) Wait();
        }

        return Task.CompletedTask;
    }

    private void Wait() => this.timer?.Change(limit, Timeout.InfiniteTimeSpan);

    private void StopIfIdle()
    {
        // Something might have connected just as the time ran out.
        lock (this.gate)
        {
            if (this.connected > 0) return;
        }

        LogStopping(logger, limit.TotalMinutes);
        lifetime.StopApplication();
    }

    [LoggerMessage(LogLevel.Information, "Stopping, since nothing has been connected for {Minutes} minutes.")]
    private static partial void LogStopping(ILogger logger, double minutes);

    public void Dispose() => this.timer?.Dispose();
}
