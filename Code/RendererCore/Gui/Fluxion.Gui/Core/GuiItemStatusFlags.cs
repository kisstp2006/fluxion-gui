// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What happened to the last item.</summary>
[System.Flags]
internal enum GuiItemStatusFlags
{
    None = 0,
    HoveredRect = 1 << 0,
    Edited = 1 << 2,
    ToggledSelection = 1 << 3,
    ToggledOpen = 1 << 4,
    HasShortcut = 1 << 5,
    Visible = 1 << 8,
}
