// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public sealed partial class TrueTypeFont
{
    private const int CmapFormatSegments = 4;
    private const int CmapFormatGroups = 12;
    private const int PlatformUnicode = 0;
    private const int PlatformWindows = 3;
    private const int EncodingWindowsBmp = 1;
    private const int EncodingWindowsFull = 10;
    private const int CmapRecordsOffset = 4;
    private const int CmapRecordSize = 8;
    private const int CmapRecordTableField = 4;
    private const int RankUnicode = 1;
    private const int RankWindows = 3;
    private const int GroupEndField = 4;
    private const int GroupGlyphField = 8;
    private const int SegmentCountOffset = 6;
    private const int SegmentEndCodesOffset = 14;
    private const int GroupCountOffset = 12;
    private const int GroupsOffset = 16;
    private const int GroupSize = 12;
    private const int MaxCodepointInSegments = ushort.MaxValue;

    private int _cmapTable;
    private int _cmapFormat;

    private bool ReadCmap(int cmap)
    {
        var recordCount = ReadUInt16(cmap + sizeof(ushort));
        var bestRank = 0;
        for (var index = 0; index < recordCount; ++index)
        {
            var record = cmap + CmapRecordsOffset + (index * CmapRecordSize);
            var table = cmap + (int)ReadUInt32(record + CmapRecordTableField);
            var format = ReadUInt16(table);
            var rank = RankSubtable(ReadUInt16(record), ReadUInt16(record + sizeof(ushort)), format);
            if (rank <= bestRank)
                continue;
            (bestRank, _cmapTable, _cmapFormat) = (rank, table, format);
        }

        return bestRank > 0 ? true : false;
    }

    private static int RankSubtable(int platform, int encoding, int format)
    {
        if (format != CmapFormatSegments && format != CmapFormatGroups)
            return 0;
        var full = format == CmapFormatGroups ? 1 : 0;
        return platform switch
        {
            PlatformWindows when encoding is EncodingWindowsBmp or EncodingWindowsFull => RankWindows + full,
            PlatformUnicode => RankUnicode + full,
            _ => 0,
        };
    }

    private int FindInSegments(int codepoint)
    {
        if (codepoint > MaxCodepointInSegments)
            return 0;
        var segmentCount = ReadUInt16(_cmapTable + SegmentCountOffset) / 2;
        var endCodes = _cmapTable + SegmentEndCodesOffset;
        var startCodes = endCodes + (segmentCount * sizeof(ushort)) + sizeof(ushort);
        var deltas = startCodes + (segmentCount * sizeof(ushort));
        var rangeOffsets = deltas + (segmentCount * sizeof(ushort));
        var (low, high) = (0, segmentCount - 1);
        while (low <= high)
        {
            var middle = (low + high) / 2;
            var end = ReadUInt16(endCodes + (middle * sizeof(ushort)));
            if (end < codepoint)
            {
                low = middle + 1;
                continue;
            }

            var start = ReadUInt16(startCodes + (middle * sizeof(ushort)));
            if (start > codepoint)
            {
                high = middle - 1;
                continue;
            }

            return GlyphOfSegment(codepoint, middle, start, deltas, rangeOffsets);
        }

        return 0;
    }

    private int GlyphOfSegment(int codepoint, int segment, int start, int deltas, int rangeOffsets)
    {
        var delta = ReadUInt16(deltas + (segment * sizeof(ushort)));
        var rangeOffsetPosition = rangeOffsets + (segment * sizeof(ushort));
        var rangeOffset = ReadUInt16(rangeOffsetPosition);
        if (rangeOffset == 0)
            return (codepoint + delta) & ushort.MaxValue;
        var glyph = ReadUInt16(rangeOffsetPosition + rangeOffset + ((codepoint - start) * sizeof(ushort)));
        return glyph == 0 ? 0 : (glyph + delta) & ushort.MaxValue;
    }

    private int FindInGroups(int codepoint)
    {
        var (low, high) = (0, (int)ReadUInt32(_cmapTable + GroupCountOffset) - 1);
        while (low <= high)
        {
            var middle = (low + high) / 2;
            var group = _cmapTable + GroupsOffset + (middle * GroupSize);
            if (codepoint < ReadUInt32(group))
                high = middle - 1;
            else if (codepoint > ReadUInt32(group + GroupEndField))
                low = middle + 1;
            else
                return (int)(ReadUInt32(group + GroupGlyphField) + (uint)codepoint - ReadUInt32(group));
        }

        return 0;
    }
}
