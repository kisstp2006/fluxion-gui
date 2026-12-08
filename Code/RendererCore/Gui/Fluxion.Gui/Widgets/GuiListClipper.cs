// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Shows only the visible rows of a long list of rows with the same height in the current window, like ImGuiListClipper: call <see cref="Begin"/>,
/// declare the rows from <see cref="DisplayStart"/> to <see cref="DisplayEnd"/>, then <see cref="End"/>, which reserves the space of all rows so that
/// the scroll bar covers the whole list.
/// </summary>
public struct GuiListClipper
{
    private float _startY;
    private float _rowHeight;
    private int _count;

    /// <summary>The first row to declare.</summary>
    public int DisplayStart { get; private set; }

    /// <summary>The row behind the last row to declare.</summary>
    public int DisplayEnd { get; private set; }

    /// <summary>Finds the visible rows of <paramref name="count"/> rows and moves the cursor to the first one; a height of 0 or less uses the height of a text line with spacing.</summary>
    public void Begin(int count, float rowHeight = 0)
    {
        _count = count;
        _rowHeight = rowHeight > 0 ? rowHeight : Gui.GetTextLineHeightWithSpacing();
        _startY = Gui.GetCursorPosY();
        var visibleRows = (int)float.Ceiling(Gui.GetWindowHeight() / _rowHeight) + 1;
        DisplayStart = int.Clamp((int)float.Floor((Gui.GetScrollY() - _startY) / _rowHeight), 0, count);
        DisplayEnd = int.Clamp(DisplayStart + visibleRows, DisplayStart, count);
        Gui.SetCursorPosY(_startY + (DisplayStart * _rowHeight));
    }

    /// <summary>Moves the cursor behind the last row.</summary>
    public readonly void End() => Gui.SetCursorPosY(_startY + (_count * _rowHeight));
}
