// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.Selectable(System.ReadOnlySpan{char}, bool, GuiSelectableFlags, Vector2)"/>.</summary>
[System.Flags]
public enum GuiSelectableFlags
{
    /// <summary>A selectable that closes the popup it is in when it is clicked.</summary>
    None = 0,

    /// <summary>Clicking does not close the popup.</summary>
    DontClosePopups = 1 << 0,

    /// <summary>The item reaches over all columns of a table.</summary>
    SpanAllColumns = 1 << 1,

    /// <summary>Also reports double clicks.</summary>
    AllowDoubleClick = 1 << 2,

    /// <summary>Cannot be selected and shows disabled text.</summary>
    Disabled = 1 << 3,

    /// <summary>Items after it may overlap it.</summary>
    AllowOverlap = 1 << 4,

    /// <summary>Reaches to the right edge of the content region; set by menus.</summary>
    SpanAvailWidth = 1 << 20,

    /// <summary>Is pressed when the mouse button goes down; set by menus.</summary>
    SelectOnClick = 1 << 21,

    /// <summary>Is pressed when the mouse button is released over it, also after a drag from elsewhere; set by menu items.</summary>
    SelectOnRelease = 1 << 22,

    /// <summary>Does not stay active while it is held; set by menus.</summary>
    NoHoldingActiveId = 1 << 23,
}
