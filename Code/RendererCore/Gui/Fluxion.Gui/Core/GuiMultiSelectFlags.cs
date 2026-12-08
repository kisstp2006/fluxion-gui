// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What <see cref="Gui.BeginMultiSelect"/> lets the user do with the selection of a list.</summary>
[System.Flags]
public enum GuiMultiSelectFlags
{
    /// <summary>Click, Ctrl+click and Shift+click, the arrows with Ctrl and Shift, and Ctrl+A.</summary>
    None = 0,

    /// <summary>At most one item is selected; the same code can then serve single and multiple selection.</summary>
    SingleSelect = 1 << 0,

    /// <summary>No Ctrl+A to select all.</summary>
    NoSelectAll = 1 << 1,

    /// <summary>No Shift to select a range, for a selection without order; with box-select every request then holds a single item.</summary>
    NoRangeSelect = 1 << 2,

    /// <summary>Moving with the arrows does not select, for example in a list of check boxes.</summary>
    NoAutoSelect = 1 << 3,

    /// <summary>Moving or selecting does not clear the rest of the selection; usually together with <see cref="NoAutoSelect"/>.</summary>
    NoAutoClear = 1 << 4,

    /// <summary>Clicking an item that is selected does not clear the rest of the selection.</summary>
    NoAutoClearOnReselect = 1 << 5,

    /// <summary>Dragging from an empty place or an unselected item selects the items in a box, for rows of the same width and position.</summary>
    BoxSelect1d = 1 << 6,

    /// <summary>Box-select for items of any width and position, as in a grid; slower, as clipped items still take part while the box moves sideways.</summary>
    BoxSelect2d = 1 << 7,

    /// <summary>Box-select does not scroll the window when the mouse reaches its edge.</summary>
    BoxSelectNoScroll = 1 << 8,

    /// <summary>Escape clears the selection while the list has the focus.</summary>
    ClearOnEscape = 1 << 9,

    /// <summary>A click on an empty place of the list clears the selection.</summary>
    ClearOnClickVoid = 1 << 10,

    /// <summary>Box-select and <see cref="ClearOnClickVoid"/> use the whole window, the default; for one list per window.</summary>
    ScopeWindow = 1 << 11,

    /// <summary>Box-select and <see cref="ClearOnClickVoid"/> use the rectangle of the items between Begin and End, for several lists in one window.</summary>
    ScopeRect = 1 << 12,

    /// <summary>A click on an unselected item selects it when the button goes down, the default.</summary>
    SelectOnClick = 1 << 13,

    /// <summary>A click on an unselected item selects it when the button is released, so that it can be dragged without changing the selection.</summary>
    SelectOnClickRelease = 1 << 14,
}
