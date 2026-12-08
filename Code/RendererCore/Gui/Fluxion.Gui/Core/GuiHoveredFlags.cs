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

    /// <summary>For windows: popups do not count as children of the window that opened them.</summary>
    NoPopupHierarchy = 1 << 3,

    /// <summary>For windows: windows docked into the window count as its children.</summary>
    DockHierarchy = 1 << 4,

    /// <summary>Also when a popup blocks the window.</summary>
    AllowWhenBlockedByPopup = 1 << 5,

    /// <summary>Also while another item is active, for example while something is dragged over the item.</summary>
    AllowWhenBlockedByActiveItem = 1 << 7,

    /// <summary>For items: also when another item covers it, which <see cref="Gui.SetNextItemAllowOverlap"/> allows.</summary>
    AllowWhenOverlappedByItem = 1 << 8,

    /// <summary>For items: also when another window covers it.</summary>
    AllowWhenOverlappedByWindow = 1 << 9,

    /// <summary>For items: also while it is disabled.</summary>
    AllowWhenDisabled = 1 << 10,

    /// <summary>For items: only the mouse counts, not keyboard or gamepad navigation.</summary>
    NoNavOverride = 1 << 11,

    /// <summary>For items: also when anything covers it.</summary>
    AllowWhenOverlapped = AllowWhenOverlappedByItem | AllowWhenOverlappedByWindow,

    /// <summary>For items: whether the mouse is in its rectangle, whatever is in the way.</summary>
    RectOnly = AllowWhenBlockedByPopup | AllowWhenBlockedByActiveItem | AllowWhenOverlapped,

    /// <summary>For windows: the root window or any child of it.</summary>
    RootAndChildWindows = RootWindow | ChildWindows,

    /// <summary>For items: hovered as long as a tooltip should wait, which <see cref="GuiStyle.HoverFlagsForTooltipMouse"/> says.</summary>
    ForTooltip = 1 << 12,

    /// <summary>For items: only once the mouse rested on it for <see cref="GuiStyle.HoverStationaryDelay"/>; it stays hovered while the mouse moves on it.</summary>
    Stationary = 1 << 13,

    /// <summary>For items: at once, with no delay.</summary>
    DelayNone = 1 << 14,

    /// <summary>For items: after <see cref="GuiStyle.HoverDelayShort"/>.</summary>
    DelayShort = 1 << 15,

    /// <summary>For items: after <see cref="GuiStyle.HoverDelayNormal"/>.</summary>
    DelayNormal = 1 << 16,

    /// <summary>For items: the delay starts again on each item, instead of tooltips showing at once while the mouse moves between items that have them.</summary>
    NoSharedDelay = 1 << 17,
}
