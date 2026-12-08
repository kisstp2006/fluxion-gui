// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public sealed partial class TrueTypeFont
{
    private const int GlyphHeaderSize = 10;
    private const int MaxCompositeDepth = 8;
    private const int ComponentHeaderSize = 2 * sizeof(ushort);
    private const byte FlagOnCurve = 0x01;
    private const byte FlagXShort = 0x02;
    private const byte FlagYShort = 0x04;
    private const byte FlagRepeat = 0x08;
    private const byte FlagXSameOrPositive = 0x10;
    private const byte FlagYSameOrPositive = 0x20;
    private const ushort ComponentWordArguments = 0x0001;
    private const ushort ComponentXYValues = 0x0002;
    private const ushort ComponentScale = 0x0008;
    private const ushort ComponentMore = 0x0020;
    private const ushort ComponentXYScale = 0x0040;
    private const ushort ComponentTwoByTwo = 0x0080;
    private const float F2Dot14Scale = 1.0f / 16384;
    private const float FlattenTolerance = 3;

    private Vector2[] _points = [];
    private byte[] _flags = [];
    private int[] _contourEnds = [];
    private Vector2[] _lines = [];
    private int _lineCount;

    /// <summary>
    /// The outline of a glyph, transformed by <paramref name="transform"/>, as straight line segments, two points per segment; curves are split
    /// into segments that are short enough for the scale of the transform. The span is valid until the next call.
    /// </summary>
    public ReadOnlySpan<Vector2> GetGlyphLines(int glyph, in TrueTypeTransform transform)
    {
        _lineCount = 0;
        AddGlyph(glyph, transform, 0);
        return _lines.AsSpan(0, _lineCount);
    }

    private static void Reserve<T>(ref T[] array, int count)
    {
        if (array.Length < count)
            Array.Resize(ref array, int.Max(count, array.Length * 2));
    }

    private void AddGlyph(int glyph, in TrueTypeTransform transform, int depth)
    {
        if (depth > MaxCompositeDepth || !GetGlyphRange(glyph, out var offset, out _))
            return;
        var contourCount = ReadInt16(offset);
        if (contourCount >= 0)
            AddSimpleGlyph(offset, contourCount, transform);
        else
            AddCompositeGlyph(offset + GlyphHeaderSize, transform, depth);
    }

    private void AddSimpleGlyph(int offset, int contourCount, in TrueTypeTransform transform)
    {
        if (contourCount == 0)
            return;
        Reserve(ref _contourEnds, contourCount);
        var position = offset + GlyphHeaderSize;
        for (var index = 0; index < contourCount; ++index, position += sizeof(ushort))
            _contourEnds[index] = ReadUInt16(position);
        var pointCount = _contourEnds[contourCount - 1] + 1;
        position += sizeof(ushort) + ReadUInt16(position);
        ReadPoints(position, pointCount);
        var start = 0;
        foreach (var end in _contourEnds.AsSpan(0, contourCount))
        {
            if (end >= start && end < pointCount)
                AddContour(start, end, transform);
            start = end + 1;
        }
    }

    private void ReadPoints(int position, int pointCount)
    {
        Reserve(ref _flags, pointCount);
        Reserve(ref _points, pointCount);
        for (var count = 0; count < pointCount;)
        {
            var flags = ReadByte(position++);
            var repeat = (flags & FlagRepeat) != 0 ? ReadByte(position++) : 0;
            for (var index = 0; index <= repeat && count < pointCount; ++index)
                _flags[count++] = flags;
        }

        var value = 0;
        for (var index = 0; index < pointCount; ++index)
        {
            value += ReadCoordinate(ref position, _flags[index], FlagXShort, FlagXSameOrPositive);
            _points[index].X = value;
        }

        value = 0;
        for (var index = 0; index < pointCount; ++index)
        {
            value += ReadCoordinate(ref position, _flags[index], FlagYShort, FlagYSameOrPositive);
            _points[index].Y = value;
        }
    }

    private bool IsOnCurve(int point) => (_flags[point] & FlagOnCurve) != 0;

    private int ReadCoordinate(ref int position, byte flags, byte shortFlag, byte sameFlag)
    {
        if ((flags & shortFlag) != 0)
        {
            var delta = ReadByte(position++);
            return (flags & sameFlag) != 0 ? delta : -delta;
        }

        if ((flags & sameFlag) != 0)
            return 0;
        var value = ReadInt16(position);
        position += sizeof(short);
        return value;
    }

    private void AddContour(int start, int end, in TrueTypeTransform transform)
    {
        int first, last;
        Vector2 begin;
        if (IsOnCurve(start))
            (begin, first, last) = (_points[start], start + 1, end);
        else if (IsOnCurve(end))
            (begin, first, last) = (_points[end], start, end - 1);
        else
            (begin, first, last) = ((_points[start] + _points[end]) * GuiDrawList.Half, start, end);

        var current = transform.Apply(begin);
        var beginPixel = current;
        var control = default(Vector2);
        var hasControl = false;
        for (var index = first; index <= last; ++index)
        {
            var point = transform.Apply(_points[index]);
            if (IsOnCurve(index))
            {
                current = hasControl ? AddCurve(current, control, point) : AddLine(current, point);
                hasControl = false;
            }
            else if (hasControl)
            {
                current = AddCurve(current, control, (control + point) * GuiDrawList.Half);
                control = point;
            }
            else
            {
                (control, hasControl) = (point, true);
            }
        }

        if (hasControl)
            AddCurve(current, control, beginPixel);
        else
            AddLine(current, beginPixel);
    }

    private Vector2 AddLine(Vector2 from, Vector2 to)
    {
        Reserve(ref _lines, _lineCount + 2);
        _lines[_lineCount++] = from;
        _lines[_lineCount++] = to;
        return to;
    }

    private Vector2 AddCurve(Vector2 from, Vector2 control, Vector2 to)
    {
        var deviation = from - (control * 2) + to;
        var segments = 1 + (int)float.Sqrt(float.Sqrt(FlattenTolerance * deviation.LengthSquared()));
        var previous = from;
        for (var index = 1; index <= segments; ++index)
        {
            var fraction = (float)index / segments;
            var remaining = 1 - fraction;
            var point = (from * (remaining * remaining)) + (control * (2 * remaining * fraction)) + (to * (fraction * fraction));
            previous = AddLine(previous, point);
        }

        return to;
    }

    private void AddCompositeGlyph(int position, in TrueTypeTransform transform, int depth)
    {
        ushort flags;
        do
        {
            flags = ReadUInt16(position);
            var component = ReadUInt16(position + sizeof(ushort));
            position += ComponentHeaderSize;
            float dx, dy;
            if ((flags & ComponentWordArguments) != 0)
                (dx, dy, position) = (ReadInt16(position), ReadInt16(position + sizeof(short)), position + (2 * sizeof(short)));
            else
                (dx, dy, position) = ((sbyte)ReadByte(position), (sbyte)ReadByte(position + 1), position + 2);
            if ((flags & ComponentXYValues) == 0)
                (dx, dy) = (0, 0);
            var (xAxis, yAxis) = (new Vector2(1, 0), new Vector2(0, 1));
            if ((flags & ComponentScale) != 0)
            {
                var scale = ReadInt16(position) * F2Dot14Scale;
                (xAxis, yAxis, position) = (new Vector2(scale, 0), new Vector2(0, scale), position + 2);
            }
            else if ((flags & ComponentXYScale) != 0)
            {
                (xAxis, yAxis) = (new Vector2(ReadInt16(position) * F2Dot14Scale, 0), new Vector2(0, ReadInt16(position + sizeof(short)) * F2Dot14Scale));
                position += 2 * sizeof(short);
            }
            else if ((flags & ComponentTwoByTwo) != 0)
            {
                xAxis = new Vector2(ReadInt16(position), ReadInt16(position + sizeof(short))) * F2Dot14Scale;
                position += 2 * sizeof(short);
                yAxis = new Vector2(ReadInt16(position), ReadInt16(position + sizeof(short))) * F2Dot14Scale;
                position += 2 * sizeof(short);
            }

            AddGlyph(component, transform.Combine(new TrueTypeTransform(xAxis, yAxis, new Vector2(dx, dy))), depth + 1);
        }
        while ((flags & ComponentMore) != 0);
    }
}
