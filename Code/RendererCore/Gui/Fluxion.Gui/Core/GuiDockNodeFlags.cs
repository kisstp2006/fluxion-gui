// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.DockSpace"/> and <see cref="Gui.DockSpaceOverViewport"/>.</summary>
[System.Flags]
public enum GuiDockNodeFlags
{
    /// <summary>A dock space whose nodes can be split, resized and docked into.</summary>
    None = 0,

    /// <summary>The dock space keeps its windows docked but is not drawn, for example while its host window is hidden.</summary>
    KeepAliveOnly = 1 << 0,

    /// <summary>Windows cannot be docked into the central node, only next to it.</summary>
    NoDockingOverCentralNode = 1 << 2,

    /// <summary>The empty central node draws no background and lets the mouse through to what is behind the dock space.</summary>
    PassthruCentralNode = 1 << 3,

    /// <summary>Docking only adds tabs; nodes are not split.</summary>
    NoDockingSplit = 1 << 4,

    /// <summary>The separators between nodes cannot be dragged.</summary>
    NoResize = 1 << 5,

    /// <summary>A node with a single window shows no tab bar.</summary>
    AutoHideTabBar = 1 << 6,

    /// <summary>Tabs cannot be dragged out of the dock space.</summary>
    NoUndocking = 1 << 7,

    /// <summary>For <see cref="Gui.DockBuilderAddNode"/>: the node is the root of a dock space instead of a floating node.</summary>
    DockSpace = 1 << 10,
}
