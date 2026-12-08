// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float ArrowScale = 0.35f;
    private const float ArrowHeightRatio = 0.75f;
    private const float BulletScale = 0.2f;
    private const float CheckThicknessDivisor = 5;
    private const float CheckFirstStroke = 3;
    private const float CheckSecondStroke = 2;
    private const float CheckBottomInset = 0.25f;
    private const float AlmostOne = 0.99999f;

    /// <summary>The size of the text with the current font; with <paramref name="hideTextAfterDoubleHash"/> the part after "##" is ignored, and above 0 <paramref name="wrapWidth"/> wraps it.</summary>
    public static Vector2 CalcTextSize(ReadOnlySpan<char> text, bool hideTextAfterDoubleHash = false, float wrapWidth = -1)
    {
        var context = Context;
        if (hideTextAfterDoubleHash)
            text = FindRenderedText(text);
        if (text.IsEmpty || context.Font is not { } font)
            return new Vector2(0, context.FontSize);
        var size = font.CalcTextSizeA(context.FontSize, float.MaxValue, wrapWidth, text, out _);
        return new Vector2(float.Floor(size.X + AlmostOne), size.Y);
    }

    internal static void RenderText(Vector2 pos, ReadOnlySpan<char> text, bool hideTextAfterHash = true)
    {
        var context = Context;
        if (hideTextAfterHash)
            text = FindRenderedText(text);
        if (!text.IsEmpty)
            context.CurrentWindow!.DrawList.AddText(context.Font, context.FontSize, pos, GetColorU32(GuiCol.Text), text);
    }

    internal static void RenderTextWrapped(Vector2 pos, ReadOnlySpan<char> text, float wrapWidth)
    {
        var context = Context;
        if (!text.IsEmpty)
            context.CurrentWindow!.DrawList.AddText(context.Font, context.FontSize, pos, GetColorU32(GuiCol.Text), text, wrapWidth);
    }

    internal static void RenderTextClipped(Vector2 min, Vector2 max, ReadOnlySpan<char> text, Vector2 textSize, Vector2 align, GuiRect? clip = null)
    {
        if (text.IsEmpty)
            return;
        var context = Context;
        var position = min;
        var available = max - min;
        if (align.X > 0)
            position.X = float.Max(position.X, position.X + ((available.X - textSize.X) * align.X));
        if (align.Y > 0)
            position.Y = float.Max(position.Y, position.Y + ((available.Y - textSize.Y) * align.Y));
        var clipRect = clip ?? new GuiRect(min, max);
        var needClip = position.X + textSize.X > clipRect.Max.X || position.Y + textSize.Y > clipRect.Max.Y || position.X < clipRect.Min.X || position.Y < clipRect.Min.Y;
        var drawList = context.CurrentWindow!.DrawList;
        drawList.AddText(context.Font, context.FontSize, position, GetColorU32(GuiCol.Text), text, 0, needClip ? clipRect.ToVec4() : null);
    }

    internal static void RenderFrame(Vector2 min, Vector2 max, uint color, bool border = true, float rounding = 0)
    {
        var context = Context;
        var drawList = context.CurrentWindow!.DrawList;
        drawList.AddRectFilled(min, max, color, rounding);
        var borderSize = context.Style.FrameBorderSize;
        if (border && borderSize > 0)
            drawList.AddRect(min, max, GetColorU32(GuiCol.Border), rounding, GuiDrawFlags.None, borderSize);
    }

    internal static void RenderArrow(GuiDrawList drawList, Vector2 pos, uint color, GuiDir direction, float scale = 1)
    {
        var size = Context.FontSize;
        var radius = size * ArrowScale * scale;
        var center = pos + new Vector2(size * Half, size * Half * scale);
        Vector2 tip, baseStart, baseEnd;
        switch (direction)
        {
            case GuiDir.Up:
            case GuiDir.Down:
                var sign = direction == GuiDir.Up ? -radius : radius;
                (tip, baseStart, baseEnd) = (new Vector2(0, ArrowHeightRatio * sign), new Vector2(-ArrowHeightRatio * radius, -ArrowHeightRatio * sign), new Vector2(ArrowHeightRatio * radius, -ArrowHeightRatio * sign));
                break;
            default:
                var horizontal = direction == GuiDir.Left ? -radius : radius;
                (tip, baseStart, baseEnd) = (new Vector2(ArrowHeightRatio * horizontal, 0), new Vector2(-ArrowHeightRatio * horizontal, ArrowHeightRatio * radius), new Vector2(-ArrowHeightRatio * horizontal, -ArrowHeightRatio * radius));
                break;
        }

        drawList.AddTriangleFilled(center + tip, center + baseStart, center + baseEnd, color);
    }

    internal static void RenderBullet(GuiDrawList drawList, Vector2 center, uint color) => drawList.AddCircleFilled(center, Context.FontSize * BulletScale, color);

    internal static void RenderCheckMark(GuiDrawList drawList, Vector2 pos, uint color, float size)
    {
        var thickness = float.Max(size / CheckThicknessDivisor, 1);
        size -= thickness * Half;
        pos += new Vector2(thickness * CheckBottomInset);
        var third = size / CheckFirstStroke;
        var bottomX = pos.X + third;
        var bottomY = pos.Y + size - (third * Half);
        drawList.PathLineTo(new Vector2(bottomX - third, bottomY - third));
        drawList.PathLineTo(new Vector2(bottomX, bottomY));
        drawList.PathLineTo(new Vector2(bottomX + (third * CheckSecondStroke), bottomY - (third * CheckSecondStroke)));
        drawList.PathStroke(color, GuiDrawFlags.None, thickness);
    }
}
