// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Features of a context that <see cref="GuiIO.ConfigFlags"/> switches on.</summary>
[System.Flags]
public enum GuiConfigFlags
{
    /// <summary>No optional features.</summary>
    None = 0,

    /// <summary>The arrow keys, tab, space and enter move between items and use them.</summary>
    NavEnableKeyboard = 1 << 0,

    /// <summary>The gamepad moves between items and uses them; the platform backend has to set <see cref="GuiBackendFlags.HasGamepad"/>.</summary>
    NavEnableGamepad = 1 << 1,

    /// <summary>The UI ignores the mouse.</summary>
    NoMouse = 1 << 4,

    /// <summary>The platform backend leaves the mouse cursor alone.</summary>
    NoMouseCursorChange = 1 << 5,

    /// <summary>Windows can be docked into each other and into dock spaces by dragging them.</summary>
    DockingEnable = 1 << 6,

    /// <summary>Windows dragged outside the main window get windows of their own from the platform backend.</summary>
    ViewportsEnable = 1 << 10,
}

/// <summary>What the backends can do, which they set in <see cref="GuiIO.BackendFlags"/>.</summary>
[System.Flags]
public enum GuiBackendFlags
{
    /// <summary>Nothing more than the basics.</summary>
    None = 0,

    /// <summary>The platform backend reads a gamepad into the gamepad keys.</summary>
    HasGamepad = 1 << 0,

    /// <summary>The platform backend shows <see cref="Gui.GetMouseCursor"/>.</summary>
    HasMouseCursors = 1 << 1,

    /// <summary>The platform backend moves the mouse when <see cref="GuiIO.WantSetMousePos"/> is set.</summary>
    HasSetMousePos = 1 << 2,

    /// <summary>The platform backend makes windows for viewports.</summary>
    PlatformHasViewports = 1 << 10,

    /// <summary>The platform backend tells which viewport is under the mouse.</summary>
    HasMouseHoveredViewport = 1 << 11,

    /// <summary>The renderer draws into the windows of viewports.</summary>
    RendererHasViewports = 1 << 12,
}
