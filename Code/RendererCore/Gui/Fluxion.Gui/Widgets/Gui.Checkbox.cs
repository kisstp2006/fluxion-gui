// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float RadioDotPadding = 3;
    private const float CheckMarkPaddingDivisor = 6;
    private const float ProgressDefaultWidthInFonts = -1;
    private const int PercentFactor = 100;

    /// <summary>A checkbox; returns true when it was clicked, which toggles <paramref name="value"/>.</summary>
    public static bool Checkbox(string label, ref bool value)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(label);
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var square = GetFrameHeight();
        var position = window.DC.CursorPos;
        var total = new GuiRect(position, position + new Vector2(square + (labelSize.X > 0 ? style.ItemInnerSpacing.X + labelSize.X : 0), labelSize.Y + (style.FramePadding.Y * 2)));
        ItemSize(total, style.FramePadding.Y);
        if (!ItemAdd(total, id))
            return false;
        var pressed = ButtonBehavior(total, id, out var hovered, out var held);
        if (pressed)
        {
            value = !value;
            MarkItemEdited(id);
        }

        var box = new GuiRect(position, position + new Vector2(square));
        RenderFrame(box.Min, box.Max, GetColorU32(held && hovered ? GuiCol.FrameBgActive : hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg), true, style.FrameRounding);
        if (value)
        {
            var padding = float.Max(1, float.Floor(square / CheckMarkPaddingDivisor));
            RenderCheckMark(window.DrawList, box.Min + new Vector2(padding), GetColorU32(GuiCol.CheckMark), square - (padding * 2));
        }

        if (labelSize.X > 0)
            RenderText(new Vector2(box.Max.X + style.ItemInnerSpacing.X, box.Min.Y + style.FramePadding.Y), text, false);
        return pressed;
    }

    /// <summary>A checkbox for the bits of <paramref name="flags"/> in <paramref name="flagMask"/>.</summary>
    public static bool CheckboxFlags(string label, ref int flags, int flagMask)
    {
        var value = (flags & flagMask) == flagMask;
        var pressed = Checkbox(label, ref value);
        if (pressed)
            flags = value ? flags | flagMask : flags & ~flagMask;
        return pressed;
    }

    /// <summary>A radio button that shows <paramref name="active"/>; returns true when it was clicked.</summary>
    public static bool RadioButton(string label, bool active)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(label);
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var square = GetFrameHeight();
        var position = window.DC.CursorPos;
        var total = new GuiRect(position, position + new Vector2(square + (labelSize.X > 0 ? style.ItemInnerSpacing.X + labelSize.X : 0), labelSize.Y + (style.FramePadding.Y * 2)));
        ItemSize(total, style.FramePadding.Y);
        if (!ItemAdd(total, id))
            return false;
        var center = position + new Vector2(square * Half);
        var radius = (square - 1) * Half;
        var pressed = ButtonBehavior(total, id, out var hovered, out var held);
        if (pressed)
            MarkItemEdited(id);
        window.DrawList.AddCircleFilled(center, radius, GetColorU32(held && hovered ? GuiCol.FrameBgActive : hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg));
        if (active)
            window.DrawList.AddCircleFilled(center, radius - float.Max(1, float.Floor(square / RadioDotPadding / 2)), GetColorU32(GuiCol.CheckMark));
        if (style.FrameBorderSize > 0)
            window.DrawList.AddCircle(center, radius, GetColorU32(GuiCol.Border), 0, style.FrameBorderSize);
        if (labelSize.X > 0)
            RenderText(new Vector2(position.X + square + style.ItemInnerSpacing.X, position.Y + style.FramePadding.Y), text, false);
        return pressed;
    }

    /// <summary>A radio button that sets <paramref name="value"/> to <paramref name="buttonValue"/> when it is clicked.</summary>
    public static bool RadioButton(string label, ref int value, int buttonValue)
    {
        var pressed = RadioButton(label, value == buttonValue);
        if (pressed)
            value = buttonValue;
        return pressed;
    }

    /// <summary>A bar filled to <paramref name="fraction"/>; the overlay text is the percentage unless given. A width of 0 or below fills the line.</summary>
    public static void ProgressBar(float fraction, Vector2 size = default, string? overlay = null)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return;
        var style = context.Style;
        if (size.X == 0)
            size.X = ProgressDefaultWidthInFonts;
        size = CalcItemSize(size, CalcItemWidth(), context.FontSize + (style.FramePadding.Y * 2));
        var rect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + size);
        ItemSize(size, style.FramePadding.Y);
        if (!ItemAdd(rect, 0))
            return;
        fraction = float.Clamp(fraction, 0, 1);
        RenderFrame(rect.Min, rect.Max, GetColorU32(GuiCol.FrameBg), true, style.FrameRounding);
        var inner = rect;
        inner.Expand(-new Vector2(style.FrameBorderSize));
        if (fraction > 0)
        {
            var fill = new Vector2(float.Max(inner.Min.X + (inner.Width * fraction), inner.Min.X + float.Min(style.FrameRounding * 2, inner.Width)), inner.Max.Y);
            window.DrawList.AddRectFilled(inner.Min, fill, GetColorU32(GuiCol.PlotHistogram), style.FrameRounding);
        }

        Span<char> buffer = stackalloc char[FormatBufferSize];
        scoped ReadOnlySpan<char> text = overlay;
        if (overlay is null)
        {
            ((int)float.Round(fraction * PercentFactor)).TryFormat(buffer, out var written, default, System.Globalization.CultureInfo.InvariantCulture);
            buffer[written++] = '%';
            text = buffer[..written];
        }

        var textSize = CalcTextSize(text);
        var fillEnd = inner.Min.X + (inner.Width * fraction);
        var textX = float.Max(float.Min(fillEnd + style.ItemSpacing.X, inner.Max.X - textSize.X - style.ItemInnerSpacing.X), inner.Min.X);
        RenderTextClipped(new Vector2(textX, rect.Min.Y), rect.Max, text, textSize, new Vector2(0, Half), rect);
    }
}
