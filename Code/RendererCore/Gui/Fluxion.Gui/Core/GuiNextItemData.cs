// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What <see cref="Gui.SetNextItemWidth"/> and <see cref="Gui.SetNextItemOpen"/> set for the next item.</summary>
internal struct GuiNextItemData
{
    public bool HasWidth;
    public float Width;
    public GuiCond OpenCond;
    public bool OpenVal;

    public void Clear() => this = default;
}
