// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const int DefaultMaxLength = 1024;
    private const int MultilineDefaultLines = 8;

    /// <summary>A single line text field; returns true when the text changed, or with <see cref="GuiInputTextFlags.EnterReturnsTrue"/> when Enter was pressed.</summary>
    public static bool InputText(string label, ref string text, int maxLength = DefaultMaxLength, GuiInputTextFlags flags = GuiInputTextFlags.None) =>
        InputTextString(label, default, ref text, maxLength, default, flags, false);

    /// <summary>A text field that shows <paramref name="hint"/> while it is empty.</summary>
    public static bool InputTextWithHint(string label, string hint, ref string text, int maxLength = DefaultMaxLength, GuiInputTextFlags flags = GuiInputTextFlags.None) =>
        InputTextString(label, hint, ref text, maxLength, default, flags, false);

    /// <summary>
    /// A single line text field that calls <paramref name="callback"/> for the keys that <see cref="GuiInputTextFlags.CallbackCompletion"/> and
    /// <see cref="GuiInputTextFlags.CallbackHistory"/> name, while it is active; the callback may change the text. Pass a cached delegate to avoid allocations.
    /// </summary>
    public static bool InputTextWithHint(string label, string hint, ref string text, GuiInputTextCallback callback, int maxLength = DefaultMaxLength, GuiInputTextFlags flags = GuiInputTextFlags.None) =>
        InputTextString(label, hint, ref text, maxLength, default, flags, false, callback);

    /// <summary>A text field with several lines; Enter starts a new line, Ctrl+Enter ends the editing.</summary>
    public static bool InputTextMultiline(string label, ref string text, Vector2 size = default, int maxLength = DefaultMaxLength, GuiInputTextFlags flags = GuiInputTextFlags.None) =>
        InputTextString(label, default, ref text, maxLength, size, flags, true);

    private static bool InputTextString(string label, ReadOnlySpan<char> hint, ref string text, int maxLength, Vector2 size, GuiInputTextFlags flags, bool multiline, GuiInputTextCallback? callback = null)
    {
        var edited = InputTextCore(label, hint, text, maxLength, size, flags, multiline, out var enter, callback);
        if (edited || (enter && !Context.InputTextState.Span.SequenceEqual(text)))
            text = new string(Context.InputTextState.Span);
        return (flags & GuiInputTextFlags.EnterReturnsTrue) != 0 ? enter : edited;
    }

    internal static bool InputTextCore(string label, ReadOnlySpan<char> hint, ReadOnlySpan<char> current, int maxLength, Vector2 sizeArgument, GuiInputTextFlags flags, bool multiline, out bool enter, GuiInputTextCallback? callback = null)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        enter = false;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var io = context.IO;
        var id = window.GetID(label);
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var height = multiline ? (context.FontSize * MultilineDefaultLines) + (style.FramePadding.Y * 2) : labelSize.Y + (style.FramePadding.Y * 2);
        var size = CalcItemSize(sizeArgument, CalcItemWidth(), height);
        context.NextItemData.HasWidth = false;
        var frame = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + size);
        var total = new GuiRect(frame.Min, frame.Max + new Vector2(labelSize.X > 0 ? style.ItemInnerSpacing.X + labelSize.X : 0, 0));
        ItemSize(total, style.FramePadding.Y);
        if (!ItemAdd(total, id, GuiItemFlags.Inputable))
            return false;
        var hovered = ItemHoverable(frame, id);
        if (hovered)
            context.MouseCursor = GuiMouseCursor.TextInput;
        var state = context.InputTextState;
        var navActivated = context.NavActivateId == id && (context.NavActivateFlags & (GuiActivateFlags.PreferInput | GuiActivateFlags.PreferTweak)) != 0;
        var clicked = hovered && IsMouseClicked(GuiMouseButton.Left);
        var selectedAll = false;
        if ((navActivated || clicked) && (context.ActiveId != id || state.Id != id))
        {
            SetActiveID(id, window);
            FocusWindow(window);
            SetFocusID(id, window);
            if (navActivated)
                context.ActiveIdSource = context.NavInputSource;
            state.Begin(id, current, maxLength, multiline);
            selectedAll = (flags & GuiInputTextFlags.AutoSelectAll) != 0 || navActivated;
            if (selectedAll)
                state.SelectAll();
        }

        var active = context.ActiveId == id && state.Id == id;
        var edited = false;
        if (active)
        {
            KeepAliveID(id);
            context.ActiveIdUsingKeyboard = true;
            context.ActiveIdAllowOverlap = false;
            context.ActiveIdUsingNavDirMask |= NavDirMask(false) | (multiline || (flags & GuiInputTextFlags.CallbackHistory) != 0 ? NavDirMask(true) : 0);
            context.ActiveIdUsingTab |= (flags & (GuiInputTextFlags.AllowTabInput | GuiInputTextFlags.CallbackCompletion)) != 0;
            var inner = new GuiRect(frame.Min + style.FramePadding, frame.Max - style.FramePadding);
            if (IsMouseClicked(GuiMouseButton.Left) && !hovered)
            {
                ClearActiveID();
            }
            else
            {
                HandleTextMouse(context, state, inner, hovered && !selectedAll, clicked && !selectedAll);
                var editedBefore = state.Edited;
                state.Edited = false;
                if (!navActivated || !context.ActiveIdJustActivated)
                    HandleTextKeys(context, state, flags, multiline, ref enter, callback);
                if (callback is not null && (flags & GuiInputTextFlags.CallbackAlways) != 0 && context.ActiveId == id)
                    context.InputTextCallbackData.Invoke(callback, state, GuiInputTextFlags.CallbackAlways, GuiKey.None, flags);
                edited = state.Edited;
                state.Edited |= editedBefore;
                state.CursorBlink += io.DeltaTime;
                UpdateTextScroll(context, state, inner);
            }
        }

        if (edited)
            MarkItemEdited(id);
        RenderInputText(context, window, frame, hint, active && context.ActiveId == id ? state.Span : current, state, active && context.ActiveId == id, flags, multiline);
        if (labelSize.X > 0)
            RenderText(new Vector2(frame.Max.X + style.ItemInnerSpacing.X, frame.Min.Y + style.FramePadding.Y), text, false);
        return edited;
    }

    private static void HandleTextMouse(GuiContext context, GuiInputTextState state, GuiRect inner, bool hovered, bool clicked)
    {
        var io = context.IO;
        var local = io.MousePos - inner.Min + new Vector2(state.ScrollX, state.ScrollY);
        if (hovered && context.MouseDoubleClicked[0])
        {
            var position = FindTextPosition(context, state, local);
            state.Anchor = state.FindWordStart(int.Min(position + 1, state.Text.Count));
            state.Cursor = state.FindWordEnd(position);
            return;
        }

        if (clicked)
        {
            state.MoveCursor(FindTextPosition(context, state, local), io.KeyShift);
            return;
        }

        if (io.MouseDown[0] && context.MouseDownDuration[0] > 0 && io.MouseDelta != Vector2.Zero)
            state.MoveCursor(FindTextPosition(context, state, local), true);
    }

    private static void HandleTextKeys(GuiContext context, GuiInputTextState state, GuiInputTextFlags flags, bool multiline, ref bool enter, GuiInputTextCallback? callback)
    {
        var io = context.IO;
        var readOnly = (flags & GuiInputTextFlags.ReadOnly) != 0;
        var shift = io.KeyShift;
        var word = io.KeyCtrl;
        if (IsKeyPressed(GuiKey.LeftArrow))
            state.MoveCursor(!shift && state.HasSelection ? state.SelectionMin : word ? state.FindWordStart(state.Cursor) : state.Cursor - 1, shift);
        else if (IsKeyPressed(GuiKey.RightArrow))
            state.MoveCursor(!shift && state.HasSelection ? state.SelectionMax : word ? state.FindWordEnd(state.Cursor) : state.Cursor + 1, shift);
        else if (multiline && (IsKeyPressed(GuiKey.UpArrow) || IsKeyPressed(GuiKey.DownArrow)))
            MoveCursorVertically(context, state, IsKeyPressed(GuiKey.UpArrow) ? -1 : 1, shift);
        else if (!multiline && callback is not null && (flags & GuiInputTextFlags.CallbackHistory) != 0 && (IsKeyPressed(GuiKey.UpArrow) || IsKeyPressed(GuiKey.DownArrow)))
            context.InputTextCallbackData.Invoke(callback, state, GuiInputTextFlags.CallbackHistory, IsKeyPressed(GuiKey.UpArrow) ? GuiKey.UpArrow : GuiKey.DownArrow, flags);
        else if (IsKeyPressed(GuiKey.Home))
            state.MoveCursor(word || !multiline ? 0 : state.LineStart(state.Cursor), shift);
        else if (IsKeyPressed(GuiKey.End))
            state.MoveCursor(word || !multiline ? state.Text.Count : state.LineEnd(state.Cursor), shift);
        else if (IsKeyPressed(GuiKey.Delete) && !readOnly)
            state.DeleteForward(word);
        else if (IsKeyPressed(GuiKey.Backspace) && !readOnly)
            state.DeleteBackward(word);
        else if (word && IsKeyPressed(GuiKey.A, false))
            state.SelectAll();
        else if (word && !readOnly && IsKeyPressed(GuiKey.Z) && !shift)
            state.Undo();
        else if (word && !readOnly && (IsKeyPressed(GuiKey.Y) || (IsKeyPressed(GuiKey.Z) && shift)))
            state.Redo();
        else if (word && (IsKeyPressed(GuiKey.C, false) || IsKeyPressed(GuiKey.X, false)) && state.HasSelection && (flags & GuiInputTextFlags.Password) == 0)
            CopySelection(context, state, IsKeyPressed(GuiKey.X, false) && !readOnly);
        else if (word && IsKeyPressed(GuiKey.V, false) && !readOnly)
            InsertFiltered(state, io.GetClipboardText(), flags);
        if (IsKeyPressed(GuiKey.Escape, false) && (flags & GuiInputTextFlags.EscapeClearsAll) != 0 && !readOnly && state.Text.Count > 0)
        {
            state.SelectAll();
            state.DeleteSelection();
            return;
        }

        if (IsKeyPressed(GuiKey.Escape, false))
        {
            if ((flags & GuiInputTextFlags.EscapeClearsAll) == 0 && !readOnly && !state.Initial.AsSpan().SequenceEqual(state.Span))
            {
                state.Revert();
                state.Edited = true;
            }

            ClearActiveID();
            return;
        }

        var enterKey = IsKeyPressed(GuiKey.Enter) || IsKeyPressed(GuiKey.KeypadEnter);
        if (enterKey && (!multiline || word))
        {
            enter = true;
            ClearActiveID();
            return;
        }

        if (enterKey && !readOnly)
            InsertFiltered(state, "\n", flags);
        if (IsKeyPressed(GuiKey.Tab) && callback is not null && (flags & GuiInputTextFlags.CallbackCompletion) != 0)
        {
            context.InputTextCallbackData.Invoke(callback, state, GuiInputTextFlags.CallbackCompletion, GuiKey.Tab, flags);
            return;
        }

        if (IsKeyPressed(GuiKey.Tab) && (flags & GuiInputTextFlags.AllowTabInput) == 0)
            return;

        if (IsKeyPressed(GuiKey.Tab) && !readOnly)
            InsertFiltered(state, "\t", flags);
        if (!readOnly && !word && !io.InputQueueCharacters.IsEmpty)
            InsertFiltered(state, io.InputQueueCharacters.AsSpan(), flags);
    }

    private static void CopySelection(GuiContext context, GuiInputTextState state, bool cut)
    {
        context.IO.SetClipboardText(new string(state.Span[state.SelectionMin..state.SelectionMax]));
        if (cut)
            state.DeleteSelection();
    }

    private static void InsertFiltered(GuiInputTextState state, ReadOnlySpan<char> characters, GuiInputTextFlags flags)
    {
        Span<char> filtered = stackalloc char[FormatBufferSize];
        while (!characters.IsEmpty)
        {
            var count = 0;
            var consumed = 0;
            for (; consumed < characters.Length && count < filtered.Length; ++consumed)
            {
                if (FilterCharacter(characters[consumed], flags, state.Multiline) is { } accepted)
                    filtered[count++] = accepted;
            }

            if (count > 0)
                state.Insert(filtered[..count]);
            characters = characters[consumed..];
        }
    }

    private static char? FilterCharacter(char character, GuiInputTextFlags flags, bool multiline)
    {
        if (character == '\n' && !multiline)
            return null;
        if (character < ' ' && character != '\n' && character != '\t')
            return null;
        if ((flags & GuiInputTextFlags.CharsNoBlank) != 0 && (character == ' ' || character == '\t'))
            return null;
        if ((flags & (GuiInputTextFlags.CharsDecimal | GuiInputTextFlags.CharsScientific)) != 0
            && !(char.IsAsciiDigit(character) || character is '.' or '-' or '+' or '*' or '/' || ((flags & GuiInputTextFlags.CharsScientific) != 0 && character is 'e' or 'E')))
        {
            return null;
        }

        if ((flags & GuiInputTextFlags.CharsHexadecimal) != 0 && !char.IsAsciiHexDigit(character))
            return null;
        return (flags & GuiInputTextFlags.CharsUppercase) != 0 ? char.ToUpperInvariant(character) : character;
    }
}
