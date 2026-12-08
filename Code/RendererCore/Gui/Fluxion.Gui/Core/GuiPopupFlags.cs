// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.OpenPopup(string, GuiPopupFlags)"/> and the context popups.</summary>
[System.Flags]
public enum GuiPopupFlags
{
    /// <summary>The left mouse button opens context popups.</summary>
    MouseButtonLeft = 0,

    /// <summary>The right mouse button opens context popups; the default of the context popup functions.</summary>
    MouseButtonRight = 1,

    /// <summary>The middle mouse button opens context popups.</summary>
    MouseButtonMiddle = 2,

    /// <summary>Does not open the popup when a popup is open at the same level already.</summary>
    NoOpenOverExistingPopup = 1 << 5,

    /// <summary>Context window popups do not open over items.</summary>
    NoOpenOverItems = 1 << 6,
}
