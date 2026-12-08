// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.IsItemHovered"/> and <see cref="Gui.IsWindowHovered"/>.</summary>
[System.Flags]
public enum GuiHoveredFlags
{
    /// <summary>Only the item or window itself, not while a popup or another item blocks it.</summary>
    None = 0,

    /// <summary>For windows: also when a child window is hovered.</summary>
    ChildWindows = 1 << 0,

    /// <summary>For windows: the root window of the current one.</summary>
    RootWindow = 1 << 1,

    /// <summary>For windows: any window.</summary>
    AnyWindow = 1 << 2,

    /// <summary>Also when a popup blocks the window.</summary>
    AllowWhenBlockedByPopup = 1 << 5,

    /// <summary>Also while another item is active, for example during a drag.</summary>
    AllowWhenBlockedByActiveItem = 1 << 7,

    /// <summary>Also when the item is overlapped by a later item.</summary>
    AllowWhenOverlapped = 1 << 8,

    /// <summary>Also for disabled items.</summary>
    AllowWhenDisabled = 1 << 9,

    /// <summary>Only after the mouse rested on the item for a moment, for tooltips.</summary>
    DelayNormal = 1 << 11,
}
