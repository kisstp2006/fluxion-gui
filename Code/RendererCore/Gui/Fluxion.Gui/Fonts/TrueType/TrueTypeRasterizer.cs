// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Turns closed outlines made of line segments into anti-aliased coverage. Every segment adds the signed area it covers to the cells of a buffer,
/// split exactly at the pixel boundaries it crosses; summing the cells along the rows then gives the winding-weighted coverage of each pixel, so
/// no edge list has to be sorted. Overlapping outlines of the same direction are clamped to full coverage. One instance is reused for many
/// glyphs.
/// </summary>
public sealed class TrueTypeRasterizer
{
    private const int Padding = 2;

    private float[] _cells = [];
    private int _width;
    private int _height;

    /// <summary>Starts a bitmap of the size with no coverage.</summary>
    public void Begin(int width, int height)
    {
        (_width, _height) = (width, height);
        var size = (width * height) + Padding;
        if (_cells.Length < size)
            _cells = new float[size];
        _cells.AsSpan(0, size).Clear();
    }

    /// <summary>Adds the segments of an outline, two points per segment, in pixels of the bitmap.</summary>
    public void AddLines(ReadOnlySpan<Vector2> points)
    {
        for (var index = 0; index + 1 < points.Length; index += 2)
            AddLine(points[index], points[index + 1]);
    }

    /// <summary>Writes the coverage, 0 to 255, into <paramref name="coverage"/> with <paramref name="stride"/> bytes per row.</summary>
    public void Resolve(Span<byte> coverage, int stride)
    {
        var sum = 0.0f;
        for (var row = 0; row < _height; ++row)
        {
            for (var column = 0; column < _width; ++column)
            {
                sum += _cells[(row * _width) + column];
                coverage[(row * stride) + column] = (byte)(float.Min(float.Abs(sum), 1) * byte.MaxValue);
            }
        }
    }

    private void AddLine(Vector2 from, Vector2 to)
    {
        if (from.Y == to.Y)
            return;
        var direction = 1.0f;
        if (from.Y > to.Y)
            (from, to, direction) = (to, from, -1);
        var slope = (to.X - from.X) / (to.Y - from.Y);
        var crossingX = from.X + (float.Max(0, -from.Y) * slope);
        var lastRow = int.Min(_height, (int)float.Ceiling(to.Y));
        for (var row = int.Max(0, (int)from.Y); row < lastRow; ++row)
        {
            var height = float.Min(row + 1, to.Y) - float.Max(row, from.Y);
            var nextX = crossingX + (slope * height);
            AddSpan(row * _width, float.Max(0, crossingX), float.Max(0, nextX), height * direction);
            crossingX = nextX;
        }
    }

    private void AddSpan(int rowStart, float startX, float endX, float area)
    {
        var (left, right) = startX < endX ? (startX, endX) : (endX, startX);
        var leftCell = (int)float.Floor(left);
        var rightCell = (int)float.Ceiling(right);
        if (rightCell <= leftCell + 1)
        {
            var middle = ((startX + endX) * GuiDrawList.Half) - leftCell;
            Add(rowStart + leftCell, area * (1 - middle));
            Add(rowStart + leftCell + 1, area * middle);
            return;
        }

        var inverseWidth = 1 / (right - left);
        var leftFraction = left - leftCell;
        var firstShare = GuiDrawList.Half * inverseWidth * (1 - leftFraction) * (1 - leftFraction);
        var rightFraction = right - rightCell + 1;
        var lastShare = GuiDrawList.Half * inverseWidth * rightFraction * rightFraction;
        Add(rowStart + leftCell, area * firstShare);
        if (rightCell == leftCell + 2)
        {
            Add(rowStart + leftCell + 1, area * (1 - firstShare - lastShare));
        }
        else
        {
            var secondShare = inverseWidth * (1 + GuiDrawList.Half - leftFraction);
            Add(rowStart + leftCell + 1, area * (secondShare - firstShare));
            for (var cell = leftCell + 2; cell < rightCell - 1; ++cell)
                Add(rowStart + cell, area * inverseWidth);
            var beforeLast = secondShare + ((rightCell - 1 - (leftCell + 2)) * inverseWidth);
            Add(rowStart + rightCell - 1, area * (1 - beforeLast - lastShare));
        }

        Add(rowStart + rightCell, area * lastShare);
    }

    private void Add(int cell, float area)
    {
        if ((uint)cell < (uint)_cells.Length)
            _cells[cell] += area;
    }
}
