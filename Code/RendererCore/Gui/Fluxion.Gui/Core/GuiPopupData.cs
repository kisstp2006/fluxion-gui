// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>An open popup: its id, its window once it began, where it opened and the window that had the focus before.</summary>
internal struct GuiPopupData
{
    public uint PopupId;
    public GuiWindow? Window;
    public GuiWindow? BackupNavWindow;
    public GuiWindow? SourceWindow;
    public int OpenFrameCount;
    public uint OpenParentId;
    public Vector2 OpenPopupPos;
    public Vector2 OpenMousePos;
}
