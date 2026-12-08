// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>Shows text as it is.</summary>
    public static void TextUnformatted(ReadOnlySpan<char> text)
    {
        var window = CurrentWindow;
        if (window.SkipItems)
            return;
        var dc = window.DC;
        var position = new Vector2(dc.CursorPos.X, dc.CursorPos.Y + dc.CurrLineTextBaseOffset);
        var wrapWidth = dc.TextWrapPos >= 0 ? CalcWrapWidthForPos(dc.CursorPos, dc.TextWrapPos) : 0;
        var size = CalcTextSize(text, false, wrapWidth > 0 ? wrapWidth : -1);
        var rect = new GuiRect(position, position + size);
        ItemSize(size, 0);
        if (!ItemAdd(rect, 0))
            return;
        RenderTextWrapped(position, text, wrapWidth);
    }

    /// <summary>Shows text.</summary>
    public static void Text(ReadOnlySpan<char> text) => TextUnformatted(text);

    /// <summary>Shows formatted text: <c>Gui.Text($"{value:F2}")</c>.</summary>
    public static void Text(ref GuiTextHandler text) => TextUnformatted(text.Text);

    /// <summary>Shows text in a color.</summary>
    public static void TextColored(Vector4 color, ReadOnlySpan<char> text)
    {
        PushStyleColor(GuiCol.Text, color);
        TextUnformatted(text);
        PopStyleColor();
    }

    /// <summary>Shows formatted text in a color.</summary>
    public static void TextColored(Vector4 color, ref GuiTextHandler text) => TextColored(color, text.Text);

    /// <summary>Shows text in the disabled color.</summary>
    public static void TextDisabled(ReadOnlySpan<char> text) => TextColored(Context.Style.Colors[(int)GuiCol.TextDisabled], text);

    /// <summary>Shows formatted text in the disabled color.</summary>
    public static void TextDisabled(ref GuiTextHandler text) => TextDisabled(text.Text);

    /// <summary>Shows text that wraps at the right edge of the window.</summary>
    public static void TextWrapped(ReadOnlySpan<char> text)
    {
        var push = CurrentWindow.DC.TextWrapPos < 0;
        if (push)
            PushTextWrapPos();
        TextUnformatted(text);
        if (push)
            PopTextWrapPos();
    }

    /// <summary>Shows formatted text that wraps at the right edge of the window.</summary>
    public static void TextWrapped(ref GuiTextHandler text) => TextWrapped(text.Text);

    /// <summary>Shows a value and a label, aligned like the other widgets.</summary>
    public static void LabelText(string label, ReadOnlySpan<char> text)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return;
        var style = context.Style;
        var width = CalcItemWidth();
        context.NextItemData.HasWidth = false;
        var labelText = FindRenderedText(label);
        var labelSize = CalcTextSize(labelText);
        var valueRect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + new Vector2(width, labelSize.Y + (style.FramePadding.Y * 2)));
        var total = new GuiRect(valueRect.Min, valueRect.Max + new Vector2(labelSize.X > 0 ? style.ItemInnerSpacing.X + labelSize.X : 0, 0));
        ItemSize(total, style.FramePadding.Y);
        if (!ItemAdd(total, 0))
            return;
        RenderTextClipped(valueRect.Min + style.FramePadding, valueRect.Max, text, CalcTextSize(text), Vector2.Zero);
        if (labelSize.X > 0)
            RenderText(new Vector2(valueRect.Max.X + style.ItemInnerSpacing.X, valueRect.Min.Y + style.FramePadding.Y), labelText, false);
    }

    /// <summary>Shows a formatted value and a label.</summary>
    public static void LabelText(string label, ref GuiTextHandler text) => LabelText(label, text.Text);

    /// <summary>Shows text after a bullet.</summary>
    public static void BulletText(ReadOnlySpan<char> text)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return;
        var style = context.Style;
        var textSize = CalcTextSize(text);
        var size = new Vector2(context.FontSize + (textSize.X > 0 ? textSize.X + (style.FramePadding.X * 2) : 0), textSize.Y);
        var position = window.DC.CursorPos + new Vector2(0, window.DC.CurrLineTextBaseOffset);
        var rect = new GuiRect(position, position + size);
        ItemSize(size, 0);
        if (!ItemAdd(rect, 0))
            return;
        RenderBullet(window.DrawList, position + new Vector2(style.FramePadding.X + (context.FontSize * Half), context.FontSize * Half), GetColorU32(GuiCol.Text));
        RenderText(position + new Vector2(context.FontSize + (style.FramePadding.X * 2), 0), text, false);
    }

    /// <summary>Shows formatted text after a bullet.</summary>
    public static void BulletText(ref GuiTextHandler text) => BulletText(text.Text);

    /// <summary>Shows a bullet; use <see cref="SameLine"/> to put an item after it.</summary>
    public static void Bullet()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return;
        var style = context.Style;
        var height = float.Max(float.Min(window.DC.CurrLineSize.Y, context.FontSize + (style.FramePadding.Y * 2)), context.FontSize);
        var rect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + new Vector2(context.FontSize, height));
        ItemSize(rect);
        if (!ItemAdd(rect, 0))
        {
            SameLine(0, style.FramePadding.X * 2);
            return;
        }

        RenderBullet(window.DrawList, rect.Min + new Vector2(style.FramePadding.X + (context.FontSize * Half), height * Half), GetColorU32(GuiCol.Text));
        SameLine(0, style.FramePadding.X * 2);
    }
}
