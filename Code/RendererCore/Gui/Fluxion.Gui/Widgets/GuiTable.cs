// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The state of a table between <see cref="Gui.BeginTable"/> and <see cref="Gui.EndTable"/>.</summary>
internal sealed class GuiTable
{
    public const int MaxColumns = 64;

    public readonly float[] ColumnWidths = new float[MaxColumns];
    public readonly float[] ColumnMinX = new float[MaxColumns];
    public readonly float[] ColumnMaxX = new float[MaxColumns];
    public readonly float[] ColumnContentWidths = new float[MaxColumns];
    public readonly float[] ColumnInitWidths = new float[MaxColumns];
    public readonly GuiTableColumnFlags[] ColumnFlags = new GuiTableColumnFlags[MaxColumns];
    public readonly string?[] ColumnLabels = new string?[MaxColumns];
    public readonly uint[] ColumnUserIds = new uint[MaxColumns];

    public uint Id;
    public GuiTableState State = null!;
    public GuiWindow Window = null!;
    public GuiWindow OuterWindow = null!;
    public GuiTable? Parent;
    public GuiTableFlags Flags;
    public int ColumnCount;
    public int SetupColumnCount;
    public int CurrentColumn = -1;
    public int CurrentRow = -1;
    public int FreezeColumns;
    public int FreezeRows;
    public GuiTableRowFlags RowFlags;
    public float RowPosY;
    public float RowMaxY;
    public float RowMinHeight;
    public float RowOffsetY;
    public float RowIndent;
    public float HostIndent;
    public float BodyClipMinY;
    public float HeaderTopY;
    public float HeaderBottomY;
    public float FrozenClipMaxX;
    public float OuterMinX;
    public float OuterMaxX;
    public float StartY;
    public float CellMaxX;
    public float CellMaxYBackup;
    public float BackupColumnsOffset;
    public float BackupCursorMaxX;
    public bool BackupSkipItems;
    public bool IsLayoutLocked;
    public bool CellOpen;
    public bool RowOpen;
    public bool HasScroll;
    public int RowBgVertex = -1;
    public int HoveredColumn = -1;
    public int ResizedColumn = -1;
    public float BackupItemWidth;
    public GuiRect BackupClipRect;

    public bool IsEnabled(int column) => State.Enabled[column];

    public bool IsFrozenColumn(int column) => State.GetDisplayIndex(column) < FreezeColumns;
}
