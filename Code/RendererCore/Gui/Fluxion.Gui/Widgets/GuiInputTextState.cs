// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The text, cursor, selection and scrolling of the text field that is being edited.</summary>
internal sealed class GuiInputTextState : IDisposable
{
    public uint Id;
    public int Cursor;
    public int Anchor;
    public float ScrollX;
    public float ScrollY;
    public float CursorBlink;
    public bool Edited;
    public bool Multiline;
    public int MaxLength = int.MaxValue;
    public float PreferredX = -1;

    public GuiList<char> Text { get; } = new();

    public GuiList<char> Initial { get; } = new();

    public GuiList<char> Mask { get; } = new();

    public bool HasSelection => Cursor != Anchor;

    public int SelectionMin => int.Min(Cursor, Anchor);

    public int SelectionMax => int.Max(Cursor, Anchor);

    public ReadOnlySpan<char> Span => Text.AsSpan();

    public void Begin(uint id, ReadOnlySpan<char> text, int maxLength, bool multiline)
    {
        Id = id;
        Text.Clear();
        Text.AddRange(text);
        Initial.Clear();
        Initial.AddRange(text);
        (Cursor, Anchor, ScrollX, ScrollY, CursorBlink, Edited, Multiline, MaxLength, PreferredX) = (text.Length, text.Length, 0, 0, 0, false, multiline, maxLength, -1);
    }

    public void SelectAll()
    {
        Anchor = 0;
        Cursor = Text.Count;
    }

    public void ClearSelection() => Anchor = Cursor;

    public void MoveCursor(int position, bool select)
    {
        Cursor = int.Clamp(position, 0, Text.Count);
        if (!select)
            Anchor = Cursor;
        CursorBlink = 0;
        PreferredX = -1;
    }

    public bool DeleteSelection()
    {
        if (!HasSelection)
            return false;
        var start = SelectionMin;
        Text.RemoveAt(start, SelectionMax - start);
        Cursor = Anchor = start;
        Edited = true;
        return true;
    }

    public void Insert(ReadOnlySpan<char> characters)
    {
        DeleteSelection();
        var room = int.Min(characters.Length, MaxLength - Text.Count);
        for (var index = 0; index < room; ++index)
            Text.Insert(Cursor + index, characters[index]);
        Cursor += int.Max(0, room);
        Anchor = Cursor;
        Edited |= room > 0;
        CursorBlink = 0;
    }

    public void DeleteBackward(bool word)
    {
        if (DeleteSelection() || Cursor == 0)
            return;
        var start = word ? FindWordStart(Cursor) : Cursor - 1;
        Text.RemoveAt(start, Cursor - start);
        Cursor = Anchor = start;
        Edited = true;
    }

    public void DeleteForward(bool word)
    {
        if (DeleteSelection() || Cursor >= Text.Count)
            return;
        var end = word ? FindWordEnd(Cursor) : Cursor + 1;
        Text.RemoveAt(Cursor, end - Cursor);
        Anchor = Cursor;
        Edited = true;
    }

    public void Revert()
    {
        Text.Clear();
        Text.AddRange(Initial.AsSpan());
        Cursor = Anchor = Text.Count;
    }

    public int FindWordStart(int position)
    {
        var text = Span;
        while (position > 0 && IsSeparator(text[position - 1]))
            --position;
        while (position > 0 && !IsSeparator(text[position - 1]))
            --position;
        return position;
    }

    public int FindWordEnd(int position)
    {
        var text = Span;
        while (position < text.Length && IsSeparator(text[position]))
            ++position;
        while (position < text.Length && !IsSeparator(text[position]))
            ++position;
        return position;
    }

    public int LineStart(int position)
    {
        var text = Span;
        while (position > 0 && text[position - 1] != '\n')
            --position;
        return position;
    }

    public int LineEnd(int position)
    {
        var text = Span;
        while (position < text.Length && text[position] != '\n')
            ++position;
        return position;
    }

    public int LineIndex(int position)
    {
        var line = 0;
        var text = Span;
        for (var index = 0; index < position && index < text.Length; ++index)
            line += text[index] == '\n' ? 1 : 0;
        return line;
    }

    public void Dispose()
    {
        Text.Dispose();
        Initial.Dispose();
        Mask.Dispose();
    }

    private static bool IsSeparator(char character) => char.IsWhiteSpace(character) || char.IsPunctuation(character) || char.IsSymbol(character);
}
