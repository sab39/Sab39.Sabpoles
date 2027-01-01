namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// A picture in any colours at all, for when shades of one aren't enough: see <see cref="ShadedImage"/>. Black wherever nothing else is.
/// </summary>
/// <param name="width">How many places across it is.</param>
/// <param name="height">How many places down it is.</param>
public sealed class ColouredImage(int width, int height)
{
    private readonly int width = width;
    private readonly int height = height;

    private readonly byte[] rows = new byte[height * ((3 * width) + 1)];

    public (byte Red, byte Green, byte Blue) this[int x, int y]
    {
        set
        {
            var at = (y * ((3 * this.width) + 1)) + 1 + (3 * x);
            (this.rows[at], this.rows[at + 1], this.rows[at + 2]) = value;
        }
    }

    /// <inheritdoc cref="ShadedImage.ToDataUri"/>
    public string ToDataUri() => Png.ToDataUri(this.width, this.height, this.rows);
}
