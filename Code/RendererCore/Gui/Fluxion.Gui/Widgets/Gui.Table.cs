// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const int RowBackgroundIndices = 6;
    private const int RowBackgroundVertices = 4;
    private const string TableChildName = "##Table";
    private const GuiTableFlags TableScrollFlags = GuiTableFlags.ScrollX | GuiTableFlags.ScrollY;

    /// <summary>
    /// Begins a table with the number of columns; returns false when it is not visible, otherwise fill it with <see cref="TableNextRow"/> and
    /// <see cref="TableNextColumn"/> and call <see cref="EndTable"/>. Columns have fixed or stretched widths; with the flags they can be resized,
    /// moved, hidden and sorted. With <see cref="GuiTableFlags.ScrollX"/> or <see cref="GuiTableFlags.ScrollY"/> the table scrolls inside a region of
    /// <paramref name="outerSize"/>, where <see cref="TableSetupScrollFreeze"/> keeps header rows and columns in view.
    /// </summary>
    public static bool BeginTable(string strId, int columns, GuiTableFlags flags = GuiTableFlags.None, Vector2 outerSize = default)
    {
        var context = Context;
        var outer = context.CurrentWindow!;
        if (outer.SkipItems || columns <= 0)
            return false;
        var depth = 0;
        for (var parent = context.CurrentTable; parent is not null; parent = parent.Parent)
            ++depth;
        while (context.TablePool.Count <= depth)
            context.TablePool.Add(new GuiTable());
        var table = context.TablePool[depth];
        var id = outer.GetID(strId);
        columns = int.Min(columns, GuiTable.MaxColumns);
        var hasScroll = (flags & TableScrollFlags) != 0;
        var window = outer;
        if (hasScroll)
        {
            var available = GetContentRegionAvail();
            var size = new Vector2(outerSize.X > 0 ? outerSize.X : float.Max(1, available.X + outerSize.X), outerSize.Y > 0 ? outerSize.Y : float.Max(1, available.Y + outerSize.Y));
            var childFlags = (flags & GuiTableFlags.ScrollX) != 0 ? GuiWindowFlags.HorizontalScrollbar : GuiWindowFlags.None;
            if (!BeginChildEx(TableChildName, HashString(TableChildName, id), size, false, childFlags))
            {
                EndChild();
                return false;
            }

            window = context.CurrentWindow!;
        }

        BeginTableState(context, table, GetTableState(context, id, columns), window, outer, flags);
        table.HasScroll = hasScroll;
        var width = hasScroll ? window.WorkRect.Width : outerSize.X > 0 ? outerSize.X : float.Max(1, GetContentRegionAvail().X + outerSize.X);
        (table.OuterMinX, table.OuterMaxX, table.StartY) = (window.DC.CursorPos.X, window.DC.CursorPos.X + width, window.DC.CursorPos.Y);
        (table.RowPosY, table.RowMaxY) = (table.StartY, table.StartY);
        context.CurrentTable = table;
        window.IDStack.Add(id);
        return true;
    }

    /// <summary>Ends the table of a <see cref="BeginTable"/> that returned true.</summary>
    public static void EndTable()
    {
        var context = Context;
        if (context.CurrentTable is not { } table)
            return;
        if (!table.IsLayoutLocked)
            LayoutTable(context, table);
        var window = table.Window;
        EndTableRow(context, table);
        var bottom = table.RowMaxY;
        table.State.LastHeight = bottom - table.StartY;
        table.State.LastFrameActive = context.FrameCount;
        DrawTableBorders(context, table, bottom);
        StoreTableContentWidths(context, table);
        TableContextMenu(context, table, bottom);
        window.IDStack.RemoveLast();
        var dc = window.DC;
        (dc.ColumnsOffset, dc.ItemWidth, dc.CursorMaxPos.X) = (table.BackupColumnsOffset, table.BackupItemWidth, float.Max(table.BackupCursorMaxX, table.OuterMaxX));
        (dc.CursorPos, dc.CurrLineSize, dc.IsSameLine) = (new Vector2(table.OuterMinX, table.StartY), Vector2.Zero, false);
        context.CurrentTable = table.Parent;
        var rect = new GuiRect(table.OuterMinX, table.StartY, table.OuterMaxX, bottom);
        ItemSize(rect.Size);
        ItemAdd(rect, table.HasScroll ? 0 : table.Id);
        if (!table.HasScroll)
            return;
        EndChild();
        if ((table.Flags & GuiTableFlags.BordersOuter) != 0)
            table.OuterWindow.DrawList.AddRect(context.LastItemRect.Min, context.LastItemRect.Max, GetColorU32(GuiCol.TableBorderStrong));
    }

    /// <summary>Sets the label, the options, the width or weight and an id for sorting of the next column; call it once per column before the first row.</summary>
    public static void TableSetupColumn(string label, GuiTableColumnFlags flags = GuiTableColumnFlags.None, float initWidthOrWeight = 0, uint userId = 0)
    {
        if (Context.CurrentTable is not { } table || table.IsLayoutLocked || table.SetupColumnCount >= table.ColumnCount)
            return;
        var column = table.SetupColumnCount++;
        (table.ColumnLabels[column], table.ColumnFlags[column], table.ColumnInitWidths[column]) = (label, flags, initWidthOrWeight > 0 ? initWidthOrWeight : -1);
        table.ColumnUserIds[column] = userId;
    }

    /// <summary>Keeps the first <paramref name="columns"/> columns and <paramref name="rows"/> rows in view while a scrolling table scrolls.</summary>
    public static void TableSetupScrollFreeze(int columns, int rows)
    {
        if (Context.CurrentTable is not { } table || table.IsLayoutLocked)
            return;
        table.FreezeColumns = (table.Flags & GuiTableFlags.ScrollX) != 0 ? int.Clamp(columns, 0, table.ColumnCount) : 0;
        table.FreezeRows = (table.Flags & GuiTableFlags.ScrollY) != 0 ? int.Max(rows, 0) : 0;
    }

    /// <summary>Starts a new row.</summary>
    public static void TableNextRow(GuiTableRowFlags rowFlags = GuiTableRowFlags.None, float minRowHeight = 0)
    {
        var context = Context;
        if (context.CurrentTable is not { } table)
            return;
        if (!table.IsLayoutLocked)
            LayoutTable(context, table);
        EndTableRow(context, table);
        table.CurrentRow++;
        table.RowOpen = true;
        (table.RowPosY, table.RowMinHeight, table.RowFlags, table.CurrentColumn) = (table.RowMaxY, minRowHeight, rowFlags, -1);
        table.RowMaxY = table.RowPosY + minRowHeight;
        var window = table.Window;
        var frozen = table.CurrentRow < table.FreezeRows;
        table.RowOffsetY = frozen ? window.Scroll.Y : 0;
        if (table.FreezeRows > 0 && table.CurrentRow == table.FreezeRows)
            table.BodyClipMinY = table.RowPosY + window.Scroll.Y;
        table.RowIndent = window.DC.Indent - table.HostIndent;
        var drawList = window.DrawList;
        var bodyClip = table.FreezeRows > 0 && !frozen;
        if (bodyClip)
            drawList.PushClipRect(new Vector2(table.BackupClipRect.Min.X, float.Max(table.BackupClipRect.Min.Y, table.BodyClipMinY)), table.BackupClipRect.Max);
        table.RowBgVertex = (int)drawList.PrimReserve(RowBackgroundIndices, RowBackgroundVertices, out var indices, out var vertices);
        vertices.Clear();
        var first = (uint)table.RowBgVertex;
        GuiDrawList.WriteQuad(indices, first, first + 1, first + 2, first + RowBackgroundVertices - 1);
        if (bodyClip)
            drawList.PopClipRect();
    }

    /// <summary>Moves to the next column, starting a new row after the last one; returns true when the column is shown.</summary>
    public static bool TableNextColumn()
    {
        var context = Context;
        if (context.CurrentTable is not { } table)
            return false;
        if (table.CurrentRow < 0 || table.CurrentColumn + 1 >= table.ColumnCount)
            TableNextRow();
        BeginTableCell(context, table, table.CurrentColumn + 1);
        return table.IsEnabled(table.CurrentColumn);
    }

    /// <summary>Moves to a column of the current row; returns true when the column is shown.</summary>
    public static bool TableSetColumnIndex(int column)
    {
        var context = Context;
        if (context.CurrentTable is not { } table || column < 0 || column >= table.ColumnCount)
            return false;
        if (table.CurrentRow < 0)
            TableNextRow();
        if (column != table.CurrentColumn)
            BeginTableCell(context, table, column);
        return table.IsEnabled(column);
    }

    /// <summary>The index of the current column.</summary>
    public static int TableGetColumnIndex() => Context.CurrentTable?.CurrentColumn ?? 0;

    /// <summary>The index of the current row.</summary>
    public static int TableGetRowIndex() => Context.CurrentTable?.CurrentRow ?? 0;

    /// <summary>The number of columns of the current table.</summary>
    public static int TableGetColumnCount() => Context.CurrentTable?.ColumnCount ?? 0;

    /// <summary>The index of the column under the mouse, or -1.</summary>
    public static int TableGetHoveredColumn() => Context.CurrentTable?.HoveredColumn ?? -1;

    /// <summary>The label of a column; -1 for the current one.</summary>
    public static string TableGetColumnName(int column = -1)
    {
        if (Context.CurrentTable is not { } table)
            return string.Empty;
        column = column < 0 ? table.CurrentColumn : column;
        return column >= 0 && column < table.ColumnCount ? table.ColumnLabels[column] ?? string.Empty : string.Empty;
    }

    /// <summary>The options of a column, -1 for the current one, with <see cref="GuiTableColumnFlags.IsEnabled"/>, <see cref="GuiTableColumnFlags.IsVisible"/>, <see cref="GuiTableColumnFlags.IsSorted"/> and <see cref="GuiTableColumnFlags.IsHovered"/>.</summary>
    public static GuiTableColumnFlags TableGetColumnFlags(int column = -1)
    {
        if (Context.CurrentTable is not { } table)
            return GuiTableColumnFlags.None;
        column = column < 0 ? table.CurrentColumn : column;
        if (column < 0 || column >= table.ColumnCount)
            return GuiTableColumnFlags.None;
        var flags = table.ColumnFlags[column];
        if (table.IsEnabled(column))
            flags |= GuiTableColumnFlags.IsEnabled | (table.ColumnMaxX[column] > table.BackupClipRect.Min.X && table.ColumnMinX[column] < table.BackupClipRect.Max.X ? GuiTableColumnFlags.IsVisible : 0);
        if (table.State.SortOrder[column] >= 0)
            flags |= GuiTableColumnFlags.IsSorted;
        if (table.HoveredColumn == column)
            flags |= GuiTableColumnFlags.IsHovered;
        return flags;
    }

    /// <summary>Shows or hides a column, like the menu of the headers; columns with <see cref="GuiTableColumnFlags.NoHide"/> stay shown.</summary>
    public static void TableSetColumnEnabled(int column, bool enabled)
    {
        if (Context.CurrentTable is not { } table || column < 0 || column >= table.ColumnCount)
            return;
        if (!enabled && (table.ColumnFlags[column] & GuiTableColumnFlags.NoHide) != 0)
            return;
        table.State.Enabled[column] = enabled;
        MarkIniSettingsDirty();
    }

    private static GuiTableState GetTableState(GuiContext context, uint id, int columns)
    {
        if (!context.TableStates.TryGetValue(id, out var state))
        {
            state = new GuiTableState(id);
            context.TableStates[id] = state;
        }

        if (state.ColumnCount != columns)
        {
            state.Reset(columns);
            ApplyTableSettings(context, state);
        }

        return state;
    }

    private static void BeginTableState(GuiContext context, GuiTable table, GuiTableState state, GuiWindow window, GuiWindow outer, GuiTableFlags flags)
    {
        (table.Id, table.State, table.Window, table.OuterWindow, table.Parent, table.Flags) = (state.Id, state, window, outer, context.CurrentTable, flags);
        (table.ColumnCount, table.SetupColumnCount, table.FreezeColumns, table.FreezeRows) = (state.ColumnCount, 0, 0, 0);
        (table.CurrentColumn, table.CurrentRow, table.IsLayoutLocked, table.RowBgVertex, table.CellOpen) = (-1, -1, false, -1, false);
        (table.HoveredColumn, table.ResizedColumn, table.RowOffsetY, table.BodyClipMinY) = (-1, -1, 0, float.MinValue);
        (table.HeaderTopY, table.HeaderBottomY) = (float.MaxValue, float.MinValue);
        var dc = window.DC;
        (table.HostIndent, table.RowIndent, table.BackupColumnsOffset, table.BackupItemWidth) = (dc.Indent, 0, dc.ColumnsOffset, dc.ItemWidth);
        table.BackupCursorMaxX = dc.CursorMaxPos.X;
        state.SaveSettings = (flags & GuiTableFlags.NoSavedSettings) == 0;
        table.BackupClipRect = window.ClipRect;
        Array.Fill(table.ColumnFlags, GuiTableColumnFlags.None);
        Array.Fill(table.ColumnInitWidths, -1);
        Array.Clear(table.ColumnLabels);
        Array.Clear(table.ColumnUserIds);
        Array.Clear(table.ColumnContentWidths);
    }
}
