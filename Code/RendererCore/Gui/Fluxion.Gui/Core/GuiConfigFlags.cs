// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Features of a context that <see cref="GuiIO.ConfigFlags"/> switches on.</summary>
[System.Flags]
public enum GuiConfigFlags
{
    /// <summary>No optional features.</summary>
    None = 0,

    /// <summary>Windows can be docked into each other and into dock spaces by dragging them.</summary>
    DockingEnable = 1 << 6,
}
