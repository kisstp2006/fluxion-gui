// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of a window that <see cref="Gui.Begin(string, GuiWindowFlags)"/> creates.</summary>
[System.Flags]
public enum GuiWindowFlags
{
    /// <summary>A movable, resizable and collapsible window with a title bar.</summary>
    None = 0,

    /// <summary>No title bar, so the window cannot be collapsed and shows no close button.</summary>
    NoTitleBar = 1 << 0,

    /// <summary>The resize grip in the bottom right corner is hidden and the window cannot be resized with the mouse.</summary>
    NoResize = 1 << 1,

    /// <summary>The window cannot be moved with the mouse.</summary>
    NoMove = 1 << 2,

    /// <summary>No scrollbars; the window still scrolls with the mouse wheel and with code.</summary>
    NoScrollbar = 1 << 3,

    /// <summary>The mouse wheel does not scroll the window; on child windows it scrolls the parent.</summary>
    NoScrollWithMouse = 1 << 4,

    /// <summary>The window cannot be collapsed by double clicking the title bar and shows no collapse arrow.</summary>
    NoCollapse = 1 << 5,

    /// <summary>The window takes the size of its content every frame.</summary>
    AlwaysAutoResize = 1 << 6,

    /// <summary>No background and no border.</summary>
    NoBackground = 1 << 7,

    /// <summary>The position, size and dock state of the window are not saved in the ini settings.</summary>
    NoSavedSettings = 1 << 8,

    /// <summary>The mouse passes through the window to the windows behind it.</summary>
    NoMouseInputs = 1 << 9,

    /// <summary>The window has a menu bar below the title bar, see <see cref="Gui.BeginMenuBar"/>.</summary>
    MenuBar = 1 << 10,

    /// <summary>Shows a horizontal scrollbar when the content is wider than the window.</summary>
    HorizontalScrollbar = 1 << 11,

    /// <summary>The window does not take the focus when it appears.</summary>
    NoFocusOnAppearing = 1 << 12,

    /// <summary>Focusing the window does not move it in front of the other windows.</summary>
    NoBringToFrontOnFocus = 1 << 13,

    /// <summary>The vertical scrollbar is always shown.</summary>
    AlwaysVerticalScrollbar = 1 << 14,

    /// <summary>The horizontal scrollbar is always shown.</summary>
    AlwaysHorizontalScrollbar = 1 << 15,

    /// <summary>Child windows without border keep the window padding.</summary>
    AlwaysUseWindowPadding = 1 << 16,

    /// <summary>Keyboard and gamepad navigation do not move inside the window.</summary>
    NoNavInputs = 1 << 17,

    /// <summary>Navigation does not give the window the focus, for example with Ctrl+Tab.</summary>
    NoNavFocus = 1 << 18,

    /// <summary>The window cannot be docked, and no windows can be docked into it.</summary>
    NoDocking = 1 << 21,

    /// <summary>No title bar, resize grip, scrollbars and collapsing.</summary>
    NoDecoration = NoTitleBar | NoResize | NoScrollbar | NoCollapse,

    /// <summary>No navigation inside the window and no focus from navigation.</summary>
    NoNav = NoNavInputs | NoNavFocus,

    /// <summary>No mouse input and no focus.</summary>
    NoInputs = NoMouseInputs | NoFocusOnAppearing | NoNav,

    /// <summary>Set by <see cref="Gui.BeginChild(string, Vector2, bool, GuiWindowFlags)"/>.</summary>
    ChildWindow = 1 << 24,

    /// <summary>Set by <see cref="Gui.BeginTooltip"/>.</summary>
    Tooltip = 1 << 25,

    /// <summary>Set by the popup functions.</summary>
    Popup = 1 << 26,

    /// <summary>Set by <see cref="Gui.BeginPopupModal(string, GuiWindowFlags)"/>.</summary>
    Modal = 1 << 27,

    /// <summary>Set by <see cref="Gui.BeginMenu"/> for its popup.</summary>
    ChildMenu = 1 << 28,
}
