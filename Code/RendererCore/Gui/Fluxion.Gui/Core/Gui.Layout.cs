// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>Places the next item on the same line as the last one: after <paramref name="spacing"/> pixels, the item spacing when negative, or at <paramref name="offsetFromStartX"/> from the left edge of the window.</summary>
    public static void SameLine(float offsetFromStartX = 0, float spacing = -1)
    {
        var window = CurrentWindow;
        if (window.SkipItems)
            return;
        var dc = window.DC;
        if (offsetFromStartX != 0)
        {
            if (spacing < 0)
                spacing = 0;
            dc.CursorPos.X = window.Pos.X - window.Scroll.X + offsetFromStartX + spacing + dc.GroupOffset + dc.ColumnsOffset;
        }
        else
        {
            if (spacing < 0)
                spacing = Context.Style.ItemSpacing.X;
            dc.CursorPos.X = dc.CursorPosPrevLine.X + spacing;
        }

        dc.CursorPos.Y = dc.CursorPosPrevLine.Y;
        dc.CurrLineSize = dc.PrevLineSize;
        dc.CurrLineTextBaseOffset = dc.PrevLineTextBaseOffset;
        dc.IsSameLine = true;
    }

    /// <summary>Ends the current line, or adds an empty line when it is empty.</summary>
    public static void NewLine()
    {
        var window = CurrentWindow;
        if (window.SkipItems)
            return;
        var layout = window.DC.LayoutType;
        window.DC.LayoutType = GuiLayoutType.Vertical;
        ItemSize(new Vector2(0, window.DC.CurrLineSize.Y > 0 ? 0 : Context.FontSize));
        window.DC.LayoutType = layout;
    }

    /// <summary>Adds vertical space of the item spacing.</summary>
    public static void Spacing()
    {
        if (CurrentWindow.SkipItems)
            return;
        ItemSize(Vector2.Zero);
    }

    /// <summary>Adds an empty item of the size.</summary>
    public static void Dummy(Vector2 size)
    {
        var window = CurrentWindow;
        if (window.SkipItems)
            return;
        var rect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + size);
        ItemSize(size);
        ItemAdd(rect, 0);
    }

    /// <summary>Adds a horizontal line, or a vertical one in menu bars.</summary>
    public static void Separator()
    {
        var window = CurrentWindow;
        if (window.SkipItems)
            return;
        var color = GetColorU32(GuiCol.Separator);
        if (window.DC.LayoutType == GuiLayoutType.Horizontal)
        {
            var y1 = window.DC.CursorPos.Y;
            var y2 = y1 + window.DC.CurrLineSize.Y;
            var vertical = new GuiRect(window.DC.CursorPos.X, y1, window.DC.CursorPos.X + 1, y2);
            ItemSize(new Vector2(1, 0));
            if (ItemAdd(vertical, 0))
                window.DrawList.AddLine(new Vector2(vertical.Min.X, y1), new Vector2(vertical.Min.X, y2), color);
            return;
        }

        var x1 = window.DC.CursorPos.X;
        var x2 = float.Max(window.WorkRect.Max.X, x1 + 1);
        var rect = new GuiRect(x1, window.DC.CursorPos.Y, x2, window.DC.CursorPos.Y + 1);
        ItemSize(new Vector2(0, 1));
        if (ItemAdd(rect, 0))
            window.DrawList.AddLine(rect.Min, new Vector2(x2, rect.Min.Y), color);
    }

    /// <summary>A horizontal line with a label in it, placed by <see cref="GuiStyle.SeparatorTextAlign"/>, to title the items that follow.</summary>
    public static void SeparatorText(ReadOnlySpan<char> label)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return;
        var style = context.Style;
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var position = window.DC.CursorPos;
        var padding = style.SeparatorTextPadding;
        var thickness = style.SeparatorTextBorderSize;
        var minSize = new Vector2(labelSize.X + (padding.X * 2), float.Max(labelSize.Y + (padding.Y * 2), thickness));
        var rect = new GuiRect(position, new Vector2(window.WorkRect.Max.X, position.Y + minSize.Y));
        var baseline = float.Truncate(((rect.Height - labelSize.Y) * style.SeparatorTextAlign.Y) + AlmostOne);
        ItemSize(minSize, baseline);
        if (!ItemAdd(rect, 0))
            return;

        var lineY = float.Truncate(((rect.Min.Y + rect.Max.Y) * Half) + AlmostOne);
        var available = float.Max(0, rect.Width - (padding.X * 2));
        var labelPosition = new Vector2(position.X + padding.X + ((available - labelSize.X) * style.SeparatorTextAlign.X), position.Y + baseline);
        window.DC.CursorPosPrevLine.X = labelPosition.X + labelSize.X;
        var color = GetColorU32(GuiCol.Separator);
        var drawList = window.DrawList;
        if (labelSize.X <= 0)
        {
            if (thickness > 0)
                drawList.AddLine(new Vector2(rect.Min.X, lineY), new Vector2(rect.Max.X, lineY), color, thickness);
            return;
        }

        var leftEnd = labelPosition.X - style.ItemSpacing.X;
        var rightStart = labelPosition.X + labelSize.X + style.ItemSpacing.X;
        if (thickness > 0 && leftEnd > rect.Min.X)
            drawList.AddLine(new Vector2(rect.Min.X, lineY), new Vector2(leftEnd, lineY), color, thickness);
        if (thickness > 0 && rect.Max.X > rightStart)
            drawList.AddLine(new Vector2(rightStart, lineY), new Vector2(rect.Max.X, lineY), color, thickness);
        RenderTextClipped(labelPosition, new Vector2(rect.Max.X, rect.Max.Y + style.ItemSpacing.Y), text, labelSize, Vector2.Zero);
    }

    /// <summary>Moves the following items to the right by <paramref name="indentWidth"/>, or the indent spacing when it is 0.</summary>
    public static void Indent(float indentWidth = 0)
    {
        var window = CurrentWindow;
        window.DC.Indent += indentWidth != 0 ? indentWidth : Context.Style.IndentSpacing;
        window.DC.CursorPos.X = window.Pos.X + window.DC.Indent + window.DC.ColumnsOffset;
    }

    /// <summary>Undoes an <see cref="Indent"/>.</summary>
    public static void Unindent(float indentWidth = 0)
    {
        var window = CurrentWindow;
        window.DC.Indent -= indentWidth != 0 ? indentWidth : Context.Style.IndentSpacing;
        window.DC.CursorPos.X = window.Pos.X + window.DC.Indent + window.DC.ColumnsOffset;
    }

    /// <summary>Starts a group: the items until <see cref="EndGroup"/> form one item, for example to put them on a line with <see cref="SameLine"/>.</summary>
    public static void BeginGroup()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        var dc = window.DC;
        context.GroupStack.Add(new GuiGroupData
        {
            Window = window,
            BackupCursorPos = dc.CursorPos,
            BackupCursorMaxPos = dc.CursorMaxPos,
            BackupIndent = dc.Indent,
            BackupGroupOffset = dc.GroupOffset,
            BackupCurrLineSize = dc.CurrLineSize,
            BackupCurrLineTextBaseOffset = dc.CurrLineTextBaseOffset,
            BackupActiveIdIsAlive = context.ActiveIdIsAlive,
            BackupActiveIdPreviousFrameIsAlive = context.ActiveIdPreviousFrameIsAlive,
            BackupIsSameLine = dc.IsSameLine,
            EmitItem = true,
        });
        dc.GroupOffset = dc.CursorPos.X - window.Pos.X - dc.ColumnsOffset;
        dc.Indent = dc.GroupOffset;
        dc.CursorMaxPos = dc.CursorPos;
        dc.CurrLineSize.Y = 0;
    }

    /// <summary>Ends the group of the last <see cref="BeginGroup"/>.</summary>
    public static void EndGroup()
    {
        var context = Context;
        if (context.GroupStack.IsEmpty)
            return;
        var window = context.CurrentWindow!;
        var group = context.GroupStack.Last();
        context.GroupStack.RemoveLast();
        var dc = window.DC;
        var rect = new GuiRect(group.BackupCursorPos, Vector2.Max(dc.CursorMaxPos, group.BackupCursorPos));
        dc.CursorPos = group.BackupCursorPos;
        dc.CursorMaxPos = Vector2.Max(dc.CursorMaxPos, group.BackupCursorMaxPos);
        dc.Indent = group.BackupIndent;
        dc.GroupOffset = group.BackupGroupOffset;
        dc.CurrLineSize = group.BackupCurrLineSize;
        dc.CurrLineTextBaseOffset = group.BackupCurrLineTextBaseOffset;
        dc.IsSameLine = group.BackupIsSameLine;
        if (!group.EmitItem)
            return;
        ItemSize(rect.Size);
        ItemAdd(rect, 0);
        var activeInside = context.ActiveIdIsAlive != 0 && context.ActiveIdIsAlive != group.BackupActiveIdIsAlive && context.ActiveIdIsAlive == context.ActiveId;
        if (activeInside)
            context.LastItemId = context.ActiveId;
        else if (!group.BackupActiveIdPreviousFrameIsAlive && context.ActiveIdPreviousFrameIsAlive)
            context.LastItemId = context.ActiveIdPreviousFrame;
    }

    internal static void ItemSize(Vector2 size, float textBaselineY = -1)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return;
        var dc = window.DC;
        var style = context.Style;
        var baselineOffset = textBaselineY >= 0 ? float.Max(0, dc.CurrLineTextBaseOffset - textBaselineY) : 0;
        var lineY = dc.IsSameLine ? dc.CursorPosPrevLine.Y : dc.CursorPos.Y;
        var lineHeight = float.Max(dc.CurrLineSize.Y, dc.CursorPos.Y - lineY + size.Y + baselineOffset);
        dc.CursorPosPrevLine = new Vector2(dc.CursorPos.X + size.X, lineY);
        dc.CursorPos = new Vector2(float.Floor(window.Pos.X + dc.Indent + dc.ColumnsOffset), float.Floor(lineY + lineHeight + style.ItemSpacing.Y));
        dc.CursorMaxPos = new Vector2(float.Max(dc.CursorMaxPos.X, dc.CursorPosPrevLine.X), float.Max(dc.CursorMaxPos.Y, dc.CursorPos.Y - style.ItemSpacing.Y));
        dc.PrevLineSize.Y = lineHeight;
        dc.CurrLineSize.Y = 0;
        dc.PrevLineTextBaseOffset = float.Max(dc.CurrLineTextBaseOffset, textBaselineY);
        dc.CurrLineTextBaseOffset = 0;
        dc.IsSameLine = false;
        window.WriteAccessed = true;
        if (dc.LayoutType == GuiLayoutType.Horizontal)
            SameLine();
    }

    internal static void ItemSize(GuiRect rect, float textBaselineY = -1) => ItemSize(rect.Size, textBaselineY);
}
