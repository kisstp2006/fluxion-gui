// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The layout state that <see cref="Gui.BeginGroup"/> saves and <see cref="Gui.EndGroup"/> restores.</summary>
internal struct GuiGroupData
{
    public GuiWindow Window;
    public Vector2 BackupCursorPos;
    public Vector2 BackupCursorMaxPos;
    public float BackupIndent;
    public float BackupGroupOffset;
    public Vector2 BackupCurrLineSize;
    public float BackupCurrLineTextBaseOffset;
    public uint BackupActiveIdIsAlive;
    public bool BackupActiveIdPreviousFrameIsAlive;
    public bool BackupIsSameLine;
    public bool EmitItem;
}
