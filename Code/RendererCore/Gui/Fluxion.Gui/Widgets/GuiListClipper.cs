// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Declares only the visible rows of a long list of rows of one height, in a window or a table, like Dear ImGui's list clipper:
/// <code>
/// var clipper = new GuiListClipper();
/// clipper.Begin(rows.Count);
/// while (clipper.Step())
///     for (var row = clipper.DisplayStart; row &lt; clipper.DisplayEnd; ++row)
///         Gui.Text(rows[row]);
/// </code>
/// Without a height it measures the first row. The cursor ends behind the last row, so the scroll bar covers the whole list.
/// </summary>
public struct GuiListClipper
{
    private const int StepMeasure = 0;
    private const int StepRanges = 1;
    private const int StepEnded = 2;
    private const int MaxRanges = 3;

    private int _step;
    private int _displayedEnd;
    private int _forcedStart;
    private int _forcedEnd;
    private int _rangeCount;
    private int _rangeIndex;
    private RowRanges _ranges;

    /// <summary>The first row to declare in this step.</summary>
    public int DisplayStart { get; private set; }

    /// <summary>The row behind the last row to declare in this step.</summary>
    public int DisplayEnd { get; private set; }

    /// <summary>The number of rows.</summary>
    public int ItemsCount { get; private set; }

    /// <summary>The height of a row with the spacing below it, measured when it was not given.</summary>
    public float ItemsHeight { get; private set; }

    /// <summary>Where the first row starts, in pixels of the display.</summary>
    public float StartPosY { get; private set; }

    /// <summary>Starts the list of <paramref name="count"/> rows; a height of 0 or less measures the first row.</summary>
    public void Begin(int count, float itemsHeight = -1)
    {
        (ItemsCount, ItemsHeight, _step, _displayedEnd, DisplayStart, DisplayEnd) = (count, itemsHeight, StepMeasure, 0, 0, 0);
        (_forcedStart, _forcedEnd, _rangeCount, _rangeIndex) = (int.MaxValue, int.MinValue, 0, 0);
        StartPosY = Gui.ListClipperBegin();
    }

    /// <summary>Also declares the row at <paramref name="index"/>, for example the one keyboard navigation moves to.</summary>
    public void IncludeItemByIndex(int index) => IncludeItemsByIndex(index, index + 1);

    /// <summary>Also declares the rows from <paramref name="start"/> to before <paramref name="end"/>.</summary>
    public void IncludeItemsByIndex(int start, int end)
    {
        _forcedStart = int.Min(_forcedStart, start);
        _forcedEnd = int.Max(_forcedEnd, end);
    }

    /// <summary>
    /// Gives the next rows to declare in <see cref="DisplayStart"/> and <see cref="DisplayEnd"/>; false when the list is done. The visible rows, the
    /// rows navigation scores from and the included rows come in separate steps when they are apart.
    /// </summary>
    public bool Step()
    {
        if (_step == StepMeasure)
        {
            _step = StepRanges;
            if (ItemsCount > 0 && ItemsHeight <= 0)
            {
                (DisplayStart, DisplayEnd, _displayedEnd) = (0, 1, 1);
                return true;
            }
        }

        if (_step == StepRanges && _rangeIndex == 0 && _rangeCount == 0)
            CollectRanges();
        while (_step == StepRanges && _rangeIndex < _rangeCount)
        {
            var (start, end) = _ranges[_rangeIndex++];
            start = int.Max(start, _displayedEnd);
            if (start >= end)
                continue;
            Gui.ListClipperSkipItems(_displayedEnd, start);
            Gui.ListClipperSeek(StartPosY + (start * ItemsHeight), ItemsHeight);
            (DisplayStart, DisplayEnd, _displayedEnd) = (start, end, end);
            return true;
        }

        End();
        return false;
    }

    /// <summary>Moves the cursor behind the last row; <see cref="Step"/> calls it when it returns false.</summary>
    public void End()
    {
        if (_step == StepEnded)
            return;
        Gui.ListClipperSkipItems(_displayedEnd, ItemsCount);
        if (ItemsCount > 0 && ItemsHeight > 0)
            Gui.ListClipperSeek(StartPosY + (ItemsCount * ItemsHeight), ItemsHeight);
        (_step, DisplayStart, DisplayEnd) = (StepEnded, ItemsCount, ItemsCount);
    }

    /// <summary>The visible rows, the rows around the place navigation scores from with one more on each side, and the included rows, merged where they overlap.</summary>
    private void CollectRanges()
    {
        if (ItemsHeight <= 0)
            ItemsHeight = Gui.ListClipperMeasure(StartPosY, _displayedEnd);
        if (ItemsCount <= 0 || ItemsHeight <= 0)
            return;
        var (visibleMin, visibleMax, navMin, navMax) = Gui.ListClipperVisibleRange();
        AddRange(RowAt(visibleMin, false), RowAt(visibleMax, true));
        if (!float.IsNaN(navMin))
            AddRange(RowAt(navMin, false) - 1, RowAt(navMax, true) + 1);
        if (_forcedStart < _forcedEnd)
            AddRange(_forcedStart, _forcedEnd);
        for (var index = 1; index < _rangeCount; ++index)
        {
            for (var other = index; other > 0 && _ranges[other].Start < _ranges[other - 1].Start; --other)
                (_ranges[other], _ranges[other - 1]) = (_ranges[other - 1], _ranges[other]);
        }

        var merged = 0;
        for (var index = 1; index < _rangeCount; ++index)
        {
            if (_ranges[index].Start <= _ranges[merged].End)
                _ranges[merged].End = int.Max(_ranges[merged].End, _ranges[index].End);
            else
                _ranges[++merged] = _ranges[index];
        }

        _rangeCount = int.Min(_rangeCount, merged + 1);
    }

    private readonly int RowAt(float y, bool roundUp)
    {
        var row = (y - StartPosY) / ItemsHeight;
        return (int)float.Clamp(roundUp ? float.Ceiling(row) : float.Floor(row), 0, ItemsCount);
    }

    private void AddRange(int start, int end)
    {
        (start, end) = (int.Clamp(start, 0, ItemsCount), int.Clamp(end, 0, ItemsCount));
        if (start < end && _rangeCount < MaxRanges)
            _ranges[_rangeCount++] = new RowRange(start, end);
    }

    private record struct RowRange(int Start, int End);

    [System.Runtime.CompilerServices.InlineArray(MaxRanges)]
    private struct RowRanges
    {
        private RowRange _first;
    }
}
