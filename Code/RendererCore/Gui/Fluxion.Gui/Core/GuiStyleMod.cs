// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>A style value that <see cref="Gui.PushStyleVar(GuiStyleVar, float)"/> or <see cref="Gui.PushStyleColor(GuiCol, Vector4)"/> replaced, to restore it.</summary>
internal struct GuiStyleMod
{
    public int Index;
    public Vector2 BackupValue;
    public Vector4 BackupColor;
}
