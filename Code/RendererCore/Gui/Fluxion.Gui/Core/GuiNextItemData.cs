// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What <see cref="Gui.SetNextItemWidth"/>, <see cref="Gui.SetNextItemOpen"/> and <see cref="Gui.SetNextItemAllowOverlap"/> set for the next item.</summary>
internal struct GuiNextItemData
{
    public bool HasWidth;
    public float Width;
    public GuiCond OpenCond;
    public bool OpenVal;
    public bool AllowOverlap;

    public void Clear() => this = default;
}
