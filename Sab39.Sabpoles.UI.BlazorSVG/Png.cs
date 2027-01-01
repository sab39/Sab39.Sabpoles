using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Sab39.Sabpoles.UI.BlazorSVG;

/// <summary>
/// Writes pictures as PNGs, with no more of the format than the dashboard's take.
/// </summary>
internal static class Png
{
    /// <summary>
    /// A picture as an address that can go straight into the page.
    /// </summary>
    /// <param name="width">How many places across it is.</param>
    /// <param name="height">How many places down it is.</param>
    /// <param name="rows">A row at a time from the top, each starting with a 0 to say that what follows is just as it is. Each place is a byte saying where in the palette its colour is, or its red, green and blue if there's no palette.</param>
    /// <param name="palette">The red, green and blue of each colour in turn, or null for none.</param>
    public static string ToDataUri(int width, int height, byte[] rows, byte[]? palette = null)
    {
        using MemoryStream png = new();
        png.Write([0x89, .. "PNG\r\n"u8, 0x1a, (byte)'\n']);

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);

        // Eight bits for each number, and whether there's a palette.
        (header[8], header[9]) = (8, palette is null ? (byte)2 : (byte)3);
        WriteChunk(png, "IHDR", header);

        if (palette is not null)
        {
            // The first colour is clear, and the rest are solid.
            WriteChunk(png, "PLTE", palette);
            WriteChunk(png, "tRNS", [0]);
        }

        WriteChunk(png, "IDAT", Compress(rows));
        WriteChunk(png, "IEND", []);

        return $"data:image/png;base64,{Convert.ToBase64String(png.ToArray())}";
    }

    private static byte[] Compress(byte[] rows)
    {
        using MemoryStream compressed = new();

        // Closed before what's in it is read, so that everything has been written.
        using (ZLibStream zlib = new(compressed, CompressionLevel.Fastest))
        {
            zlib.Write(rows);
        }

        return compressed.ToArray();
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
