// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float TableResizeHitHalfWidth = 4;
    private const string TableResizeId = "#RESIZE";
    private const string TableContextMenuId = "##TableContextMenu";

    private static bool UpdateTableResize(GuiContext context, GuiTable table)
    {
        var state = table.State;
        var height = float.Max(state.LastHeight, context.FontSize + (context.Style.CellPadding.Y * 2));
        var resizeSeed = HashString(TableResizeId, table.Id);
        var changed = false;
        for (var index = 0; index < table.ColumnCount; ++index)
        {
            var column = state.DisplayOrder[index];
            if (!state.Enabled[column] || (table.ColumnFlags[column] & GuiTableColumnFlags.NoResize) != 0)
                continue;
            var next = NextEnabledTableColumn(table, index);
            var fixedColumn = IsFixedColumn(table, column);
            if (!fixedColumn && (next < 0 || (table.ColumnFlags[next] & GuiTableColumnFlags.NoResize) != 0))
                continue;
            var id = HashInt(column, resizeSeed);
            var edge = table.ColumnMaxX[column];
            var rect = new GuiRect(edge - TableResizeHitHalfWidth, table.StartY, edge + TableResizeHitHalfWidth, table.StartY + height);
            ButtonBehavior(rect, id, out var hovered, out var held, GuiButtonFlags.PressedOnClick | GuiButtonFlags.NoFocusOnClick);
            KeepAliveID(id);
            if (!hovered && !held)
                continue;
            context.MouseCursor = GuiMouseCursor.ResizeEW;
            table.ResizedColumn = column;
            if (hovered && context.MouseDoubleClicked[0] && fixedColumn)
            {
                state.WidthRequest[column] = GetTableAutoWidth(context, table, column);
                ClearActiveID();
                MarkIniSettingsDirty();
                changed = true;
                continue;
            }

            if (!held)
                continue;
            if (context.ActiveIdJustActivated)
                context.ActiveIdClickOffset = new Vector2(context.IO.MousePos.X - edge, 0);
            var width = context.IO.MousePos.X - context.ActiveIdClickOffset.X - table.ColumnMinX[column];
            changed |= ResizeTableColumn(context, table, column, next, width);
        }

        return changed;
    }

    private static int NextEnabledTableColumn(GuiTable table, int displayIndex)
    {
        for (var index = displayIndex + 1; index < table.ColumnCount; ++index)
        {
            var column = table.State.DisplayOrder[index];
            if (table.State.Enabled[column])
                return column;
        }

        return -1;
    }

    private static bool ResizeTableColumn(GuiContext context, GuiTable table, int column, int next, float width)
    {
        var state = table.State;
        var minimum = GetTableMinColumnWidth(context);
        width = float.Floor(float.Max(width, minimum));
        if (width == table.ColumnWidths[column])
            return false;
        MarkIniSettingsDirty();
        if (IsFixedColumn(table, column))
        {
            state.WidthRequest[column] = width;
            return true;
        }

        if (IsFixedColumn(table, next))
        {
            state.WidthRequest[next] = float.Max(minimum, table.ColumnWidths[next] - (width - table.ColumnWidths[column]));
            return true;
        }

        var pair = table.ColumnWidths[column] + table.ColumnWidths[next];
        width = float.Min(width, pair - minimum);
        for (var other = 0; other < table.ColumnCount; ++other)
        {
            if (state.Enabled[other] && !IsFixedColumn(table, other))
                state.StretchWeight[other] = table.ColumnWidths[other];
        }

        state.StretchWeight[column] = width;
        state.StretchWeight[next] = pair - width;
        return true;
    }

    private static void DrawTableBorders(GuiContext context, GuiTable table, float bottom)
    {
        var drawList = table.Window.DrawList;
        var state = table.State;
        var top = table.StartY;
        if ((table.Flags & GuiTableFlags.BordersInnerV) != 0 && table.CurrentRow >= 0)
        {
            var light = GetColorU32(GuiCol.TableBorderLight);
            for (var index = 0; index < table.ColumnCount - 1; ++index)
            {
                var column = state.DisplayOrder[index];
                if (!state.Enabled[column] || NextEnabledTableColumn(table, index) < 0)
                    continue;
                var borderX = table.ColumnMaxX[column];
                if (table.FreezeColumns > 0 && index >= table.FreezeColumns && borderX <= table.FrozenClipMaxX)
                    continue;
                var color = index == table.FreezeColumns - 1 ? GetColorU32(GuiCol.TableBorderStrong) : light;
                drawList.AddLine(new Vector2(borderX - 1, top), new Vector2(borderX - 1, bottom - 1), color);
            }
        }

        if (table.ResizedColumn >= 0)
        {
            var borderX = table.ColumnMaxX[table.ResizedColumn];
            var active = context.ActiveId == HashInt(table.ResizedColumn, HashString(TableResizeId, table.Id));
            drawList.AddLine(new Vector2(borderX - 1, top), new Vector2(borderX - 1, bottom - 1), GetColorU32(active ? GuiCol.SeparatorActive : GuiCol.SeparatorHovered));
        }

        if (table.HasScroll || (table.Flags & GuiTableFlags.BordersOuter) == 0)
            return;
        var strong = GetColorU32(GuiCol.TableBorderStrong);
        if ((table.Flags & GuiTableFlags.BordersOuterV) != 0)
        {
            drawList.AddLine(new Vector2(table.OuterMinX, top), new Vector2(table.OuterMinX, bottom - 1), strong);
            drawList.AddLine(new Vector2(table.OuterMaxX - 1, top), new Vector2(table.OuterMaxX - 1, bottom - 1), strong);
        }

        if ((table.Flags & GuiTableFlags.BordersOuterH) != 0)
        {
            drawList.AddLine(new Vector2(table.OuterMinX, top), new Vector2(table.OuterMaxX - 1, top), strong);
            drawList.AddLine(new Vector2(table.OuterMinX, bottom - 1), new Vector2(table.OuterMaxX - 1, bottom - 1), strong);
        }
    }

    private static void TableContextMenu(GuiContext context, GuiTable table, float bottom)
    {
        if ((table.Flags & (GuiTableFlags.Resizable | GuiTableFlags.Reorderable | GuiTableFlags.Hideable)) == 0)
            return;
        var id = HashString(TableContextMenuId, table.Id);
        var mouse = context.IO.MousePos;
        var inHeader = mouse.Y >= table.HeaderTopY && mouse.Y < table.HeaderBottomY;
        var inBody = (table.Flags & GuiTableFlags.ContextMenuInBody) != 0 && mouse.Y >= table.StartY && mouse.Y < bottom;
        var area = mouse.X >= table.OuterMinX && mouse.X < table.OuterMaxX && (inHeader || inBody);
        if (area && IsMouseReleased(GuiMouseButton.Right) && context.HoveredWindow == table.Window && context.ActiveId == 0)
            OpenPopupEx(id, GuiPopupFlags.MouseButtonRight);
        if (!BeginPopupEx(id, PopupWindowFlags))
            return;
        var state = table.State;
        if ((table.Flags & GuiTableFlags.Resizable) != 0 && MenuItem("Size columns to default"))
        {
            System.Array.Fill(state.WidthRequest, -1);
            System.Array.Fill(state.StretchWeight, -1);
            MarkIniSettingsDirty();
        }

        if ((table.Flags & GuiTableFlags.Reorderable) != 0 && MenuItem("Reset order"))
        {
            for (var index = 0; index < state.DisplayOrder.Length; ++index)
                state.DisplayOrder[index] = index;
            MarkIniSettingsDirty();
        }

        if ((table.Flags & GuiTableFlags.Hideable) != 0)
            TableVisibilityMenu(table);
        EndPopup();
    }

    private static void TableVisibilityMenu(GuiTable table)
    {
        var state = table.State;
        Separator();
        var enabledCount = 0;
        for (var column = 0; column < table.ColumnCount; ++column)
            enabledCount += state.Enabled[column] ? 1 : 0;
        PushID(TableContextMenuId);
        for (var column = 0; column < table.ColumnCount; ++column)
        {
            var label = table.ColumnLabels[column] ?? string.Empty;
            var canToggle = (table.ColumnFlags[column] & GuiTableColumnFlags.NoHide) == 0 && (!state.Enabled[column] || enabledCount > 1);
            PushID(column);
            if (MenuItem(label.Length > 0 ? label : "##column", null, state.Enabled[column], canToggle))
            {
                state.Enabled[column] = !state.Enabled[column];
                MarkIniSettingsDirty();
            }

            PopID();
        }

        PopID();
    }
}
