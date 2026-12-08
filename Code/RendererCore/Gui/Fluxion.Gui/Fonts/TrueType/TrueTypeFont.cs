// SPDX-License-Identifier: BSD-2-Clause
using System.Buffers.Binary;

using System.Diagnostics.CodeAnalysis;

namespace Fluxion.Gui;

/// <summary>
/// A TrueType font read from the bytes of a .ttf file: the metrics, the character map and the quadratic outlines of the glyphs, which
/// <see cref="TrueTypeRasterizer"/> turns into coverage. Fonts with CFF outlines (.otf) and font collections are not supported. All values are
/// in font units; <see cref="UnitsPerEm"/> converts them. The outline functions keep scratch arrays, so one font is used by one thread at a time.
/// </summary>
public sealed partial class TrueTypeFont
{
    private const uint TrueTypeVersion = 0x00010000;
    private const uint AppleTrueTypeTag = 0x74727565;
    private const uint TagHead = 0x68656164;
    private const uint TagHhea = 0x68686561;
    private const uint TagMaxp = 0x6D617870;
    private const uint TagCmap = 0x636D6170;
    private const uint TagLoca = 0x6C6F6361;
    private const uint TagGlyf = 0x676C7966;
    private const uint TagHmtx = 0x686D7478;
    private const int TableCountOffset = 4;
    private const int TableDirectoryOffset = 12;
    private const int TableRecordOffsetField = 8;
    private const int GlyphMinXOffset = 2;
    private const int GlyphMinYOffset = 4;
    private const int GlyphMaxXOffset = 6;
    private const int GlyphMaxYOffset = 8;
    private const int TableRecordSize = 16;
    private const int HeadUnitsPerEmOffset = 18;
    private const int HeadIndexToLocFormatOffset = 50;
    private const int HheaAscentOffset = 4;
    private const int HheaDescentOffset = 6;
    private const int HheaLineGapOffset = 8;
    private const int HheaMetricCountOffset = 34;
    private const int MaxpGlyphCountOffset = 4;
    private const int HorizontalMetricSize = 4;

    private readonly byte[] _data;
    private int _glyf;
    private int _loca;
    private int _hmtx;
    private int _horizontalMetricCount;
    private bool _longOffsets;

    private TrueTypeFont(byte[] data) => _data = data;

    /// <summary>The number of font units per em.</summary>
    public int UnitsPerEm { get; private set; }

    /// <summary>The distance from the base line to the top of the highest glyphs.</summary>
    public int Ascent { get; private set; }

    /// <summary>The distance from the base line to the bottom of the lowest glyphs; negative.</summary>
    public int Descent { get; private set; }

    /// <summary>The extra space between lines.</summary>
    public int LineGap { get; private set; }

    /// <summary>The number of glyphs.</summary>
    public int GlyphCount { get; private set; }

    /// <summary>Reads a font from the bytes of a .ttf file, which the font keeps; fails when the data is not a supported TrueType font.</summary>
    public static bool TryLoad(byte[] data, [NotNullWhen(true)] out TrueTypeFont? font)
    {
        font = null;
        var candidate = new TrueTypeFont(data);
        if (!candidate.ReadTables())
            return false;
        font = candidate;
        return true;
    }

    /// <summary>The scale that converts font units into pixels for a line height of <paramref name="pixelHeight"/>, from the ascent to the descent.</summary>
    public float GetScaleForPixelHeight(float pixelHeight) => pixelHeight / (Ascent - Descent);

    /// <summary>The glyph of a character; 0, the missing glyph, when the font does not have it.</summary>
    public int FindGlyphIndex(int codepoint) => _cmapFormat switch
    {
        CmapFormatSegments => FindInSegments(codepoint),
        CmapFormatGroups => FindInGroups(codepoint),
        _ => 0,
    };

    /// <summary>The distance to the next glyph and the distance from the pen to the left edge of the glyph.</summary>
    public void GetHorizontalMetrics(int glyph, out int advance, out int leftSideBearing)
    {
        var index = int.Min(glyph, _horizontalMetricCount - 1);
        advance = ReadUInt16(_hmtx + (index * HorizontalMetricSize));
        leftSideBearing = glyph < _horizontalMetricCount
            ? ReadInt16(_hmtx + (glyph * HorizontalMetricSize) + sizeof(ushort))
            : ReadInt16(_hmtx + (_horizontalMetricCount * HorizontalMetricSize) + ((glyph - _horizontalMetricCount) * sizeof(short)));
    }

