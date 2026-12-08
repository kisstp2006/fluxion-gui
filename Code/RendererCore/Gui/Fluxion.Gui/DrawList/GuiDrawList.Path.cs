// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public sealed partial class GuiDrawList
{
    private const int QuarterSamples = GuiDrawListSharedData.ArcFastSampleCount / 4;
    private const int LeftSample = QuarterSamples * 2;
    private const int TopSample = QuarterSamples * 3;
    private const float BezierWeight = 3;
    private const int DefaultBezierSegments = 16;
    private const float BezierPixelsPerSegment = 8;
    private const int MaxBezierSegments = 64;

    /// <summary>Removes all points of the path.</summary>
    public void PathClear() => _path.Clear();

    /// <summary>Adds a point to the path.</summary>
    public void PathLineTo(Vector2 position) => _path.Add(position);

    /// <summary>Adds a point to the path unless it equals the last one.</summary>
    public void PathLineToMergeDuplicate(Vector2 position)
    {
        if (_path.IsEmpty || _path.Last() != position)
            _path.Add(position);
    }

    /// <summary>Fills the path, which has to be convex, and clears it.</summary>
    public void PathFillConvex(uint col)
    {
        AddConvexPolyFilled(_path.AsSpan(), col);
        _path.Clear();
    }

    /// <summary>Draws the path as a line and clears it.</summary>
    public void PathStroke(uint col, GuiDrawFlags flags = GuiDrawFlags.None, float thickness = 1)
    {
        AddPolyline(_path.AsSpan(), col, flags, thickness);
        _path.Clear();
    }

    /// <summary>Adds an arc from angle <paramref name="minAngle"/> to <paramref name="maxAngle"/> in radians, clockwise on screen; 0 segments picks the number from the radius.</summary>
    public void PathArcTo(Vector2 center, float radius, float minAngle, float maxAngle, int segments = 0)
    {
        if (radius < MinRounding)
        {
            _path.Add(center);
            return;
        }

        if (segments <= 0)
            segments = int.Max(2, (int)float.Ceiling(_data.GetCircleSegmentCount(radius) * float.Abs(maxAngle - minAngle) / float.Tau));
        for (var index = 0; index <= segments; ++index)
        {
            var angle = minAngle + (index * (maxAngle - minAngle) / segments);
            _path.Add(center + (new Vector2(float.Cos(angle), float.Sin(angle)) * radius));
        }
    }

    /// <summary>
    /// Adds an arc between two samples of <see cref="GuiDrawListSharedData.ArcFastVertices"/>, without trigonometry; 0 at the right, a quarter of
    /// the samples at the bottom; from a higher sample to a lower one it runs backwards. <paramref name="step"/> 0 picks the distance between samples
    /// from the radius.
    /// </summary>
    public void PathArcToFast(Vector2 center, float radius, int minSample, int maxSample, int step = 0)
    {
        if (radius < MinRounding)
        {
            _path.Add(center);
            return;
        }

        if (step <= 0)
            step = int.Max(1, GuiDrawListSharedData.ArcFastSampleCount / _data.GetCircleSegmentCount(radius));
        var samples = GuiDrawListSharedData.ArcFastVertices;
        var direction = maxSample >= minSample ? 1 : -1;
        for (var sample = minSample; ; sample += step * direction)
        {
            if ((sample - maxSample) * direction > 0)
                sample = maxSample;
            _path.Add(center + (samples[((sample % samples.Length) + samples.Length) % samples.Length] * radius));
            if (sample == maxSample)
                break;
        }
    }

    /// <summary>Adds the corners of a rectangle, with rounded corners as <paramref name="flags"/> selects; no flags round all corners.</summary>
    public void PathRect(Vector2 min, Vector2 max, float rounding = 0, GuiDrawFlags flags = GuiDrawFlags.None)
    {
        if ((flags & GuiDrawFlags.RoundCornersAll) == 0 && (flags & GuiDrawFlags.RoundCornersNone) == 0)
            flags |= GuiDrawFlags.RoundCornersAll;
        rounding = float.Min(rounding, float.Min(float.Abs(max.X - min.X), float.Abs(max.Y - min.Y)) * GuiDrawList.Half);
        if (rounding < MinRounding || (flags & GuiDrawFlags.RoundCornersNone) != 0)
        {
            PathLineTo(min);
            PathLineTo(new Vector2(max.X, min.Y));
            PathLineTo(max);
            PathLineTo(new Vector2(min.X, max.Y));
            return;
        }

        var topLeft = (flags & GuiDrawFlags.RoundCornersTopLeft) != 0 ? rounding : 0;
        var topRight = (flags & GuiDrawFlags.RoundCornersTopRight) != 0 ? rounding : 0;
        var bottomRight = (flags & GuiDrawFlags.RoundCornersBottomRight) != 0 ? rounding : 0;
        var bottomLeft = (flags & GuiDrawFlags.RoundCornersBottomLeft) != 0 ? rounding : 0;
        PathArcToFast(new Vector2(min.X + topLeft, min.Y + topLeft), topLeft, LeftSample, TopSample);
        PathArcToFast(new Vector2(max.X - topRight, min.Y + topRight), topRight, TopSample, GuiDrawListSharedData.ArcFastSampleCount);
        PathArcToFast(new Vector2(max.X - bottomRight, max.Y - bottomRight), bottomRight, 0, QuarterSamples);
        PathArcToFast(new Vector2(min.X + bottomLeft, max.Y - bottomLeft), bottomLeft, QuarterSamples, LeftSample);
    }

    /// <summary>Adds a cubic Bezier curve from the last point of the path.</summary>
    public void PathBezierCubicCurveTo(Vector2 p2, Vector2 p3, Vector2 p4, int segments = 0)
    {
        var p1 = _path.IsEmpty ? p2 : _path.Last();
        if (segments <= 0)
        {
            var length = (p2 - p1).Length() + (p3 - p2).Length() + (p4 - p3).Length();
            segments = length > 0 ? int.Clamp((int)(length / BezierPixelsPerSegment), 2, MaxBezierSegments) : DefaultBezierSegments;
        }

        for (var index = 1; index <= segments; ++index)
        {
            var fraction = (float)index / segments;
            var remaining = 1 - fraction;
            var w1 = remaining * remaining * remaining;
            var w2 = BezierWeight * remaining * remaining * fraction;
            var w3 = BezierWeight * remaining * fraction * fraction;
            var w4 = fraction * fraction * fraction;
            _path.Add((p1 * w1) + (p2 * w2) + (p3 * w3) + (p4 * w4));
        }
    }
}
