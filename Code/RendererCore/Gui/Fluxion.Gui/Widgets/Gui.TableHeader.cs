// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float SortArrowScale = 0.7f;

    /// <summary>A row with the labels of the columns: click to sort, drag to move a column, right click for the menu of the columns.</summary>
    public static void TableHeadersRow()
    {
        var context = Context;
        if (context.CurrentTable is not { } table)
            return;
        TableNextRow(GuiTableRowFlags.Headers, GetTextLineHeight());
        table.HeaderTopY = table.RowPosY + table.RowOffsetY;
        for (var column = 0; column < table.ColumnCount; ++column)
        {
            if (!TableSetColumnIndex(column))
                continue;
            PushID(column);
            TableHeader(table.ColumnLabels[column] ?? string.Empty);
            PopID();
        }

        table.HeaderBottomY = table.HeaderTopY + float.Max(table.RowMaxY - table.RowPosY, GetTextLineHeight() + (context.Style.CellPadding.Y * 2));
    }

    /// <summary>The label of a column in a header row, which sorts and moves the column when the table allows it.</summary>
    public static void TableHeader(string label)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems || context.CurrentTable is not { } table || table.CurrentColumn < 0)
            return;
        var style = context.Style;
        var column = table.CurrentColumn;
        var id = window.GetID(label);
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var position = window.DC.CursorPos;
        var cellTop = table.RowPosY + table.RowOffsetY;
        var rowHeight = float.Max(table.RowMinHeight, labelSize.Y) + (style.CellPadding.Y * 2);
        var cell = new GuiRect(table.ColumnMinX[column], cellTop, table.ColumnMaxX[column], cellTop + rowHeight);
        var sorted = table.State.SortOrder[column] >= 0 && (table.Flags & GuiTableFlags.Sortable) != 0;
        var arrowWidth = sorted ? context.FontSize * SortArrowScale + style.ItemInnerSpacing.X : 0;
        ItemSize(new Vector2(labelSize.X + arrowWidth, labelSize.Y));
        if (!ItemAdd(cell, id))
            return;
        var pressed = ButtonBehavior(cell, id, out var hovered, out var held, GuiButtonFlags.AllowOverlap);
        if (hovered || held)
            window.DrawList.AddRectFilled(cell.Min, cell.Max, GetColorU32(held ? GuiCol.HeaderActive : GuiCol.HeaderHovered));
        if (held && (table.Flags & GuiTableFlags.Reorderable) != 0 && IsMouseDragging(GuiMouseButton.Left))
            ReorderTableColumn(context, table, column);
        if (pressed && context.MouseDragMaxDistanceSqr[0] < context.IO.MouseDragThreshold * context.IO.MouseDragThreshold)
            ToggleTableSort(table, column, context.IO.KeyShift && (table.Flags & GuiTableFlags.SortMulti) != 0);
        var textMax = new Vector2(cell.Max.X - style.CellPadding.X - arrowWidth, cell.Max.Y);
        RenderTextClipped(position, textMax, text, labelSize, Vector2.Zero);
        if (sorted)
        {
            var direction = table.State.SortDirection[column] == GuiSortDirection.Ascending ? GuiDir.Up : GuiDir.Down;
            var arrow = new Vector2(cell.Max.X - style.CellPadding.X - (context.FontSize * SortArrowScale), position.Y + (context.FontSize * (1 - SortArrowScale) * Half));
            RenderArrow(window.DrawList, arrow, GetColorU32(GuiCol.Text), direction, SortArrowScale);
        }
    }

    /// <summary>How the current table is sorted; null when it is not <see cref="GuiTableFlags.Sortable"/>. Call it after the columns are set up.</summary>
    public static GuiTableSortSpecs? TableGetSortSpecs()
    {
        if (Context.CurrentTable is not { } table || (table.Flags & GuiTableFlags.Sortable) == 0)
            return null;
        ApplyTableDefaults(table);
        var state = table.State;
        if (!state.SortSpecsChanged)
            return state.SortSpecs;
        state.SortSpecsChanged = false;
        var specs = state.SortSpecs;
        specs.Clear();
        for (var column = 0; column < table.ColumnCount; ++column)
        {
            if (state.SortOrder[column] >= 0)
                specs.Add(new GuiTableColumnSortSpecs(table.ColumnUserIds[column], column, state.SortOrder[column], state.SortDirection[column]));
        }

        specs.SpecsDirty = true;
        return specs;
    }

    private static GuiSortDirection PreferredSortDirection(GuiTableColumnFlags flags)
    {
        if ((flags & GuiTableColumnFlags.NoSortAscending) != 0)
            return GuiSortDirection.Descending;
        if ((flags & GuiTableColumnFlags.NoSortDescending) != 0)
            return GuiSortDirection.Ascending;
        return (flags & GuiTableColumnFlags.PreferSortDescending) != 0 ? GuiSortDirection.Descending : GuiSortDirection.Ascending;
    }

    private static GuiSortDirection NextSortDirection(GuiTable table, int column)
    {
        var flags = table.ColumnFlags[column];
        var preferred = PreferredSortDirection(flags);
        var state = table.State;
        if (state.SortOrder[column] < 0)
            return preferred;
        var other = preferred == GuiSortDirection.Ascending ? GuiSortDirection.Descending : GuiSortDirection.Ascending;
        var otherAllowed = (flags & (other == GuiSortDirection.Ascending ? GuiTableColumnFlags.NoSortAscending : GuiTableColumnFlags.NoSortDescending)) == 0;
        var tristate = (table.Flags & GuiTableFlags.SortTristate) != 0;
        if (state.SortDirection[column] == preferred)
            return otherAllowed ? other : tristate ? GuiSortDirection.None : preferred;
        return tristate ? GuiSortDirection.None : preferred;
    }

    private static void ToggleTableSort(GuiTable table, int column, bool append)
    {
        if ((table.Flags & GuiTableFlags.Sortable) == 0 || (table.ColumnFlags[column] & GuiTableColumnFlags.NoSort) != 0)
            return;
        var state = table.State;
        var direction = NextSortDirection(table, column);
        var previousOrder = state.SortOrder[column];
        if (!append)
        {
            for (var other = 0; other < table.ColumnCount; ++other)
                state.SortOrder[other] = -1;
            previousOrder = -1;
        }

        if (direction == GuiSortDirection.None)
        {
            state.SortOrder[column] = -1;
            CompactTableSortOrder(state, previousOrder);
        }
        else
        {
            state.SortOrder[column] = previousOrder >= 0 ? previousOrder : state.SortedColumnCount();
        }

        state.SortDirection[column] = direction;
        state.SortSpecsChanged = true;
        MarkIniSettingsDirty();
    }

    private static void CompactTableSortOrder(GuiTableState state, int removedOrder)
    {
        if (removedOrder < 0)
            return;
        for (var column = 0; column < state.ColumnCount; ++column)
        {
            if (state.SortOrder[column] > removedOrder)
                state.SortOrder[column]--;
        }
    }

    private static void ReorderTableColumn(GuiContext context, GuiTable table, int column)
    {
        var state = table.State;
        var index = state.GetDisplayIndex(column);
        var mouse = context.IO.MousePos.X;
        var step = mouse < table.ColumnMinX[column] ? -1 : mouse >= table.ColumnMaxX[column] ? 1 : 0;
        if (step == 0)
            return;
        var target = index + step;
        while (target >= 0 && target < table.ColumnCount && !state.Enabled[state.DisplayOrder[target]])
            target += step;
        if (target < 0 || target >= table.ColumnCount || (index < table.FreezeColumns) != (target < table.FreezeColumns))
            return;
        var other = state.DisplayOrder[target];
        if (((table.ColumnFlags[column] | table.ColumnFlags[other]) & GuiTableColumnFlags.NoReorder) != 0)
            return;
        var otherCenter = (table.ColumnMinX[other] + table.ColumnMaxX[other]) * Half;
        if ((step < 0 && mouse >= otherCenter) || (step > 0 && mouse < otherCenter))
            return;
        (state.DisplayOrder[index], state.DisplayOrder[target]) = (other, column);
        MarkIniSettingsDirty();
    }
}
