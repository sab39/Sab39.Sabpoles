using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// Gets saved worlds to and from the browser.
/// </summary>
internal static class WorldFiles
{
    /// <summary>
    /// What a file picker should offer. Plain .zip as well, for ones that have been unpacked, edited and zipped
    /// up again.
    /// </summary>
    public const string Extensions = ".sabpoles,.zip";

    /// <summary>
    /// The biggest file it will try to load, in bytes: far bigger than any world comes to.
    /// </summary>
    private const long MaxFileSize = 256 * 1024 * 1024;

    /// <summary>
    /// Has the browser download whatever <paramref name="write"/> writes.
    /// </summary>
    /// <remarks>
    /// All of the writing is before the first await, so no tick can come in the middle of it.
    /// </remarks>
    public static async Task Download(IJSRuntime js, string name, Action<Stream> write)
    {
        MemoryStream file = new();
        write(file);
        file.Position = 0;

        using DotNetStreamReference reference = new(file);

        try
        {
            await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./_content/Sab39.Sabpoles.UI.BlazorSVG/sabpolesView.js");
            await module.InvokeVoidAsync("download", name, reference);
        }
        catch (JSDisconnectedException)
        {
            // The browser went away, so there's nowhere left to download it to.
        }
    }

    /// <summary>
    /// A copy of a file from the browser, since those can only be read asynchronously.
    /// </summary>
    public static async Task<MemoryStream> Upload(IBrowserFile from)
    {
        MemoryStream file = new();
        await using (var upload = from.OpenReadStream(MaxFileSize)) await upload.CopyToAsync(file);
        file.Position = 0;

        return file;
    }
}