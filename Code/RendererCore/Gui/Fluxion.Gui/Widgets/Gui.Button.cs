// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>A button with the label; a size component of 0 fits the label, below 0 aligns to the right edge. Returns true when it was clicked.</summary>
    public static bool Button(string label, Vector2 size = default) => ButtonEx(label, size, GuiButtonFlags.None);

    /// <summary>A button without vertical frame padding, to put into text.</summary>
    public static bool SmallButton(string label)
    {
        var context = Context;
        var padding = context.Style.FramePadding.Y;
        context.Style.FramePadding.Y = 0;
        var pressed = ButtonEx(label, default, GuiButtonFlags.AllowOverlap);
        context.Style.FramePadding.Y = padding;
        return pressed;
    }

    /// <summary>An area that behaves like a button but draws nothing, for custom widgets.</summary>
    public static bool InvisibleButton(string strId, Vector2 size, GuiButtonFlags flags = GuiButtonFlags.None)
    {
        var window = CurrentWindow;
        if (window.SkipItems)
            return false;
        var id = window.GetID(strId);
        size = CalcItemSize(size, 0, 0);
        var rect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + size);
        ItemSize(size);
        if (!ItemAdd(rect, id))
            return false;
        return ButtonBehavior(rect, id, out _, out _, flags);
    }

    /// <summary>A square button with an arrow.</summary>
    public static bool ArrowButton(string strId, GuiDir direction)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var id = window.GetID(strId);
        var size = GetFrameHeight();
        var rect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + new Vector2(size));
        ItemSize(rect.Size, context.Style.FramePadding.Y);
        if (!ItemAdd(rect, id))
            return false;
        var pressed = ButtonBehavior(rect, id, out var hovered, out var held);
        RenderFrame(rect.Min, rect.Max, GetColorU32(held && hovered ? GuiCol.ButtonActive : hovered ? GuiCol.ButtonHovered : GuiCol.Button), true, context.Style.FrameRounding);
        RenderArrow(window.DrawList, rect.Min + new Vector2(float.Max(0, (size - context.FontSize) * Half), float.Max(0, (size - context.FontSize) * Half)), GetColorU32(GuiCol.Text), direction);
        return pressed;
    }

    /// <summary>Shows a texture of the size.</summary>
    public static void Image(GuiTextureId textureId, Vector2 size, Vector2 uv0 = default, Vector2? uv1 = null, Vector4? tint = null, Vector4? border = null)
    {
        var window = CurrentWindow;
        if (window.SkipItems)
            return;
        var rect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + size);
        var borderColor = border is { } borderValue ? GetColorU32(borderValue) : 0;
        if (GuiColor.GetAlpha(borderColor) > 0)
            rect.Max += new Vector2(2);
        ItemSize(rect);
        if (!ItemAdd(rect, 0))
            return;
        var tintColor = tint is { } tintValue ? GetColorU32(tintValue) : GuiColor.White;
        if (GuiColor.GetAlpha(borderColor) > 0)
        {
            window.DrawList.AddRect(rect.Min, rect.Max, borderColor);
            window.DrawList.AddImage(textureId, rect.Min + new Vector2(1), rect.Max - new Vector2(1), uv0, uv1 ?? new Vector2(1), tintColor);
            return;
        }

        window.DrawList.AddImage(textureId, rect.Min, rect.Max, uv0, uv1 ?? new Vector2(1), tintColor);
    }

    /// <summary>A button that shows a texture; returns true when it was clicked.</summary>
    public static bool ImageButton(string strId, GuiTextureId textureId, Vector2 size, Vector2 uv0 = default, Vector2? uv1 = null, Vector4? background = null, Vector4? tint = null)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var id = window.GetID(strId);
        var padding = context.Style.FramePadding;
        var rect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + size + (padding * 2));
        ItemSize(rect);
        if (!ItemAdd(rect, id))
            return false;
        var pressed = ButtonBehavior(rect, id, out var hovered, out var held);
        RenderFrame(rect.Min, rect.Max, GetColorU32(held && hovered ? GuiCol.ButtonActive : hovered ? GuiCol.ButtonHovered : GuiCol.Button), true, float.Min(padding.X, padding.Y));
        if (background is { } backgroundColor)
            window.DrawList.AddRectFilled(rect.Min + padding, rect.Max - padding, GetColorU32(backgroundColor));
        window.DrawList.AddImage(textureId, rect.Min + padding, rect.Max - padding, uv0, uv1 ?? new Vector2(1), tint is { } tintColor ? GetColorU32(tintColor) : GuiColor.White);
        return pressed;
    }

    internal static bool ButtonEx(string label, Vector2 size, GuiButtonFlags flags)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(label);
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var position = window.DC.CursorPos;
        if (window.DC.CurrLineTextBaseOffset > style.FramePadding.Y)
            position.Y += window.DC.CurrLineTextBaseOffset - style.FramePadding.Y;
        size = CalcItemSize(size, labelSize.X + (style.FramePadding.X * 2), labelSize.Y + (style.FramePadding.Y * 2));
        var rect = new GuiRect(position, position + size);
        ItemSize(size, style.FramePadding.Y);
        if (!ItemAdd(rect, id))
            return false;
        var pressed = ButtonBehavior(rect, id, out var hovered, out var held, flags);
        RenderFrame(rect.Min, rect.Max, GetColorU32(held && hovered ? GuiCol.ButtonActive : hovered ? GuiCol.ButtonHovered : GuiCol.Button), true, style.FrameRounding);
        RenderTextClipped(rect.Min + style.FramePadding, rect.Max - style.FramePadding, text, labelSize, style.ButtonTextAlign, rect);
        return pressed;
    }
}
