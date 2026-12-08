// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// What <see cref="Gui.SetNextItemWidth"/>, <see cref="Gui.SetNextItemOpen"/>, <see cref="Gui.SetNextItemAllowOverlap"/> and
/// <see cref="Gui.SetNextItemShortcut"/> set for the next item.
/// </summary>
internal struct GuiNextItemData
{
    public bool HasWidth;
    public float Width;
    public GuiCond OpenCond;
    public bool OpenVal;
    public bool AllowOverlap;
    public GuiKey Shortcut;
    public GuiItemFlags ItemFlags;
    public long SelectionUserData;
    public GuiInputFlags ShortcutFlags;

    public void Clear() => this = default;
}
