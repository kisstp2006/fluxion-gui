// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private static void LayoutTable(GuiContext context, GuiTable table)
    {
        ApplyTableDefaults(table);
        ComputeTableColumnWidths(context, table);
        PositionTableColumns(table);
        if ((table.Flags & GuiTableFlags.Resizable) != 0 && UpdateTableResize(context, table))
        {
            ComputeTableColumnWidths(context, table);
            PositionTableColumns(table);
        }

        table.HoveredColumn = FindHoveredTableColumn(context, table);
        table.IsLayoutLocked = true;
    }

    private static void ApplyTableDefaults(GuiTable table)
    {
        var state = table.State;
        if (state.NeedsDefaults)
        {
            state.NeedsDefaults = false;
            var order = 0;
            for (var column = 0; column < table.ColumnCount; ++column)
            {
                var flags = table.ColumnFlags[column];
                state.Enabled[column] = (flags & GuiTableColumnFlags.DefaultHide) == 0;
                if ((flags & GuiTableColumnFlags.DefaultSort) == 0 || (table.Flags & GuiTableFlags.Sortable) == 0)
                    continue;
                state.SortOrder[column] = order++;
                state.SortDirection[column] = PreferredSortDirection(flags);
                state.SortSpecsChanged = true;
            }
        }

        if ((table.Flags & (GuiTableFlags.Sortable | GuiTableFlags.SortTristate)) != GuiTableFlags.Sortable || state.SortedColumnCount() > 0)
            return;
        for (var column = 0; column < table.ColumnCount; ++column)
        {
            if ((table.ColumnFlags[column] & GuiTableColumnFlags.NoSort) != 0)
                continue;
            state.SortOrder[column] = 0;
            state.SortDirection[column] = PreferredSortDirection(table.ColumnFlags[column]);
            state.SortSpecsChanged = true;
            return;
        }
    }

    private static bool IsFixedColumn(GuiTable table, int column)
    {
        var flags = table.ColumnFlags[column];
        return (flags & GuiTableColumnFlags.WidthFixed) != 0
            || ((flags & GuiTableColumnFlags.WidthStretch) == 0 && (table.Flags & (GuiTableFlags.SizingFixedFit | GuiTableFlags.ScrollX)) != 0);
    }

    private static float GetTableMinColumnWidth(GuiContext context) => context.FontSize;

    private static float GetTableAutoWidth(GuiContext context, GuiTable table, int column)
    {
        var stored = table.State.ContentWidth[column];
        var label = CalcTextSize(table.ColumnLabels[column] ?? string.Empty, true).X + (context.Style.CellPadding.X * 2);
        return float.Max(stored > 0 ? stored : label, GetTableMinColumnWidth(context));
    }

    private static void ComputeTableColumnWidths(GuiContext context, GuiTable table)
    {
        var style = context.Style;
        var state = table.State;
        var count = table.ColumnCount;
        var available = table.OuterMaxX - table.OuterMinX;
        var fixedWidth = 0.0f;
        var weights = 0.0f;
        var lastStretch = -1;
        for (var column = 0; column < count; ++column)
        {
            if (!state.Enabled[column])
            {
                table.ColumnWidths[column] = 0;
                continue;
            }

            if (IsFixedColumn(table, column))
            {
                var width = state.WidthRequest[column] >= 0 ? state.WidthRequest[column]
                    : table.ColumnInitWidths[column] > 0 ? table.ColumnInitWidths[column] + (style.CellPadding.X * 2) : GetTableAutoWidth(context, table, column);
                table.ColumnWidths[column] = float.Floor(width);
                fixedWidth += table.ColumnWidths[column];
                continue;
            }

            weights += GetStretchWeight(table, column);
            lastStretch = column;
        }

        var remaining = float.Max(0, available - fixedWidth);
        var used = fixedWidth;
        for (var column = 0; column < count; ++column)
        {
            if (!state.Enabled[column] || IsFixedColumn(table, column))
                continue;
            table.ColumnWidths[column] = float.Max(GetTableMinColumnWidth(context), float.Floor(remaining * GetStretchWeight(table, column) / weights));
            used += table.ColumnWidths[column];
        }

        if (lastStretch >= 0)
            table.ColumnWidths[lastStretch] += float.Max(0, available - used);
        else
            table.OuterMaxX = table.OuterMinX + used;
    }

    private static float GetStretchWeight(GuiTable table, int column) =>
        table.State.StretchWeight[column] > 0 ? table.State.StretchWeight[column] : table.ColumnInitWidths[column] > 0 ? table.ColumnInitWidths[column] : 1;

    private static void PositionTableColumns(GuiTable table)
    {
        var state = table.State;
        var columnX = table.OuterMinX;
        var scroll = table.HasScroll ? table.Window.Scroll.X : 0;
        table.FrozenClipMaxX = float.MinValue;
        for (var index = 0; index < table.ColumnCount; ++index)
        {
            var column = state.DisplayOrder[index];
            var offset = index < table.FreezeColumns ? scroll : 0;
            table.ColumnMinX[column] = columnX + offset;
            columnX += table.ColumnWidths[column];
            table.ColumnMaxX[column] = columnX + offset;
            table.ColumnContentWidths[column] = 0;
            if (index < table.FreezeColumns)
                table.FrozenClipMaxX = table.ColumnMaxX[column];
        }
    }

    private static int FindHoveredTableColumn(GuiContext context, GuiTable table)
    {
        var mouse = context.IO.MousePos;
        if (context.HoveredWindow != table.Window || mouse.Y < table.StartY || mouse.Y >= table.StartY + float.Max(table.State.LastHeight, context.FontSize))
            return -1;
        for (var column = 0; column < table.ColumnCount; ++column)
        {
            var frozenOrFree = table.IsFrozenColumn(column) || mouse.X >= table.FrozenClipMaxX;
            if (table.IsEnabled(column) && frozenOrFree && mouse.X >= table.ColumnMinX[column] && mouse.X < table.ColumnMaxX[column])
                return column;
        }

        return -1;
    }

    private static void BeginTableCell(GuiContext context, GuiTable table, int column)
    {
        if (table.CellOpen)
            EndTableCell(context, table);
        var window = table.Window;
        var dc = window.DC;
        var padding = context.Style.CellPadding;
        table.CurrentColumn = column;
        table.CellOpen = true;
        var flags = table.ColumnFlags[column];
        var indent = (flags & GuiTableColumnFlags.IndentEnable) != 0 || (column == 0 && (flags & GuiTableColumnFlags.IndentDisable) == 0);
        var cursorX = table.ColumnMinX[column] + padding.X + (indent ? table.RowIndent : 0);
        dc.CursorPos = new Vector2(cursorX, table.RowPosY + table.RowOffsetY + padding.Y);
        dc.CursorPosPrevLine = dc.CursorPos;
        (dc.ColumnsOffset, dc.CurrLineSize, dc.PrevLineSize, dc.CurrLineTextBaseOffset, dc.PrevLineTextBaseOffset, dc.IsSameLine) =
            (cursorX - window.Pos.X - dc.Indent, Vector2.Zero, Vector2.Zero, 0, 0, false);
        table.BackupCursorMaxX = float.Max(table.BackupCursorMaxX, dc.CursorMaxPos.X);
        table.CellMaxYBackup = dc.CursorMaxPos.Y;
        dc.CursorMaxPos.X = cursorX;
        dc.ItemWidth = -float.Epsilon;
        table.CellMaxX = table.ColumnMaxX[column] - padding.X;
        var clip = new GuiRect(table.ColumnMinX[column], table.BackupClipRect.Min.Y, table.ColumnMaxX[column], table.BackupClipRect.Max.Y);
        if (table.FreezeColumns > 0 && !table.IsFrozenColumn(column))
            clip.Min.X = float.Max(clip.Min.X, table.FrozenClipMaxX);
        if (table.FreezeRows > 0 && table.CurrentRow >= table.FreezeRows)
            clip.Min.Y = float.Max(clip.Min.Y, table.BodyClipMinY);
        clip.ClipWithFull(table.BackupClipRect);
        window.ClipRect = clip;
        window.DrawList.PushClipRect(clip.Min, clip.Max);
        table.BackupSkipItems = window.SkipItems;
        if (!table.IsEnabled(column))
            window.SkipItems = true;
    }

    private static void EndTableCell(GuiContext context, GuiTable table)
    {
        if (!table.CellOpen)
            return;
        var window = table.Window;
        var dc = window.DC;
        var padding = context.Style.CellPadding;
        var column = table.CurrentColumn;
        if (table.IsEnabled(column))
        {
            table.ColumnContentWidths[column] = float.Max(table.ColumnContentWidths[column], dc.CursorMaxPos.X - table.ColumnMinX[column] - padding.X);
            table.RowMaxY = float.Max(table.RowMaxY, dc.CursorMaxPos.Y + padding.Y - table.RowOffsetY);
        }

        if (table.RowOffsetY != 0)
            dc.CursorMaxPos.Y = float.Max(table.CellMaxYBackup, dc.CursorMaxPos.Y - table.RowOffsetY);
        window.SkipItems = table.BackupSkipItems;
        window.DrawList.PopClipRect();
        window.ClipRect = table.BackupClipRect;
        dc.CursorMaxPos.X = float.Max(table.BackupCursorMaxX, dc.CursorMaxPos.X);
        table.CellOpen = false;
    }

    private static void EndTableRow(GuiContext context, GuiTable table)
    {
        if (table.CurrentRow < 0 || !table.RowOpen)
            return;
        table.RowOpen = false;
        EndTableCell(context, table);
        var drawList = table.Window.DrawList;
        var bottom = float.Max(table.RowMaxY, table.RowPosY + table.RowMinHeight);
        table.RowMaxY = bottom;
        var top = table.RowPosY + table.RowOffsetY;
        bottom += table.RowOffsetY;
        var header = (table.RowFlags & GuiTableRowFlags.Headers) != 0;
        var color = header ? GetColorU32(GuiCol.TableHeaderBg)
            : (table.Flags & GuiTableFlags.RowBg) != 0 ? GetColorU32((table.CurrentRow & 1) != 0 ? GuiCol.TableRowBgAlt : GuiCol.TableRowBg) : GuiColor.Transparent;
        if (table.RowBgVertex >= 0 && table.RowBgVertex + RowBackgroundVertices <= drawList.VtxBuffer.Count)
        {
            var uv = drawList.SharedData.TexUvWhitePixel;
            var vertices = drawList.VtxBuffer.AsSpan().Slice(table.RowBgVertex, RowBackgroundVertices);
            vertices[0] = new GuiDrawVert(new Vector2(table.OuterMinX, top), uv, color);
            vertices[1] = new GuiDrawVert(new Vector2(table.OuterMaxX, top), uv, color);
            vertices[2] = new GuiDrawVert(new Vector2(table.OuterMaxX, bottom), uv, color);
            vertices[RowBackgroundVertices - 1] = new GuiDrawVert(new Vector2(table.OuterMinX, bottom), uv, color);
        }

        table.RowBgVertex = -1;
        var lastFrozen = table.FreezeRows > 0 && table.CurrentRow == table.FreezeRows - 1;
        if ((table.Flags & GuiTableFlags.BordersInnerH) != 0 || lastFrozen || (header && (table.Flags & GuiTableFlags.BordersOuterH) != 0))
            drawList.AddLine(new Vector2(table.OuterMinX, bottom - 1), new Vector2(table.OuterMaxX - 1, bottom - 1), GetColorU32(header || lastFrozen ? GuiCol.TableBorderStrong : GuiCol.TableBorderLight));
    }

    private static void StoreTableContentWidths(GuiContext context, GuiTable table)
    {
        var padding = context.Style.CellPadding.X * 2;
        var state = table.State;
        for (var column = 0; column < table.ColumnCount; ++column)
        {
            if (table.IsEnabled(column) && table.ColumnContentWidths[column] > 0)
                state.ContentWidth[column] = float.Ceiling(table.ColumnContentWidths[column] + padding);
        }
    }
}
