// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public sealed partial class GuiDrawList
{
    private const float MinRounding = 0.5f;

    /// <summary>Adds a line.</summary>
    public void AddLine(Vector2 p1, Vector2 p2, uint col, float thickness = 1)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        PathLineTo(p1 + new Vector2(PixelCenter));
        PathLineTo(p2 + new Vector2(PixelCenter));
        PathStroke(col, GuiDrawFlags.None, thickness);
    }

    /// <summary>Adds the outline of a rectangle; the line lies inside the rectangle.</summary>
    public void AddRect(Vector2 min, Vector2 max, uint col, float rounding = 0, GuiDrawFlags flags = GuiDrawFlags.None, float thickness = 1)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        var inset = new Vector2(PixelCenter);
        PathRect(min + inset, max - inset, rounding, flags);
        PathStroke(col, GuiDrawFlags.Closed, thickness);
    }

    /// <summary>Adds a filled rectangle, with rounded corners when <paramref name="rounding"/> is set.</summary>
    public void AddRectFilled(Vector2 min, Vector2 max, uint col, float rounding = 0, GuiDrawFlags flags = GuiDrawFlags.None)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        if (rounding < MinRounding || (flags & GuiDrawFlags.RoundCornersNone) != 0)
        {
            PrimRect(min, max, col);
            return;
        }

        PathRect(min, max, rounding, flags);
        PathFillConvex(col);
    }

    /// <summary>Adds a filled rectangle with a color per corner.</summary>
    public void AddRectFilledMultiColor(Vector2 min, Vector2 max, uint colUpperLeft, uint colUpperRight, uint colBottomRight, uint colBottomLeft)
    {
        if (((colUpperLeft | colUpperRight | colBottomRight | colBottomLeft) & GuiColor.AlphaMask) == 0)
            return;
        var uv = _data.TexUvWhitePixel;
        var first = PrimReserve(QuadIndices, QuadVertices, out var indices, out var vertices);
        vertices[0] = new GuiDrawVert(min, uv, colUpperLeft);
        vertices[1] = new GuiDrawVert(new Vector2(max.X, min.Y), uv, colUpperRight);
        vertices[2] = new GuiDrawVert(max, uv, colBottomRight);
        vertices[QuadVertices - 1] = new GuiDrawVert(new Vector2(min.X, max.Y), uv, colBottomLeft);
        WriteQuad(indices, first, first + 1, first + 2, first + QuadVertices - 1);
    }

    /// <summary>Adds the outline of a quad.</summary>
    public void AddQuad(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, uint col, float thickness = 1)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        PathLineTo(p1);
        PathLineTo(p2);
        PathLineTo(p3);
        PathLineTo(p4);
        PathStroke(col, GuiDrawFlags.Closed, thickness);
    }

    /// <summary>Adds a filled convex quad.</summary>
    public void AddQuadFilled(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, uint col)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        PathLineTo(p1);
        PathLineTo(p2);
        PathLineTo(p3);
        PathLineTo(p4);
        PathFillConvex(col);
    }

    /// <summary>Adds the outline of a triangle.</summary>
    public void AddTriangle(Vector2 p1, Vector2 p2, Vector2 p3, uint col, float thickness = 1)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        PathLineTo(p1);
        PathLineTo(p2);
        PathLineTo(p3);
        PathStroke(col, GuiDrawFlags.Closed, thickness);
    }

    /// <summary>Adds a filled triangle.</summary>
    public void AddTriangleFilled(Vector2 p1, Vector2 p2, Vector2 p3, uint col)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        PathLineTo(p1);
        PathLineTo(p2);
        PathLineTo(p3);
        PathFillConvex(col);
    }

    /// <summary>Adds the outline of a circle; <paramref name="segments"/> 0 picks the number of segments from the radius.</summary>
    public void AddCircle(Vector2 center, float radius, uint col, int segments = 0, float thickness = 1)
    {
        if (GuiColor.GetAlpha(col) == 0 || radius < MinRounding)
            return;
        AddCirclePath(center, radius - PixelCenter, segments);
        PathStroke(col, GuiDrawFlags.Closed, thickness);
    }

    /// <summary>Adds a filled circle; <paramref name="segments"/> 0 picks the number of segments from the radius.</summary>
    public void AddCircleFilled(Vector2 center, float radius, uint col, int segments = 0)
    {
        if (GuiColor.GetAlpha(col) == 0 || radius < MinRounding)
            return;
        AddCirclePath(center, radius, segments);
        PathFillConvex(col);
    }

    /// <summary>Adds the outline of a regular polygon.</summary>
    public void AddNgon(Vector2 center, float radius, uint col, int segments, float thickness = 1) => AddCircle(center, radius, col, int.Max(segments, QuadVertices - 1), thickness);

    /// <summary>Adds a filled regular polygon.</summary>
    public void AddNgonFilled(Vector2 center, float radius, uint col, int segments) => AddCircleFilled(center, radius, col, int.Max(segments, QuadVertices - 1));

    /// <summary>Adds a cubic Bezier curve.</summary>
    public void AddBezierCubic(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, uint col, float thickness, int segments = 0)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        PathLineTo(p1);
        PathBezierCubicCurveTo(p2, p3, p4, segments);
        PathStroke(col, GuiDrawFlags.None, thickness);
    }

    /// <summary>Adds text with the font of the context.</summary>
    public void AddText(Vector2 pos, uint col, ReadOnlySpan<char> text) => AddText(null, 0, pos, col, text);

    /// <summary>
    /// Adds text with a font and size; 0 uses the font and size of the context. Text wraps at <paramref name="wrapWidth"/> when it is above
    /// 0, and glyphs outside <paramref name="cpuFineClipRect"/> are cut on the CPU.
    /// </summary>
    public void AddText(GuiFont? font, float fontSize, Vector2 pos, uint col, ReadOnlySpan<char> text, float wrapWidth = 0, Vector4? cpuFineClipRect = null)
    {
        if (GuiColor.GetAlpha(col) == 0 || text.IsEmpty)
            return;
        font ??= _data.Font;
        if (font is null)
            return;
        if (fontSize <= 0)
            fontSize = _data.FontSize;
        var clip = _currentClipRect;
        if (cpuFineClipRect is { } fine)
            clip = new Vector4(float.Max(clip.X, fine.X), float.Max(clip.Y, fine.Y), float.Min(clip.Z, fine.Z), float.Min(clip.W, fine.W));
        font.RenderText(this, fontSize, pos, col, clip, text, wrapWidth, cpuFineClipRect.HasValue);
    }

    /// <summary>Adds a textured rectangle.</summary>
    public void AddImage(GuiTextureId textureId, Vector2 min, Vector2 max, Vector2 uvMin, Vector2 uvMax, uint col = GuiColor.White)
    {
        if (GuiColor.GetAlpha(col) == 0)
            return;
        var push = textureId != _currentTextureId;
        if (push)
            PushTextureId(textureId);
        PrimRectUV(min, max, uvMin, uvMax, col);
        if (push)
            PopTextureId();
    }

    /// <summary>Adds a textured rectangle that shows the whole texture.</summary>
    public void AddImage(GuiTextureId textureId, Vector2 min, Vector2 max) => AddImage(textureId, min, max, Vector2.Zero, new Vector2(1));

    private void AddCirclePath(Vector2 center, float radius, int segments)
    {
        if (segments <= 0)
        {
            var step = int.Max(1, GuiDrawListSharedData.ArcFastSampleCount / _data.GetCircleSegmentCount(radius));
            PathArcToFast(center, radius, 0, GuiDrawListSharedData.ArcFastSampleCount - step, step);
            return;
        }

        PathArcTo(center, radius, 0, float.Tau * (segments - 1) / segments, segments - 1);
    }
}
