// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// How <see cref="Gui.Shortcut"/> and <see cref="Gui.SetNextItemShortcut"/> read a key chord and which window gets it. Only one of the route
/// options is used; without one the focused window gets the chord.
/// </summary>
[System.Flags]
public enum GuiInputFlags
{
    /// <summary>Pressed once, routed to the focused window.</summary>
    None = 0,

    /// <summary>Also true while the chord is held and repeats; the repeats stop when the modifiers change.</summary>
    Repeat = 1 << 0,

    /// <summary>Only the active item that owns the chord gets it.</summary>
    RouteActive = 1 << 10,

    /// <summary>
    /// The default: the focused window gets the chord, then its parent windows; the window nearest to the focus wins and the active item wins over
    /// all of them.
    /// </summary>
    RouteFocused = 1 << 11,

    /// <summary>Any window gets the chord, when no focused window or active item asked for it.</summary>
    RouteGlobal = 1 << 12,

    /// <summary>Always true when the chord is pressed, without routing.</summary>
    RouteAlways = 1 << 13,

    /// <summary>With <see cref="RouteGlobal"/>: wins over the focused windows, not over the active item.</summary>
    RouteOverFocused = 1 << 14,

    /// <summary>With <see cref="RouteGlobal"/>: wins over the focused windows and the active item.</summary>
    RouteOverActive = 1 << 15,

    /// <summary>With <see cref="RouteGlobal"/>: only while a window has the focus, not while the application behind the UI has it.</summary>
    RouteUnlessBgFocused = 1 << 16,

    /// <summary>Routes as the root window of the current window, so a chord asked for in a child window counts as its parent's.</summary>
    RouteFromRootWindow = 1 << 17,

    /// <summary>For <see cref="Gui.SetNextItemShortcut"/>: shows the chord in a tooltip while the mouse is over the item.</summary>
    Tooltip = 1 << 18,
}
