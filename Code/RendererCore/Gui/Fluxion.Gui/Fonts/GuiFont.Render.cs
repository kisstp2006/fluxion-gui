// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public sealed partial class GuiFont
{
    private const int GlyphIndices = 6;
    private const int GlyphVertices = 4;

    /// <summary>Draws one character with its top left corner at <paramref name="pos"/>.</summary>
    public void RenderChar(GuiDrawList drawList, float size, Vector2 pos, uint col, char character)
    {
        ref readonly var glyph = ref FindGlyph(character);
        if (!glyph.Visible)
            return;
        var scale = size / FontSize;
        pos = new Vector2(float.Floor(pos.X), float.Floor(pos.Y));
        drawList.PrimReserve(GlyphIndices, GlyphVertices, out var indices, out var vertices);
        WriteGlyph(indices, vertices, (uint)(drawList.VtxBuffer.Count - GlyphVertices), glyph, pos, scale, col);
    }

    /// <summary>
    /// Draws text with its top left corner at <paramref name="pos"/>; lines outside <paramref name="clipRect"/> are skipped, and with
    /// <paramref name="cpuFineClip"/> glyphs are cut at its edges, otherwise the clip rectangle of the draw command cuts them.
    /// </summary>
    public void RenderText(GuiDrawList drawList, float size, Vector2 pos, uint col, Vector4 clipRect, ReadOnlySpan<char> text, float wrapWidth = 0, bool cpuFineClip = false)
    {
        var scale = size / FontSize;
        var lineHeight = size;
        var penX = float.Floor(pos.X);
        var penY = float.Floor(pos.Y);
        if (penY > clipRect.W)
            return;
        var startX = penX;
        var maxVisible = CountVisible(text);
        if (maxVisible == 0)
            return;
        var firstVertex = drawList.PrimReserve(maxVisible * GlyphIndices, maxVisible * GlyphVertices, out var indices, out var vertices);
        var written = 0;
        var wrapEnd = wrapWidth > 0 ? CalcWordWrapPosition(scale, text, wrapWidth) : text.Length;
        var index = 0;
        while (index < text.Length)
        {
            if (wrapWidth > 0 && index >= wrapEnd)
            {
                (penX, penY) = (startX, penY + lineHeight);
                index = SkipBlanks(text, index);
                wrapEnd = index + CalcWordWrapPosition(scale, text[index..], wrapWidth);
                if (penY > clipRect.W)
                    break;
                continue;
            }

            var character = text[index++];
            if (character == '\n')
            {
                (penX, penY) = (startX, penY + lineHeight);
                if (wrapWidth > 0)
                    wrapEnd = index + CalcWordWrapPosition(scale, text[index..], wrapWidth);
                if (penY > clipRect.W)
                    break;
                continue;
            }

            if (character == '\r')
                continue;
            ref readonly var glyph = ref FindGlyph(character);
            var advance = (character == '\t' ? FindGlyph(' ').AdvanceX * TabSpaces : glyph.AdvanceX) * scale;
            if (glyph.Visible && character != ' ' && character != '\t' && penY + lineHeight >= clipRect.Y && penX <= clipRect.Z && penX + advance >= clipRect.X)
            {
                var slot = written * GlyphIndices;
                if (WriteGlyph(indices[slot..], vertices[(written * GlyphVertices)..], firstVertex + (uint)(written * GlyphVertices), glyph, new Vector2(penX, penY), scale, col,
                    cpuFineClip ? clipRect : null))
                {
                    ++written;
                }
            }

            penX += advance;
        }

        drawList.PrimUnreserve((maxVisible - written) * GlyphIndices, (maxVisible - written) * GlyphVertices);
    }

    private int CountVisible(ReadOnlySpan<char> text)
    {
        var count = 0;
        foreach (var character in text)
        {
            if (character > ' ' && FindGlyph(character).Visible)
                ++count;
        }

        return count;
    }

    private static bool WriteGlyph(Span<uint> indices, Span<GuiDrawVert> vertices, uint first, in GuiFontGlyph glyph, Vector2 pen, float scale, uint col, Vector4? clip = null)
    {
        var (x0, y0, x1, y1) = (pen.X + (glyph.X0 * scale), pen.Y + (glyph.Y0 * scale), pen.X + (glyph.X1 * scale), pen.Y + (glyph.Y1 * scale));
        var (u0, v0, u1, v1) = (glyph.U0, glyph.V0, glyph.U1, glyph.V1);
        if (clip is { } rect)
        {
            if (x0 >= rect.Z || x1 <= rect.X || y0 >= rect.W || y1 <= rect.Y)
                return false;
            if (x0 < rect.X)
                (u0, x0) = (u0 + ((u1 - u0) * (rect.X - x0) / (x1 - x0)), rect.X);
            if (y0 < rect.Y)
                (v0, y0) = (v0 + ((v1 - v0) * (rect.Y - y0) / (y1 - y0)), rect.Y);
            if (x1 > rect.Z)
                (u1, x1) = (u0 + ((u1 - u0) * (rect.Z - x0) / (x1 - x0)), rect.Z);
            if (y1 > rect.W)
                (v1, y1) = (v0 + ((v1 - v0) * (rect.W - y0) / (y1 - y0)), rect.W);
        }

        vertices[0] = new GuiDrawVert(new Vector2(x0, y0), new Vector2(u0, v0), col);
        vertices[1] = new GuiDrawVert(new Vector2(x1, y0), new Vector2(u1, v0), col);
        vertices[2] = new GuiDrawVert(new Vector2(x1, y1), new Vector2(u1, v1), col);
        vertices[GlyphVertices - 1] = new GuiDrawVert(new Vector2(x0, y1), new Vector2(u0, v1), col);
        GuiDrawList.WriteQuad(indices, first, first + 1, first + 2, first + GlyphVertices - 1);
        return true;
    }
}
