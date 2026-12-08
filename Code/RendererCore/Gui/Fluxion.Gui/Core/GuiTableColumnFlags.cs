// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.TableSetupColumn"/> and the state that <see cref="Gui.TableGetColumnFlags"/> returns.</summary>
[System.Flags]
public enum GuiTableColumnFlags
{
    /// <summary>The sizing of the table decides the width.</summary>
    None = 0,

    /// <summary>The column starts hidden.</summary>
    DefaultHide = 1 << 1,

    /// <summary>The table starts sorted by this column.</summary>
    DefaultSort = 1 << 2,

    /// <summary>The column has the given width, or the width of its content.</summary>
    WidthFixed = 1 << 3,

    /// <summary>The column shares the remaining width with the other stretched columns, weighted by the given width.</summary>
    WidthStretch = 1 << 4,

    /// <summary>The column cannot be resized with the mouse.</summary>
    NoResize = 1 << 5,

    /// <summary>The column cannot be moved, and other columns cannot move past it.</summary>
    NoReorder = 1 << 6,

    /// <summary>The column cannot be hidden.</summary>
    NoHide = 1 << 7,

    /// <summary>The table cannot be sorted by this column.</summary>
    NoSort = 1 << 9,

    /// <summary>The column cannot be sorted in ascending order.</summary>
    NoSortAscending = 1 << 10,

    /// <summary>The column cannot be sorted in descending order.</summary>
    NoSortDescending = 1 << 11,

    /// <summary>The first click sorts the column in ascending order, the default.</summary>
    PreferSortAscending = 1 << 14,

    /// <summary>The first click sorts the column in descending order.</summary>
    PreferSortDescending = 1 << 15,

    /// <summary>The content of the column follows the indent of tree nodes in earlier rows; the default for the first column.</summary>
    IndentEnable = 1 << 16,

    /// <summary>The content of the column ignores the indent of tree nodes; the default for all but the first column.</summary>
    IndentDisable = 1 << 17,

    /// <summary>Returned by <see cref="Gui.TableGetColumnFlags"/> when the column is shown.</summary>
    IsEnabled = 1 << 24,

    /// <summary>Returned when the column is shown and not scrolled out of view.</summary>
    IsVisible = 1 << 25,

    /// <summary>Returned when the table is sorted by the column.</summary>
    IsSorted = 1 << 26,

    /// <summary>Returned when the mouse is over the column.</summary>
    IsHovered = 1 << 27,
}
