using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// A picture made of shades of one colour, for showing how much there is at each of far more places than could each
/// be an element of the page.
/// </summary>
/// <remarks>
/// Written as a PNG with a palette, since that's all of the format it takes, and small, since most of a picture like
/// this is the same as what's next to it.
/// </remarks>
/// <param name="width">How many places across it is.</param>
/// <param name="height">How many places down it is.</param>
/// <param name="isVeil">Whether it's black instead, and the more there is somewhere the clearer it is, to go over colours that show through: none for nothing, and all for the most.</param>
public sealed class ShadedImage(int width, int height, bool isVeil = false)
{
    private readonly bool isVeil = isVeil;
    private readonly int width = width;
    private readonly int height = height;

    // A row at a time from the top, each starting with a 0 to say that what follows is just as it is.
    private readonly byte[] rows = new byte[height * (width + 1)];

    /// <summary>
    /// How much there is at a place, from 0 for nothing, which is left clear, to 1 for the lightest shade. Or for a veil, from 0 for black to 1 for clear.
    /// </summary>
    public float this[int x, int y]
    {
        set => this.rows[(y * (this.width + 1)) + 1 + x] = (byte)(value <= 0 ? 0 : 1 + (int)float.Round((ShadeCount - 1) * float.Min(1, value)));
    }

    private const int ShadeCount = 255;

    /// <summary>
    /// The shades to blend between, from hardly anything to the most, evenly spaced: blues from a little lighter than the dark
    /// background, to one that's pale but still dark enough for a white line to show up on.
    /// </summary>
    private static readonly (byte Red, byte Green, byte Blue)[] stops =
    [
        (0x12, 0x30, 0x60),
        (0x13, 0x3f, 0x7c),
        (0x15, 0x51, 0x9e),
        (0x1f, 0x68, 0xc0),
        (0x33, 0x85, 0xe0),
        (0x55, 0x9d, 0xf0),
        (0x7a, 0xb3, 0xf2),
    ];

    /// <summary>
    /// The same shades as a CSS gradient, left to right, for a key.
    /// </summary>
    public static string Gradient { get; } = $"linear-gradient(to right, {string.Join(", ", stops.Select(stop => $"rgb({stop.Red} {stop.Green} {stop.Blue})"))})";

    /// <summary>
    /// The picture as an address that can go straight into the page.
    /// </summary>
    public string ToDataUri()
    {
        using MemoryStream png = new();
        png.Write([0x89, .. "PNG\r\n"u8, 0x1a, (byte)'\n']);

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, this.width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), this.height);

        // Eight bits for each place, which say where in the palette its colour is.
        (header[8], header[9]) = (8, 3);

        WriteChunk(png, "IHDR", header);
        WriteChunk(png, "PLTE", this.isVeil ? new byte[palette.Length] : palette);

        // How solid each colour in the palette is, and any not mentioned are altogether.
        WriteChunk(png, "tRNS", this.isVeil ? [255, .. Enumerable.Range(0, ShadeCount).Select(index => (byte)(255 - (255 * index / (ShadeCount - 1))))] : [0]);
        WriteChunk(png, "IDAT", Compressed());
        WriteChunk(png, "IEND", []);

        return $"data:image/png;base64,{Convert.ToBase64String(png.ToArray())}";
    }

    private byte[] Compressed()
    {
        using MemoryStream compressed = new();

        // Closed before what's in it is read, so that everything has been written.
        using (ZLibStream zlib = new(compressed, CompressionLevel.Fastest))
        {
            zlib.Write(this.rows);
        }

        return compressed.ToArray();
    }

    private static readonly byte[] palette = [0, 0, 0, .. Enumerable.Range(0, ShadeCount).SelectMany(Shade)];

    private static byte[] Shade(int index)
    {
        var place = (float)index / (ShadeCount - 1) * (stops.Length - 1);
        var from = int.Min((int)place, stops.Length - 2);
        var (first, second) = (stops[from], stops[from + 1]);

        byte blend(byte one, byte other) => (byte)float.Round(float.Lerp(one, other, place - from));

        return [blend(first.Red, second.Red), blend(first.Green, second.Green), blend(first.Blue, second.Blue)];
    }

    private static void WriteChunk(Stream png, string type, byte[] data)
    {
        byte[] checkedPart = [.. Encoding.ASCII.GetBytes(type), .. data];

        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        png.Write(number);
        png.Write(checkedPart);
        BinaryPrimitives.WriteUInt32BigEndian(number, Checksum(checkedPart));
        png.Write(number);
    }

    /// <summary>
    /// The CRC-32 that a PNG has after each part of it.
    /// </summary>
    private static uint Checksum(byte[] data)
    {
        var remainder = uint.MaxValue;
        foreach (var value in data)
        {
            remainder ^= value;
            for (var bit = 0; bit < 8; bit++) remainder = (remainder >> 1) ^ ((remainder & 1) == 0 ? 0 : 0xedb88320);
        }

        return ~remainder;
    }
}
