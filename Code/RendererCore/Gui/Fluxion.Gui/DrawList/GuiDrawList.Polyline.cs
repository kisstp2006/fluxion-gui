// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public sealed partial class GuiDrawList
{
    private const float MaxMiterScale = 4;
    private const float MinNormalLengthSquared = 1e-6f;
    private const int TriangleIndices = 3;
    private const int ThinLineVertices = 3;
    private const int ThickLineVertices = 4;
    private const int ThinLineIndices = 12;
    private const int ThickLineIndices = 18;

    /// <summary>Adds a line through the points, closed with <see cref="GuiDrawFlags.Closed"/>.</summary>
    public void AddPolyline(ReadOnlySpan<Vector2> points, uint col, GuiDrawFlags flags, float thickness)
    {
        if (points.Length < 2 || GuiColor.GetAlpha(col) == 0)
            return;
        var closed = (flags & GuiDrawFlags.Closed) != 0;
        if ((Flags & GuiDrawListFlags.AntiAliasedLines) != 0)
            AddPolylineAntiAliased(points, col, closed, thickness);
        else
            AddPolylineHard(points, col, closed, thickness);
    }

    /// <summary>Adds a filled convex polygon.</summary>
    public void AddConvexPolyFilled(ReadOnlySpan<Vector2> points, uint col)
    {
        if (points.Length < TriangleIndices || GuiColor.GetAlpha(col) == 0)
            return;
        var uv = _data.TexUvWhitePixel;
        var count = points.Length;
        if ((Flags & GuiDrawListFlags.AntiAliasedFill) == 0)
        {
            var first = PrimReserve((count - 2) * TriangleIndices, count, out var indices, out var vertices);
            for (var index = 0; index < count; ++index)
                vertices[index] = new GuiDrawVert(points[index], uv, col);
            for (var index = 2; index < count; ++index)
                WriteTriangle(indices[((index - 2) * TriangleIndices)..], first, first + (uint)index - 1, first + (uint)index);
            return;
        }

        var fringe = FringeScale;
        var transparent = col & ~GuiColor.AlphaMask;
        var firstVertex = PrimReserve(((count - 2) * TriangleIndices) + (count * QuadIndices), count * 2, out var fillIndices, out var fillVertices);
        ComputeNormals(points, true, PolygonOrientation(points));
        for (var index = 0; index < count; ++index)
        {
            var normal = AverageNormal(_normals[(index + count - 1) % count], _normals[index]) * (fringe * GuiDrawList.Half);
            fillVertices[index * 2] = new GuiDrawVert(points[index] - normal, uv, col);
            fillVertices[(index * 2) + 1] = new GuiDrawVert(points[index] + normal, uv, transparent);
        }

        var offset = 0;
        for (var index = 2; index < count; ++index, offset += TriangleIndices)
            WriteTriangle(fillIndices[offset..], firstVertex, firstVertex + ((uint)(index - 1) * 2), firstVertex + ((uint)index * 2));
        for (var index = 0; index < count; ++index, offset += QuadIndices)
        {
            var current = firstVertex + ((uint)index * 2);
            var next = firstVertex + ((uint)((index + 1) % count) * 2);
            WriteQuad(fillIndices[offset..], current, next, next + 1, current + 1);
        }
    }

    private static void WriteTriangle(Span<uint> indices, uint first, uint second, uint third)
    {
        indices[0] = first;
        indices[1] = second;
        indices[2] = third;
    }

    private static float PolygonOrientation(ReadOnlySpan<Vector2> points)
    {
        var area = 0.0f;
        for (var index = 0; index < points.Length; ++index)
        {
            var current = points[index];
            var next = points[(index + 1) % points.Length];
            area += (current.X * next.Y) - (next.X * current.Y);
        }

        return area < 0 ? -1 : 1;
    }

    private static Vector2 AverageNormal(Vector2 first, Vector2 second)
    {
        var average = (first + second) * GuiDrawList.Half;
        var lengthSquared = average.LengthSquared();
        if (lengthSquared < MinNormalLengthSquared)
            return first;
        return average * float.Min(1 / lengthSquared, MaxMiterScale);
    }

    private void ComputeNormals(ReadOnlySpan<Vector2> points, bool closed, float orientation)
    {
        var count = points.Length;
        _normals.SetCount(count);
        var segments = closed ? count : count - 1;
        for (var index = 0; index < segments; ++index)
        {
            var delta = points[(index + 1) % count] - points[index];
            var lengthSquared = delta.LengthSquared();
            if (lengthSquared > 0)
                delta *= 1 / float.Sqrt(lengthSquared);
            _normals[index] = new Vector2(delta.Y, -delta.X) * orientation;
        }

        if (!closed)
            _normals[count - 1] = _normals[count - 2];
    }

    private void AddPolylineHard(ReadOnlySpan<Vector2> points, uint col, bool closed, float thickness)
    {
        var uv = _data.TexUvWhitePixel;
        var count = points.Length;
        var segments = closed ? count : count - 1;
        var first = PrimReserve(segments * QuadIndices, segments * QuadVertices, out var indices, out var vertices);
        for (var segment = 0; segment < segments; ++segment)
        {
            var start = points[segment];
            var end = points[(segment + 1) % count];
            var delta = end - start;
            var lengthSquared = delta.LengthSquared();
            if (lengthSquared > 0)
                delta *= 1 / float.Sqrt(lengthSquared);
            var side = new Vector2(delta.Y, -delta.X) * (thickness * GuiDrawList.Half);
            var vertex = segment * QuadVertices;
            vertices[vertex] = new GuiDrawVert(start + side, uv, col);
            vertices[vertex + 1] = new GuiDrawVert(end + side, uv, col);
            vertices[vertex + 2] = new GuiDrawVert(end - side, uv, col);
            vertices[vertex + QuadVertices - 1] = new GuiDrawVert(start - side, uv, col);
            var firstVertex = first + (uint)vertex;
            WriteQuad(indices[(segment * QuadIndices)..], firstVertex, firstVertex + 1, firstVertex + 2, firstVertex + QuadVertices - 1);
        }
    }

    private void AddPolylineAntiAliased(ReadOnlySpan<Vector2> points, uint col, bool closed, float thickness)
    {
        var uv = _data.TexUvWhitePixel;
        var count = points.Length;
        var segments = closed ? count : count - 1;
        var fringe = FringeScale;
        var transparent = col & ~GuiColor.AlphaMask;
        var thin = thickness <= fringe;
        var perPoint = thin ? ThinLineVertices : ThickLineVertices;
        var first = PrimReserve(segments * (thin ? ThinLineIndices : ThickLineIndices), count * perPoint, out var indices, out var vertices);
        ComputeNormals(points, closed, 1);
        var inner = thin ? 0 : (thickness - fringe) * GuiDrawList.Half;
        for (var index = 0; index < count; ++index)
        {
            var normal = closed || index > 0 ? AverageNormal(_normals[(index + count - 1) % count], _normals[index]) : _normals[0];
            var point = points[index];
            var vertex = index * perPoint;
            if (thin)
            {
                vertices[vertex] = new GuiDrawVert(point, uv, col);
                vertices[vertex + 1] = new GuiDrawVert(point + (normal * fringe), uv, transparent);
                vertices[vertex + 2] = new GuiDrawVert(point - (normal * fringe), uv, transparent);
                continue;
            }

            vertices[vertex] = new GuiDrawVert(point + (normal * (inner + fringe)), uv, transparent);
            vertices[vertex + 1] = new GuiDrawVert(point + (normal * inner), uv, col);
            vertices[vertex + 2] = new GuiDrawVert(point - (normal * inner), uv, col);
            vertices[vertex + ThickLineVertices - 1] = new GuiDrawVert(point - (normal * (inner + fringe)), uv, transparent);
        }

        var offset = 0;
        for (var index = 0; index < segments; ++index)
        {
            var current = first + (uint)(index * perPoint);
            var next = first + (uint)(((index + 1) % count) * perPoint);
            if (thin)
            {
                WriteQuad(indices[offset..], current, next, next + 1, current + 1);
                WriteQuad(indices[(offset + QuadIndices)..], current + 2, next + 2, next, current);
                offset += ThinLineIndices;
                continue;
            }

            WriteQuad(indices[offset..], current, next, next + 1, current + 1);
            WriteQuad(indices[(offset + QuadIndices)..], current + 1, next + 1, next + 2, current + 2);
            WriteQuad(indices[(offset + (QuadIndices * 2))..], current + 2, next + 2, next + ThickLineVertices - 1, current + ThickLineVertices - 1);
            offset += ThickLineIndices;
        }
    }
}
