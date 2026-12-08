// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>Where the rows of a clipper start: in a table, below the row that is open, which it ends.</summary>
    internal static float ListClipperBegin()
    {
        var context = Context;
        if (context.CurrentTable is { } table)
        {
            if (!table.IsLayoutLocked)
                LayoutTable(context, table);
            EndTableRow(context, table);
            return table.RowMaxY;
        }

        return context.CurrentWindow!.DC.CursorPos.Y;
    }

    /// <summary>The height of a row from the rows declared, ending the open row of a table.</summary>
    internal static float ListClipperMeasure(float startY, int rows)
    {
        if (rows <= 0)
            return 0;
        var context = Context;
        if (context.CurrentTable is { } table)
        {
            EndTableRow(context, table);
            return (table.RowMaxY - startY) / rows;
        }

        return (context.CurrentWindow!.DC.CursorPos.Y - startY) / rows;
    }

    /// <summary>
    /// The span of the display the current window shows, in pixels; while navigation scores the items of the window, also the span of the item it
    /// moves from, which the clipper declares with a row on each side so that the move finds the next row.
    /// </summary>
    internal static (float Min, float Max, float NavMin, float NavMax) ListClipperVisibleRange()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        var clip = context.CurrentTable is { } table ? table.BackupClipRect : window.ClipRect;
        if (!context.NavMoveScoringItems || context.NavWindow != window || context.NavLayer != GuiNavLayer.Main)
            return (clip.Min.Y, clip.Max.Y, float.NaN, float.NaN);
        var start = window.DC.CursorStartPos.Y;
        var rect = context.NavScoringRectRel;
        return (clip.Min.Y, clip.Max.Y, rect.Min.Y + start, rect.Max.Y + start);
    }

    /// <summary>Moves the cursor, or the next row of a table, to a row of a clipper.</summary>
    internal static void ListClipperSeek(float y, float rowHeight)
    {
        var context = Context;
        if (context.CurrentTable is { } table)
        {
            EndTableRow(context, table);
            var skipped = (int)float.Round((y - table.RowMaxY) / rowHeight);
            if (skipped > 0)
                table.CurrentRow += skipped;
            table.RowMaxY = y;
            return;
        }

        var dc = context.CurrentWindow!.DC;
        var spacing = context.Style.ItemSpacing.Y;
        dc.CursorPos.Y = y;
        dc.CursorMaxPos.Y = float.Max(dc.CursorMaxPos.Y, y - spacing);
        (dc.CurrLineSize.Y, dc.PrevLineSize.Y) = (0, rowHeight - spacing);
    }
}
