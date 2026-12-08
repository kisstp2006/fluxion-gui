// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.InvisibleButton"/> and of the button behavior of widgets.</summary>
[System.Flags]
public enum GuiButtonFlags
{
    /// <summary>Reacts to the left mouse button and is pressed when the button is released over it.</summary>
    None = 0,

    /// <summary>Reacts to the left mouse button.</summary>
    MouseButtonLeft = 1 << 0,

    /// <summary>Reacts to the right mouse button.</summary>
    MouseButtonRight = 1 << 1,

    /// <summary>Reacts to the middle mouse button.</summary>
    MouseButtonMiddle = 1 << 2,

    /// <summary>Is pressed when the mouse button goes down over it.</summary>
    PressedOnClick = 1 << 4,

    /// <summary>Is pressed when the mouse button is released over it, also when the click started elsewhere.</summary>
    PressedOnRelease = 1 << 6,

    /// <summary>Is pressed on a double click.</summary>
    PressedOnDoubleClick = 1 << 7,

    /// <summary>Is pressed when the mouse is released over it while another item is held, as in menus.</summary>
    PressedOnDragDropHold = 1 << 8,

    /// <summary>Is pressed again while it is held.</summary>
    Repeat = 1 << 9,

    /// <summary>Items after it may overlap it.</summary>
    AllowOverlap = 1 << 12,

    /// <summary>Does not stay active while it is held.</summary>
    NoHoldingActiveId = 1 << 17,

    /// <summary>Does not focus the window when it is clicked.</summary>
    NoFocusOnClick = 1 << 18,

    /// <summary>Is hovered also while another item is active.</summary>
    AllowWhenBlockedByActiveItem = 1 << 19,

    /// <summary>Cannot be pressed.</summary>
    Disabled = 1 << 20,
}
