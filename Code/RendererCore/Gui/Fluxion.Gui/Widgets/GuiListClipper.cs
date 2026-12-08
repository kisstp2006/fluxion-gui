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
    private const int StepVisible = 1;
    private const int StepDone = 2;
    private const int StepEnded = 3;

    private int _step;
    private int _displayedEnd;
    private int _forcedStart;
    private int _forcedEnd;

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
        (_forcedStart, _forcedEnd) = (int.MaxValue, int.MinValue);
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

    /// <summary>Gives the next rows to declare in <see cref="DisplayStart"/> and <see cref="DisplayEnd"/>; false when the list is done.</summary>
    public bool Step()
    {
        if (_step == StepMeasure)
        {
            _step = StepVisible;
            if (ItemsCount > 0 && ItemsHeight <= 0)
            {
                (DisplayStart, DisplayEnd, _displayedEnd) = (0, 1, 1);
                return true;
            }
        }

        if (_step == StepVisible)
        {
            _step = StepDone;
            if (ItemsHeight <= 0)
                ItemsHeight = Gui.ListClipperMeasure(StartPosY, _displayedEnd);
            if (ItemsCount > 0 && ItemsHeight > 0)
            {
                var (visibleMin, visibleMax) = Gui.ListClipperVisibleRange();
                var first = int.Clamp((int)float.Floor((visibleMin - StartPosY) / ItemsHeight), 0, ItemsCount);
                var last = int.Clamp((int)float.Ceiling((visibleMax - StartPosY) / ItemsHeight), first, ItemsCount);
                if (_forcedStart < _forcedEnd)
                    (first, last) = (int.Clamp(int.Min(first, _forcedStart), 0, ItemsCount), int.Clamp(int.Max(last, _forcedEnd), 0, ItemsCount));
                first = int.Max(first, _displayedEnd);
                if (first < last)
                {
                    Gui.ListClipperSeek(StartPosY + (first * ItemsHeight), ItemsHeight);
                    (DisplayStart, DisplayEnd, _displayedEnd) = (first, last, last);
                    return true;
                }
            }
        }

        End();
        return false;
    }

    /// <summary>Moves the cursor behind the last row; <see cref="Step"/> calls it when it returns false.</summary>
    public void End()
    {
        if (_step == StepEnded)
            return;
        if (ItemsCount > 0 && ItemsHeight > 0)
            Gui.ListClipperSeek(StartPosY + (ItemsCount * ItemsHeight), ItemsHeight);
        (_step, DisplayStart, DisplayEnd) = (StepEnded, ItemsCount, ItemsCount);
    }
}
