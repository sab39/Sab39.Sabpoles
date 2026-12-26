using Microsoft.AspNetCore.Components;

using Sab39.Sabric.Engine;
using Sab39.Sabric.UI.BlazorSVG;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// Everything in the world that's an object. Those that come and go do so on screen only when the world is
/// drawn: see <see cref="WorldDrawing"/>.
/// </summary>
public sealed class WorldObjectsView : ItemListViewBase<GameObjectBase>
{
    [CascadingParameter]
    public WorldDrawing? Drawing { get; set; }

    protected override object GetKey(GameObjectBase item) => item.GameObjectId;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        Drawing?.CaughtUp += HandleCaughtUp;
    }

    protected override void OnDisposing()
    {
        base.OnDisposing();
        Drawing?.CaughtUp -= HandleCaughtUp;
    }

    private void HandleCaughtUp(object? sender, EventArgs args) => Invalidate();

    protected override bool ShouldRender() => Drawing is null or { IsDue: true } && base.ShouldRender();
}
