// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Where a dragged window would dock when it is dropped: into a node or onto a floating window, as a tab or split off in a direction.</summary>
internal struct GuiDockTarget
{
    public GuiDockNode? Node;
    public GuiWindow? Window;
    public GuiDir Direction;
    public bool Center;
    public bool Outer;
    public GuiRect TargetRect;
    public GuiRect PreviewRect;

    public readonly bool IsValid => (Node is not null || Window is not null) && (Center || Direction != GuiDir.None);

    public void Clear() => this = new GuiDockTarget { Direction = GuiDir.None };
}
