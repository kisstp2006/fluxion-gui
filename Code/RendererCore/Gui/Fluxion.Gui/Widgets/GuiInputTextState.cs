// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// The text, cursor, selection and scrolling of the text field that is being edited, and its undo history: every edit replaces a range of the
/// text, and the history keeps what was removed and what was inserted. Typing one word is one step.
/// </summary>
internal sealed class GuiInputTextState : IDisposable
{
    private const int MaxUndoSteps = 128;

    private readonly GuiList<UndoStep> _undoSteps = new();
    private readonly GuiList<char> _undoCharacters = new();
    private int _undoCount;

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

    public GuiList<char> Composed { get; } = new();

    public bool CanUndo => _undoCount > 0;

    public bool CanRedo => _undoCount < _undoSteps.Count;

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
        ClearUndo();
    }

    public void ClearUndo()
    {
        _undoSteps.Clear();
        _undoCharacters.Clear();
        _undoCount = 0;
    }

    /// <summary>Replaces <paramref name="count"/> characters at <paramref name="start"/> with <paramref name="inserted"/>, puts the cursor behind them and remembers the edit.</summary>
    public void Replace(int start, int count, ReadOnlySpan<char> inserted)
    {
        if (count == 0 && inserted.IsEmpty)
            return;
        RecordUndo(start, count, inserted);
        Text.RemoveAt(start, count);
        Text.InsertRange(start, inserted);
        Cursor = Anchor = start + inserted.Length;
        Edited = true;
        CursorBlink = 0;
        PreferredX = -1;
    }

    public bool Undo()
    {
        if (_undoCount == 0)
            return false;
        var step = _undoSteps[--_undoCount];
        Text.RemoveAt(step.Position, step.InsertedLength);
        Text.InsertRange(step.Position, _undoCharacters.AsSpan().Slice(step.RemovedStart, step.RemovedLength));
        (Cursor, Anchor, Edited, CursorBlink, PreferredX) = (step.CursorBefore, step.AnchorBefore, true, 0, -1);
        return true;
    }

    public bool Redo()
    {
        if (_undoCount == _undoSteps.Count)
            return false;
        var step = _undoSteps[_undoCount++];
        Text.RemoveAt(step.Position, step.RemovedLength);
        Text.InsertRange(step.Position, _undoCharacters.AsSpan().Slice(step.RemovedStart + step.RemovedLength, step.InsertedLength));
        Cursor = Anchor = step.Position + step.InsertedLength;
        (Edited, CursorBlink, PreferredX) = (true, 0, -1);
        return true;
    }

    private void RecordUndo(int start, int count, ReadOnlySpan<char> inserted)
    {
        _undoSteps.SetCount(_undoCount);
        _undoCharacters.SetCount(_undoCount > 0 ? _undoSteps.Last().End : 0);
        if (_undoCount > 0 && count == 0 && inserted.Length == 1)
        {
            ref var last = ref _undoSteps.Last();
            var startsWord = char.IsWhiteSpace(inserted[0]) && last.InsertedLength > 0 && !char.IsWhiteSpace(_undoCharacters[last.End - 1]);
            if (last.RemovedLength == 0 && last.Position + last.InsertedLength == start && !startsWord)
            {
                _undoCharacters.Add(inserted[0]);
                last.InsertedLength++;
                return;
            }
        }

        if (_undoSteps.Count == MaxUndoSteps)
            DropOldestUndo();
        var removedStart = _undoCharacters.Count;
        _undoCharacters.AddRange(Text.AsSpan().Slice(start, count));
        _undoCharacters.AddRange(inserted);
        _undoSteps.Add(new UndoStep(start, removedStart, count, inserted.Length, Cursor, Anchor));
        _undoCount = _undoSteps.Count;
    }

    private void DropOldestUndo()
    {
        var dropped = _undoSteps[0].End;
        _undoSteps.RemoveAt(0);
        _undoCharacters.RemoveAt(0, dropped);
        foreach (ref var step in _undoSteps.AsSpan())
            step.RemovedStart -= dropped;
        _undoCount = _undoSteps.Count;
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
        Replace(SelectionMin, SelectionMax - SelectionMin, default);
        return true;
    }

    public void Insert(ReadOnlySpan<char> characters)
    {
        var start = SelectionMin;
        var removed = SelectionMax - start;
        var room = int.Max(0, int.Min(characters.Length, MaxLength - (Text.Count - removed)));
        if (removed > 0 || room > 0)
            Replace(start, removed, characters[..room]);
        CursorBlink = 0;
    }

    public void DeleteBackward(bool word)
    {
        if (DeleteSelection() || Cursor == 0)
            return;
        var start = word ? FindWordStart(Cursor) : Cursor - 1;
        Replace(start, Cursor - start, default);
    }

    public void DeleteForward(bool word)
    {
        if (DeleteSelection() || Cursor >= Text.Count)
            return;
        var end = word ? FindWordEnd(Cursor) : Cursor + 1;
        Replace(Cursor, end - Cursor, default);
    }

    public void Revert()
    {
        Replace(0, Text.Count, Initial.AsSpan());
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
        Composed.Dispose();
        _undoSteps.Dispose();
        _undoCharacters.Dispose();
    }

    /// <summary>One edit: at <see cref="Position"/> the removed characters gave way to the inserted ones; both lie one after the other in the history's characters.</summary>
    private record struct UndoStep(int Position, int RemovedStart, int RemovedLength, int InsertedLength, int CursorBefore, int AnchorBefore)
    {
        public readonly int End => RemovedStart + RemovedLength + InsertedLength;
    }

    private static bool IsSeparator(char character) => char.IsWhiteSpace(character) || char.IsPunctuation(character) || char.IsSymbol(character);
}
