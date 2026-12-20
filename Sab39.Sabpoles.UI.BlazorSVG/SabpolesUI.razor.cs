using Microsoft.AspNetCore.Components;

using Sab39.Sabric.UI.BlazorSVG;
using Sab39.Sabpoles.Engine;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// One run of the simulation: the session, the loop that ticks it, and the SVG it draws into.
/// </summary>
public sealed partial class SabpolesUI : GameUIBase<SabpolesSession>
{
    [Inject]
    private NavigationManager navigation { get; set; } = default!;

    // The world decides how much there is to see, rather than the two of them agreeing separately:
    // the arena, and the column beside it.
    public float ViewWidth => ArenaLayout.ViewWidth;
    public float ViewHeight => ArenaLayout.ViewHeight;

    /// <summary>
    /// A run from the page's <c>?seed=</c>, if it has one, so a run can be repeated exactly. Without
    /// one, a seed is picked at random and put into the page's address, so whatever run is on
    /// screen can always be repeated from its address.
    /// </summary>
    /// <remarks>
    /// Replacing the address rather than adding to history, so Back doesn't land on the seedless
    /// one and pick yet another seed. While prerendering, navigating is a redirect, and the run
    /// that matters is the one the redirected page starts; interactively, it only rewrites the
    /// address, and this session carries on with the seed it now shows.
    /// </remarks>
    protected override SabpolesSession CreateSession()
    {
        if (RequestedSeed() is { } requested) return new(requested);

        var seed = Random.Shared.Next();
        this.navigation.NavigateTo(this.navigation.GetUriWithQueryParameter("seed", seed), replace: true);

        return new(seed);
    }

    private int? RequestedSeed()
    {
        var query = new Uri(this.navigation.Uri).Query.TrimStart('?');

        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var (key, value) = pair.IndexOf('=') is var equals and >= 0 ? (pair[..equals], pair[(equals + 1)..]) : (pair, "");
            if (key == "seed" && int.TryParse(value, out var seed)) return seed;
        }

        return null;
    }

    /// <remarks>
    /// A simulation has no game over: it runs for as long as it is on screen.
    /// </remarks>
    protected override bool IsGameOver => false;

    protected override void NotifyGameOver() { }
}