    /// <summary>The bounding box of the outline of a glyph; false for glyphs without an outline, such as the space.</summary>
    public bool GetGlyphBox(int glyph, out int minX, out int minY, out int maxX, out int maxY)
    {
        (minX, minY, maxX, maxY) = (0, 0, 0, 0);
        if (!GetGlyphRange(glyph, out var offset, out _))
            return false;
        (minX, minY, maxX, maxY) = (ReadInt16(offset + GlyphMinXOffset), ReadInt16(offset + GlyphMinYOffset), ReadInt16(offset + GlyphMaxXOffset), ReadInt16(offset + GlyphMaxYOffset));
        return maxX > minX && maxY > minY;
    }

    private bool ReadTables()
    {
        if (_data.Length < TableDirectoryOffset)
            return false;
        var version = ReadUInt32(0);
        if (version != TrueTypeVersion && version != AppleTrueTypeTag)
            return false;
        int head = -1, hhea = -1, maxp = -1, cmap = -1;
        var tableCount = ReadUInt16(TableCountOffset);
        for (var index = 0; index < tableCount; ++index)
        {
            var record = TableDirectoryOffset + (index * TableRecordSize);
            if (record + TableRecordSize > _data.Length)
                return false;
            var offset = (int)ReadUInt32(record + TableRecordOffsetField);
            switch (ReadUInt32(record))
            {
                case TagHead: head = offset; break;
                case TagHhea: hhea = offset; break;
                case TagMaxp: maxp = offset; break;
                case TagCmap: cmap = offset; break;
                case TagLoca: _loca = offset; break;
                case TagGlyf: _glyf = offset; break;
                case TagHmtx: _hmtx = offset; break;
            }
        }

        if (head < 0 || hhea < 0 || maxp < 0 || cmap < 0 || _loca == 0 || _glyf == 0 || _hmtx == 0)
            return false;
        UnitsPerEm = ReadUInt16(head + HeadUnitsPerEmOffset);
        _longOffsets = ReadInt16(head + HeadIndexToLocFormatOffset) != 0;
        (Ascent, Descent, LineGap) = (ReadInt16(hhea + HheaAscentOffset), ReadInt16(hhea + HheaDescentOffset), ReadInt16(hhea + HheaLineGapOffset));
        _horizontalMetricCount = ReadUInt16(hhea + HheaMetricCountOffset);
        GlyphCount = ReadUInt16(maxp + MaxpGlyphCountOffset);
        if (UnitsPerEm == 0 || _horizontalMetricCount == 0 || Ascent <= Descent)
            return false;
        return ReadCmap(cmap);
    }

    private bool GetGlyphRange(int glyph, out int offset, out int length)
    {
        (offset, length) = (0, 0);
        if (glyph < 0 || glyph >= GlyphCount)
            return false;
        int start, end;
        if (_longOffsets)
            (start, end) = ((int)ReadUInt32(_loca + (glyph * sizeof(uint))), (int)ReadUInt32(_loca + ((glyph + 1) * sizeof(uint))));
        else
            (start, end) = (ReadUInt16(_loca + (glyph * sizeof(ushort))) * 2, ReadUInt16(_loca + ((glyph + 1) * sizeof(ushort))) * 2);
        if (end <= start || _glyf + end > _data.Length)
            return false;
        (offset, length) = (_glyf + start, end - start);
        return true;
    }

    private ushort ReadUInt16(int offset) => offset + sizeof(ushort) <= _data.Length ? BinaryPrimitives.ReadUInt16BigEndian(_data.AsSpan(offset)) : (ushort)0;

    private short ReadInt16(int offset) => offset + sizeof(short) <= _data.Length ? BinaryPrimitives.ReadInt16BigEndian(_data.AsSpan(offset)) : (short)0;

    private uint ReadUInt32(int offset) => offset + sizeof(uint) <= _data.Length ? BinaryPrimitives.ReadUInt32BigEndian(_data.AsSpan(offset)) : 0;

    private byte ReadByte(int offset) => offset < _data.Length ? _data[offset] : (byte)0;
}
