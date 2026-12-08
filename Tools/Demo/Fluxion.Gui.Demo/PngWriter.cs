// SPDX-License-Identifier: BSD-2-Clause
using System.Buffers.Binary;
using System.IO.Compression;

namespace Fluxion.Gui.Demo;

/// <summary>Writes RGBA8 pixels, rows top first, as a PNG file: what the demo captures with --capture.</summary>
internal static class PngWriter
{
    private const int BytesPerPixel = 4;
    private const byte BitDepth = 8;
    private const byte ColorTypeRgba = 6;
    private const byte FilterNone = 0;
    private const uint CrcPolynomial = 0xEDB88320;
    private const int BitsPerByte = 8;
    private static readonly byte[] s_signature = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly uint[] s_crcTable = BuildCrcTable();

    public static void Write(string path, ReadOnlySpan<byte> pixels, int width, int height)
    {
        using var file = File.Create(path);
        file.Write(s_signature);
        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], height);
        (header[8], header[9], header[10], header[11], header[12]) = (BitDepth, ColorTypeRgba, 0, 0, 0);
        Chunk(file, "IHDR"u8, header);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            var stride = width * BytesPerPixel;
            for (var row = 0; row < height; ++row)
            {
                zlib.WriteByte(FilterNone);
                zlib.Write(pixels.Slice(row * stride, stride));
            }
        }

        Chunk(file, "IDAT"u8, compressed.ToArray());
        Chunk(file, "IEND"u8, []);
    }

    private static void Chunk(Stream file, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> word = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteInt32BigEndian(word, data.Length);
        file.Write(word);
        file.Write(type);
        file.Write(data);
        var crc = Crc(Crc(uint.MaxValue, type), data) ^ uint.MaxValue;
        BinaryPrimitives.WriteUInt32BigEndian(word, crc);
        file.Write(word);
    }

    private static uint Crc(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes)
            crc = s_crcTable[(crc ^ value) & byte.MaxValue] ^ (crc >> BitsPerByte);
        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[byte.MaxValue + 1];
        for (uint entry = 0; entry < table.Length; ++entry)
        {
            var crc = entry;
            for (var bit = 0; bit < BitsPerByte; ++bit)
                crc = (crc & 1) != 0 ? CrcPolynomial ^ (crc >> 1) : crc >> 1;
            table[entry] = crc;
        }

        return table;
    }
}
