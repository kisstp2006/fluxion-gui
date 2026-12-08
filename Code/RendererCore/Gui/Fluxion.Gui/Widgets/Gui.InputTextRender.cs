// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float CursorBlinkPeriod = 1.2f;
    private const float CursorBlinkOnFraction = 0.8f;
    private const float ScrollBackFraction = 0.25f;
    private const char PasswordCharacter = '*';

    private static void RenderInputText(GuiContext context, GuiWindow window, GuiRect frame, ReadOnlySpan<char> hint, ReadOnlySpan<char> text, GuiInputTextState state, bool active,
        GuiInputTextFlags flags, bool multiline)
    {
        var style = context.Style;
        var drawList = window.DrawList;
        RenderFrame(frame.Min, frame.Max, GetColorU32(active ? GuiCol.FrameBgActive : GuiCol.FrameBg), true, style.FrameRounding);
        var inner = new GuiRect(frame.Min + style.FramePadding, frame.Max - style.FramePadding);
        var clip = new GuiRect(frame.Min + new Vector2(style.FramePadding.X * Half, 0), frame.Max - new Vector2(style.FramePadding.X * Half, 0));
        clip.ClipWith(window.ClipRect);
        var password = (flags & GuiInputTextFlags.Password) != 0;
        if (password)
            text = MaskText(state, text);
        var scroll = active ? new Vector2(state.ScrollX, state.ScrollY) : Vector2.Zero;
        var origin = inner.Min - scroll;
        var caret = state.Cursor;
        var preedit = active && !password && (flags & GuiInputTextFlags.ReadOnly) == 0 ? context.IO.PreeditText : default;
        if (!preedit.IsEmpty)
        {
            text = ComposePreedit(state, text, preedit);
            caret = state.SelectionMin + context.IO.PreeditCursor;
        }

        drawList.PushClipRect(clip.Min, clip.Max, true);
        if (text.IsEmpty && !hint.IsEmpty && !active)
        {
            drawList.AddText(context.Font, context.FontSize, origin, GetColorU32(GuiCol.TextDisabled), hint);
        }
        else
        {
            if (active && state.HasSelection && preedit.IsEmpty)
                RenderTextSelection(context, drawList, state, text, origin);
            drawList.AddText(context.Font, context.FontSize, origin, GetColorU32(GuiCol.Text), text);
        }

        if (!preedit.IsEmpty)
        {
            var start = origin + GetTextOffset(context, text, state.SelectionMin, multiline);
            var end = origin + GetTextOffset(context, text, state.SelectionMin + preedit.Length, multiline);
            var underlineY = float.Floor(start.Y + context.FontSize) - 1;
            drawList.AddLine(new Vector2(start.X, underlineY), new Vector2(start.Y == end.Y ? end.X : inner.Max.X, underlineY), GetColorU32(GuiCol.Text));
        }

        var cursor = origin + GetTextOffset(context, text, caret, multiline);
        if (active)
            context.PlatformImeData = new GuiPlatformImeData(true, new Vector2(cursor.X - 1, cursor.Y), context.FontSize);
        if (active && (!context.IO.ConfigInputTextCursorBlink || (state.CursorBlink % CursorBlinkPeriod) < CursorBlinkOnFraction))
            drawList.AddLine(new Vector2(cursor.X, cursor.Y - 1), new Vector2(cursor.X, cursor.Y + context.FontSize - 2), GetColorU32(GuiCol.Text));

        drawList.PopClipRect();
    }

    /// <summary>The text with the input method's composition in place of the selection, as it will be once the composition is given.</summary>
    private static ReadOnlySpan<char> ComposePreedit(GuiInputTextState state, ReadOnlySpan<char> text, ReadOnlySpan<char> preedit)
    {
        var composed = state.Composed;
        composed.Clear();
        composed.AddRange(text[..state.SelectionMin]);
        composed.AddRange(preedit);
        composed.AddRange(text[state.SelectionMax..]);
        return composed.AsSpan();
    }

    private static ReadOnlySpan<char> MaskText(GuiInputTextState state, ReadOnlySpan<char> text)
    {
        var mask = state.Mask;
        mask.SetCount(text.Length);
        mask.AsSpan().Fill(PasswordCharacter);
        return mask.AsSpan();
    }

    private static void RenderTextSelection(GuiContext context, GuiDrawList drawList, GuiInputTextState state, ReadOnlySpan<char> text, Vector2 origin)
    {
        var color = GetColorU32(GuiCol.TextSelectedBg);
        var start = state.SelectionMin;
        var end = state.SelectionMax;
        while (start < end)
        {
            var lineEnd = start;
            while (lineEnd < end && text[lineEnd] != '\n')
                ++lineEnd;
            var min = origin + GetTextOffset(context, text, start, true);
            var max = origin + GetTextOffset(context, text, lineEnd, true) + new Vector2(lineEnd < end ? context.FontSize * Half : 0, context.FontSize);
            drawList.AddRectFilled(min, max, color);
            start = lineEnd + 1;
        }
    }

    private static Vector2 GetTextOffset(GuiContext context, ReadOnlySpan<char> text, int position, bool multiline)
    {
        position = int.Clamp(position, 0, text.Length);
        var lineStart = 0;
        var line = 0;
        if (multiline)
        {
            for (var index = 0; index < position; ++index)
            {
                if (text[index] == '\n')
                    (line, lineStart) = (line + 1, index + 1);
            }
        }

        var width = MeasureTextWidth(context, text[lineStart..position]);
        return new Vector2(width, line * context.FontSize);
    }

    private static float MeasureTextWidth(GuiContext context, ReadOnlySpan<char> text)
    {
        var font = context.Font!;
        var scale = context.FontSize / font.FontSize;
        var width = 0.0f;
        foreach (var character in text)
            width += font.GetCharAdvance(character) * scale;
        return width;
    }

    private static int FindTextPosition(GuiContext context, GuiInputTextState state, Vector2 local)
    {
        var text = state.Span;
        var lineStart = 0;
        if (state.Multiline)
        {
            var line = int.Max(0, (int)(local.Y / context.FontSize));
            for (var index = 0; index < text.Length && line > 0; ++index)
            {
                if (text[index] == '\n')
                    (line, lineStart) = (line - 1, index + 1);
            }
        }

        return FindColumn(context, text, lineStart, local.X);
    }

    private static int FindColumn(GuiContext context, ReadOnlySpan<char> text, int lineStart, float targetX)
    {
        var font = context.Font!;
        var scale = context.FontSize / font.FontSize;
        var position = lineStart;
        var width = 0.0f;
        while (position < text.Length && text[position] != '\n')
        {
            var advance = font.GetCharAdvance(text[position]) * scale;
            if (width + (advance * Half) > targetX)
                break;
            width += advance;
            ++position;
        }

        return position;
    }

    private static void MoveCursorVertically(GuiContext context, GuiInputTextState state, int direction, bool select)
    {
        var text = state.Span;
        var lineStart = state.LineStart(state.Cursor);
        var preferredX = state.PreferredX >= 0 ? state.PreferredX : MeasureTextWidth(context, text[lineStart..state.Cursor]);
        int target;
        if (direction < 0)
        {
            target = lineStart == 0 ? 0 : FindColumn(context, text, state.LineStart(lineStart - 1), preferredX);
        }
        else
        {
            var lineEnd = state.LineEnd(state.Cursor);
            target = lineEnd >= text.Length ? text.Length : FindColumn(context, text, lineEnd + 1, preferredX);
        }

        state.MoveCursor(target, select);
        state.PreferredX = preferredX;
    }

    private static void UpdateTextScroll(GuiContext context, GuiInputTextState state, GuiRect inner)
    {
        var offset = GetTextOffset(context, state.Span, state.Cursor, state.Multiline);
        var width = inner.Width;
        if (offset.X < state.ScrollX)
            state.ScrollX = float.Floor(float.Max(0, offset.X - (width * ScrollBackFraction)));
        else if (offset.X - width >= state.ScrollX)
            state.ScrollX = float.Floor(offset.X - width + 1);
        if (!state.Multiline)
        {
            state.ScrollY = 0;
            return;
        }

        if (offset.Y < state.ScrollY)
            state.ScrollY = offset.Y;
        else if (offset.Y + context.FontSize > state.ScrollY + inner.Height)
            state.ScrollY = offset.Y + context.FontSize - inner.Height;
    }
}
