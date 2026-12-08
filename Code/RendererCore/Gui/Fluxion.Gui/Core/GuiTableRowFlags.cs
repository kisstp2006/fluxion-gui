// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.TableNextRow"/>.</summary>
[System.Flags]
public enum GuiTableRowFlags
{
    /// <summary>A plain row.</summary>
    None = 0,

    /// <summary>A header row with the header background.</summary>
    Headers = 1 << 0,
}
