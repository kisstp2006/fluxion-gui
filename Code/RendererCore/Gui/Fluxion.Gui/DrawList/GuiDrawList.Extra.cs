// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public sealed partial class GuiDrawList
{
    private const float QuadraticBezierWeight = 2;

    private readonly GuiList<int> _triangulation = new();
    private readonly GuiList<GuiDrawChannel> _channels = new();
    private int _channelCount = 1;
    private int _channelCurrent;

    /// <summary>The renderer calls this callback to set up its state for the UI again, for example after a callback of the application changed it.</summary>
    public static readonly GuiDrawCallback ResetRenderState = static (_, in _) => { };

    /// <summary>Adds the outline of an ellipse with radii along its axes, turned by <paramref name="rotation"/> radians.</summary>
    public void AddEllipse(Vector2 center, Vector2 radius, uint col, float rotation = 0, int segments = 0, float thickness = 1)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        PathEllipticalArcTo(center, radius, rotation, 0, float.Tau * (segments - 1) / int.Max(segments, 1), segments <= 0 ? 0 : segments - 1);
        if (segments <= 0)
            _path.RemoveLast();
        PathStroke(col, GuiDrawFlags.Closed, thickness);
    }

    /// <summary>Adds a filled ellipse.</summary>
    public void AddEllipseFilled(Vector2 center, Vector2 radius, uint col, float rotation = 0, int segments = 0)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        PathEllipticalArcTo(center, radius, rotation, 0, float.Tau * (segments - 1) / int.Max(segments, 1), segments <= 0 ? 0 : segments - 1);
        if (segments <= 0)
            _path.RemoveLast();
        PathFillConvex(col);
    }

    /// <summary>Adds an arc of an ellipse; 0 segments picks the number from the larger radius.</summary>
    public void PathEllipticalArcTo(Vector2 center, Vector2 radius, float rotation, float minAngle, float maxAngle, int segments = 0)
    {
        if (segments <= 0)
        {
            maxAngle = minAngle + float.Tau;
            segments = int.Max(2, _data.GetCircleSegmentCount(float.Max(radius.X, radius.Y)));
        }

        var (sin, cos) = float.SinCos(rotation);
        for (var index = 0; index <= segments; ++index)
        {
            var angle = minAngle + (index * (maxAngle - minAngle) / segments);
            var point = new Vector2(float.Cos(angle) * radius.X, float.Sin(angle) * radius.Y);
            _path.Add(center + new Vector2((point.X * cos) - (point.Y * sin), (point.X * sin) + (point.Y * cos)));
        }
    }

    /// <summary>Adds a quadratic Bezier curve.</summary>
    public void AddBezierQuadratic(Vector2 p1, Vector2 p2, Vector2 p3, uint col, float thickness, int segments = 0)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        PathLineTo(p1);
        PathBezierQuadraticCurveTo(p2, p3, segments);
        PathStroke(col, GuiDrawFlags.None, thickness);
    }

    /// <summary>Adds a quadratic Bezier curve from the last point of the path.</summary>
    public void PathBezierQuadraticCurveTo(Vector2 p2, Vector2 p3, int segments = 0)
    {
        var p1 = _path.IsEmpty ? p2 : _path.Last();
        if (segments <= 0)
        {
            var length = (p2 - p1).Length() + (p3 - p2).Length();
            segments = length > 0 ? int.Clamp((int)(length / BezierPixelsPerSegment), 2, MaxBezierSegments) : DefaultBezierSegments;
        }

        for (var index = 1; index <= segments; ++index)
        {
            var fraction = (float)index / segments;
            var remaining = 1 - fraction;
            _path.Add((p1 * (remaining * remaining)) + (p2 * (QuadraticBezierWeight * remaining * fraction)) + (p3 * (fraction * fraction)));
        }
    }

    /// <summary>Fills a simple polygon that may be concave, cut into triangles by ear clipping; its edges are not anti-aliased.</summary>
    public void AddConcavePolyFilled(ReadOnlySpan<Vector2> points, uint col)
    {
        if (points.Length < TriangleIndices || GuiColor.GetAlpha(col) == 0)
            return;
        var triangles = points.Length - 2;
        var first = PrimReserve(triangles * TriangleIndices, points.Length, out var indices, out var vertices);
        var uv = _data.TexUvWhitePixel;
        for (var index = 0; index < points.Length; ++index)
            vertices[index] = new GuiDrawVert(points[index], uv, col);
        var written = Triangulate(points, indices, first);
        PrimUnreserve((triangles * TriangleIndices) - written, 0);
    }

    /// <summary>Fills the path, which may be concave, and clears it.</summary>
    public void PathFillConcave(uint col)
    {
        AddConcavePolyFilled(_path.AsSpan(), col);
        _path.Clear();
    }

    /// <summary>Adds a texture on a quad of any shape, with a texture coordinate at each corner.</summary>
    public void AddImageQuad(GuiTextureId textureId, Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, Vector2 uv1, Vector2 uv2, Vector2 uv3, Vector2 uv4, uint col = GuiColor.White)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        var push = textureId != _currentTextureId;
        if (push)
            PushTextureId(textureId);
        PrimQuadUV(p1, p2, p3, p4, uv1, uv2, uv3, uv4, col);
        if (push)
            PopTextureId();
    }

    /// <summary>Adds a texture on a rectangle with rounded corners.</summary>
    public void AddImageRounded(GuiTextureId textureId, Vector2 min, Vector2 max, Vector2 uvMin, Vector2 uvMax, uint col, float rounding, GuiDrawFlags flags = GuiDrawFlags.None)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        if (rounding < MinRounding)
        {
            AddImage(textureId, min, max, uvMin, uvMax, col);
            return;
        }

        var push = textureId != _currentTextureId;
        if (push)
            PushTextureId(textureId);
        var firstVertex = VtxBuffer.Count;
        PathRect(min, max, rounding, flags);
        PathFillConvex(col);
        ShadeVertsLinearUV(firstVertex, VtxBuffer.Count, min, max, uvMin, uvMax);
        if (push)
            PopTextureId();
    }

    /// <summary>Sets the texture coordinates of vertices from their place in the rectangle, clamped to it.</summary>
    public void ShadeVertsLinearUV(int firstVertex, int endVertex, Vector2 min, Vector2 max, Vector2 uvMin, Vector2 uvMax)
    {
        var size = max - min;
        var uvSize = uvMax - uvMin;
        var scale = new Vector2(size.X != 0 ? uvSize.X / size.X : 0, size.Y != 0 ? uvSize.Y / size.Y : 0);
        var low = Vector2.Min(uvMin, uvMax);
        var high = Vector2.Max(uvMin, uvMax);
        foreach (ref var vertex in VtxBuffer.AsSpan()[firstVertex..endVertex])
            vertex.Uv = Vector2.Clamp(uvMin + ((vertex.Pos - min) * scale), low, high);
    }

    /// <summary>
    /// Adds a call of the application's own between the triangles before and after; the renderer calls it with this list and the command.
    /// <see cref="ResetRenderState"/> asks the renderer to set its state for the UI again.
    /// </summary>
    public void AddCallback(GuiDrawCallback callback, object? data = null)
    {
        ref var command = ref CmdBuffer.Last();
        if (command.ElemCount != 0 || command.UserCallback is not null)
        {
            AddDrawCmd();
            command = ref CmdBuffer.Last();
        }

        command.UserCallback = callback;
        command.UserCallbackData = data;
        AddDrawCmd();
    }

    /// <summary>
    /// Splits the list into <paramref name="count"/> channels that are drawn in their order after <see cref="ChannelsMerge"/>, whatever order they
    /// were filled in; for example to draw backgrounds behind items that come later.
    /// </summary>
    public void ChannelsSplit(int count)
    {
        if (_channelCount > 1 || count < 2)
            return;
        while (_channels.Count < count)
            _channels.Add(new GuiDrawChannel());
        (_channelCount, _channelCurrent) = (count, 0);
        for (var index = 1; index < count; ++index)
        {
            var channel = _channels[index];
            channel.Commands.Clear();
            channel.Indices.Clear();
            channel.Commands.Add(new GuiDrawCmd { ClipRect = _currentClipRect, TextureId = _currentTextureId });
        }
    }

    /// <summary>Sends what follows to the channel.</summary>
    public void ChannelsSetCurrent(int index)
    {
        if (index == _channelCurrent || (uint)index >= (uint)_channelCount)
            return;
        SwapChannel(_channelCurrent);
        _channelCurrent = index;
        SwapChannel(index);
        if (CmdBuffer.IsEmpty)
            AddDrawCmd();
        else
            OnChangedHeader();
    }

    /// <summary>Puts the channels back together, the first channel at the back.</summary>
    public void ChannelsMerge()
    {
        if (_channelCount <= 1)
            return;
        ChannelsSetCurrent(0);
        if (CmdBuffer.Count > 0 && CmdBuffer.Last().ElemCount == 0 && CmdBuffer.Last().UserCallback is null)
            CmdBuffer.RemoveLast();
        for (var index = 1; index < _channelCount; ++index)
        {
            var channel = _channels[index];
            var indexBase = (uint)IdxBuffer.Count;
            foreach (var command in channel.Commands)
            {
                if (command.ElemCount == 0 && command.UserCallback is null)
                    continue;
                var moved = command with { IdxOffset = command.IdxOffset + indexBase };
                if (!CmdBuffer.IsEmpty && CanMerge(CmdBuffer.Last(), moved))
                    CmdBuffer.Last().ElemCount += moved.ElemCount;
                else
                    CmdBuffer.Add(moved);
            }

            IdxBuffer.AddRange(channel.Indices.AsSpan());
        }

        _channelCount = 1;
        AddDrawCmd();
    }

    private static bool CanMerge(in GuiDrawCmd previous, in GuiDrawCmd next) =>
        previous.UserCallback is null && next.UserCallback is null && previous.ClipRect == next.ClipRect && previous.TextureId == next.TextureId
        && previous.IdxOffset + previous.ElemCount == next.IdxOffset;

    private void SwapChannel(int index)
    {
        var channel = _channels[index];
        (CmdBuffer, channel.Commands) = (channel.Commands, CmdBuffer);
        (IdxBuffer, channel.Indices) = (channel.Indices, IdxBuffer);
    }

    /// <summary>Cuts the polygon into triangles by clipping ears; writes the indices and returns how many it wrote.</summary>
    private int Triangulate(ReadOnlySpan<Vector2> points, Span<uint> indices, uint firstVertex)
    {
        var remaining = _triangulation;
        remaining.Clear();
        for (var index = 0; index < points.Length; ++index)
            remaining.Add(index);
        var area = 0f;
        for (var index = 0; index < points.Length; ++index)
            area += Cross(points[index], points[(index + 1) % points.Length]);
        var orientation = area >= 0 ? 1f : -1f;
        var written = 0;
        var guard = remaining.Count * remaining.Count;
        var corner = 0;
        while (remaining.Count > TriangleIndices && guard-- > 0)
        {
            var count = remaining.Count;
            var previous = remaining[(corner + count - 1) % count];
            var current = remaining[corner % count];
            var next = remaining[(corner + 1) % count];
            if (IsEar(points, remaining.AsSpan(), previous, current, next, orientation))
            {
                indices[written++] = firstVertex + (uint)previous;
                indices[written++] = firstVertex + (uint)current;
                indices[written++] = firstVertex + (uint)next;
                remaining.RemoveAt(corner % count);
                corner = int.Max(corner - 1, 0);
                continue;
            }

            corner = (corner + 1) % count;
        }

        if (remaining.Count == TriangleIndices)
        {
            for (var index = 0; index < TriangleIndices; ++index)
                indices[written++] = firstVertex + (uint)remaining[index];
        }

        return written;
    }

    private static bool IsEar(ReadOnlySpan<Vector2> points, ReadOnlySpan<int> remaining, int previous, int current, int next, float orientation)
    {
        var (a, b, c) = (points[previous], points[current], points[next]);
        if (Cross(b - a, c - b) * orientation <= 0)
            return false;
        foreach (var other in remaining)
        {
            if (other != previous && other != current && other != next && InTriangle(points[other], a, b, c, orientation))
                return false;
        }

        return true;
    }

    private static bool InTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c, float orientation) =>
        Cross(b - a, point - a) * orientation >= 0 && Cross(c - b, point - b) * orientation >= 0 && Cross(a - c, point - c) * orientation >= 0;

    private static float Cross(Vector2 first, Vector2 second) => (first.X * second.Y) - (first.Y * second.X);

    /// <summary>The commands and indices of a channel while another one is filled; the vertices stay shared.</summary>
    private sealed class GuiDrawChannel : IDisposable
    {
        public GuiList<GuiDrawCmd> Commands = new();
        public GuiList<uint> Indices = new();

        public void Dispose()
        {
            Commands.Dispose();
            Indices.Dispose();
        }
    }
}
