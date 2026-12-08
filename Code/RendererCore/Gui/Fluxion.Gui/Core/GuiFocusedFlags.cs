// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.IsWindowFocused"/>.</summary>
[System.Flags]
public enum GuiFocusedFlags
{
    /// <summary>Only the current window.</summary>
    None = 0,

    /// <summary>Also when a child window of the current one is focused.</summary>
    ChildWindows = 1 << 0,

    /// <summary>The root window of the current one.</summary>
    RootWindow = 1 << 1,

    /// <summary>Any window.</summary>
    AnyWindow = 1 << 2,
}
