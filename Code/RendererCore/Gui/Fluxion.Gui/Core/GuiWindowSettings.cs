// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What the ini settings remember of a window: where it is, its size, whether it is collapsed and where it is docked.</summary>
internal sealed class GuiWindowSettings(string name, uint id)
{
    public string Name { get; } = name;

    public uint Id { get; } = id;

    public Vector2 Pos;
    public Vector2 Size;
    public bool Collapsed;
    public uint DockId;
    public int DockOrder = -1;
    public bool HasWindowData;
}
