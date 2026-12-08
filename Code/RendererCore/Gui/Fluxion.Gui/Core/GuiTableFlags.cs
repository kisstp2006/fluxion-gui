// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.BeginTable"/>.</summary>
[System.Flags]
public enum GuiTableFlags
{
    /// <summary>A table without borders whose columns share the width.</summary>
    None = 0,

    /// <summary>The columns can be resized by dragging their right borders; a double click fits a column to its content.</summary>
    Resizable = 1 << 0,

    /// <summary>The columns can be moved by dragging their headers, see <see cref="Gui.TableHeadersRow"/>.</summary>
    Reorderable = 1 << 1,

    /// <summary>Columns can be hidden with the menu that right clicking the headers opens.</summary>
    Hideable = 1 << 2,

    /// <summary>Clicking a header sorts by that column, see <see cref="Gui.TableGetSortSpecs"/>.</summary>
    Sortable = 1 << 3,

    /// <summary>The widths, order, visibility and sorting of the columns are not saved in the ini settings.</summary>
    NoSavedSettings = 1 << 4,

    /// <summary>Right clicking the body of the table also opens the menu of the columns.</summary>
    ContextMenuInBody = 1 << 5,

    /// <summary>Alternating row backgrounds.</summary>
    RowBg = 1 << 6,

    /// <summary>Horizontal lines between rows.</summary>
    BordersInnerH = 1 << 7,

    /// <summary>Horizontal lines above and below the table.</summary>
    BordersOuterH = 1 << 8,

    /// <summary>Vertical lines between columns.</summary>
    BordersInnerV = 1 << 9,

    /// <summary>Vertical lines left and right of the table.</summary>
    BordersOuterV = 1 << 10,

    /// <summary>All horizontal lines.</summary>
    BordersH = BordersInnerH | BordersOuterH,

    /// <summary>All vertical lines.</summary>
    BordersV = BordersInnerV | BordersOuterV,

    /// <summary>All inner lines.</summary>
    BordersInner = BordersInnerV | BordersInnerH,

    /// <summary>All outer lines.</summary>
    BordersOuter = BordersOuterV | BordersOuterH,

    /// <summary>All lines.</summary>
    Borders = BordersInner | BordersOuter,

    /// <summary>Columns without a given width are as wide as their content.</summary>
    SizingFixedFit = 1 << 13,

    /// <summary>Columns without a given width share the width of the table.</summary>
    SizingStretchSame = 1 << 15,

    /// <summary>The table scrolls horizontally in a region of the outer size; its columns keep their widths and may be wider than the region.</summary>
    ScrollX = 1 << 24,

    /// <summary>The table scrolls vertically in a region of the outer size; a height of 0 takes the remaining space of the window.</summary>
    ScrollY = 1 << 25,

    /// <summary>Shift and a click on a header add the column to the sorting instead of replacing it.</summary>
    SortMulti = 1 << 26,

    /// <summary>A third click on a header removes the column from the sorting, so the table may be unsorted.</summary>
    SortTristate = 1 << 27,
}
