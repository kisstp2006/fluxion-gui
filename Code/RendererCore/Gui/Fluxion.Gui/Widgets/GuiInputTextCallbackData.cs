// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// What a <see cref="GuiInputTextCallback"/> is called for, and the text of the field that is edited: the callback reads it and changes it
/// with <see cref="DeleteChars"/>, <see cref="InsertChars"/> and <see cref="SetText"/>. One instance per context is reused.
/// </summary>
public sealed class GuiInputTextCallbackData
{
    private GuiInputTextState? _state;

    /// <summary>The flag that caused the call: <see cref="GuiInputTextFlags.CallbackCompletion"/>, <see cref="GuiInputTextFlags.CallbackHistory"/> or <see cref="GuiInputTextFlags.CallbackAlways"/>.</summary>
    public GuiInputTextFlags EventFlag { get; private set; }

    /// <summary>The key that was pressed: <see cref="GuiKey.Tab"/>, <see cref="GuiKey.UpArrow"/> or <see cref="GuiKey.DownArrow"/>; <see cref="GuiKey.None"/> for <see cref="GuiInputTextFlags.CallbackAlways"/>.</summary>
    public GuiKey EventKey { get; private set; }

    /// <summary>The flags of the text field.</summary>
    public GuiInputTextFlags Flags { get; private set; }

    /// <summary>The text of the field.</summary>
    public ReadOnlySpan<char> Text => _state is null ? default : _state.Span;

    /// <summary>The position of the cursor in <see cref="Text"/>.</summary>
    public int CursorPos
    {
        get => _state?.Cursor ?? 0;
        set => _state?.MoveCursor(value, false);
    }

    /// <summary>True when part of the text is selected.</summary>
    public bool HasSelection => _state is { HasSelection: true };

    /// <summary>Removes <paramref name="count"/> characters at <paramref name="position"/> and moves the cursor in front of the gap.</summary>
    public void DeleteChars(int position, int count)
    {
        if (_state is not { } state)
            return;
        position = int.Clamp(position, 0, state.Text.Count);
        count = int.Clamp(count, 0, state.Text.Count - position);
        if (count == 0)
            return;
        state.Text.RemoveAt(position, count);
        state.MoveCursor(position, false);
        state.Edited = true;
    }

    /// <summary>Inserts characters at <paramref name="position"/> and moves the cursor behind them; the length limit of the field applies.</summary>
    public void InsertChars(int position, ReadOnlySpan<char> text)
    {
        if (_state is not { } state)
            return;
        state.MoveCursor(position, false);
        state.Insert(text);
    }

    /// <summary>Replaces the whole text and moves the cursor behind it.</summary>
    public void SetText(ReadOnlySpan<char> text)
    {
        if (_state is not { } state)
            return;
        if (state.Span.SequenceEqual(text))
            return;
        DeleteChars(0, state.Text.Count);
        InsertChars(0, text);
        state.Edited = true;
    }

    /// <summary>Selects the whole text.</summary>
    public void SelectAll() => _state?.SelectAll();

    internal void Invoke(GuiInputTextCallback callback, GuiInputTextState state, GuiInputTextFlags eventFlag, GuiKey key, GuiInputTextFlags flags)
    {
        (_state, EventFlag, EventKey, Flags) = (state, eventFlag, key, flags);
        try
        {
            callback(this);
        }
        finally
        {
            _state = null;
        }
    }
}
