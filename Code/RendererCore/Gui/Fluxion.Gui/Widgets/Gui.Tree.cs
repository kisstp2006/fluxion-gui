// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const int FramedTextPaddings = 3;
    private const int TreeDepthMaskBits = 32;
    private const GuiTreeNodeFlags DrawLinesAny = GuiTreeNodeFlags.DrawLinesFull | GuiTreeNodeFlags.DrawLinesToNodes;

    /// <summary>A tree node; returns true when it is open, and then call <see cref="TreePop"/> after its children.</summary>
    public static bool TreeNode(string label) => TreeNodeEx(label, GuiTreeNodeFlags.None);

    /// <summary>A tree node with an id and a separate label.</summary>
    public static bool TreeNode(string strId, ReadOnlySpan<char> label) => TreeNodeBehavior(CurrentWindow.GetID(strId), GuiTreeNodeFlags.None, label);

    /// <summary>A tree node with options.</summary>
    public static bool TreeNodeEx(string label, GuiTreeNodeFlags flags = GuiTreeNodeFlags.None) => TreeNodeBehavior(CurrentWindow.GetID(label), flags, FindRenderedText(label));

    /// <summary>A tree node with options, an id and a separate label.</summary>
    public static bool TreeNodeEx(string strId, GuiTreeNodeFlags flags, ReadOnlySpan<char> label) => TreeNodeBehavior(CurrentWindow.GetID(strId), flags, label);

    /// <summary>Indents and pushes an id, like an open tree node; end with <see cref="TreePop"/>.</summary>
    public static void TreePush(string strId) => TreePushOverrideID(CurrentWindow.GetID(strId));

    /// <summary>Ends the children of an open tree node.</summary>
    public static void TreePop()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        Unindent();
        var depth = --window.DC.TreeDepth;
        if (depth < TreeDepthMaskBits && (window.DC.TreeHasStackDataDepthMask & (1u << depth)) != 0)
        {
            TreeNodeDrawLineToTreePop(context, window, context.TreeNodeStack.AsSpan()[^1]);
            context.TreeNodeStack.RemoveLast();
            window.DC.TreeHasStackDataDepthMask &= ~(1u << depth);
        }

        PopID();
    }

    /// <summary>The distance from the left of a tree node to its label.</summary>
    public static float GetTreeNodeToLabelSpacing() => Context.FontSize + (Context.Style.FramePadding.X * 2);

    /// <summary>Opens or closes the next tree node or header.</summary>
    public static void SetNextItemOpen(bool isOpen, GuiCond cond = GuiCond.Always)
    {
        ref var next = ref Context.NextItemData;
        (next.OpenVal, next.OpenCond) = (isOpen, cond == GuiCond.None ? GuiCond.Always : cond);
    }

    /// <summary>A framed header that opens and closes the items after it; returns true when it is open.</summary>
    public static bool CollapsingHeader(string label, GuiTreeNodeFlags flags = GuiTreeNodeFlags.None) =>
        TreeNodeBehavior(CurrentWindow.GetID(label), flags | GuiTreeNodeFlags.CollapsingHeader, FindRenderedText(label));

    /// <summary>A header with a close button that sets <paramref name="visible"/> to false; returns false while it is closed or hidden.</summary>
    public static bool CollapsingHeader(string label, ref bool visible, GuiTreeNodeFlags flags = GuiTreeNodeFlags.None)
    {
        if (!visible)
            return false;
        var context = Context;
        var window = context.CurrentWindow!;
        var id = window.GetID(label);
        var open = TreeNodeBehavior(id, flags | GuiTreeNodeFlags.CollapsingHeader | GuiTreeNodeFlags.AllowOverlap, FindRenderedText(label));
        var lastRect = context.LastItemRect;
        var lastId = context.LastItemId;
        var lastStatus = context.LastItemStatus;
        var size = context.FontSize;
        var position = new Vector2(float.Min(lastRect.Max.X, window.ClipRect.Max.X) - context.Style.FramePadding.X - size, lastRect.Min.Y + context.Style.FramePadding.Y);
        if (CloseButton(HashString("#CLOSE", id), position))
            visible = false;
        (context.LastItemRect, context.LastItemId, context.LastItemStatus) = (lastRect, lastId, lastStatus);
        return open;
    }

    internal static void TreePushOverrideID(uint id)
    {
        var window = CurrentWindow;
        Indent();
        window.DC.TreeDepth++;
        window.IDStack.Add(id);
    }

    private static bool TreeNodeUpdateNextOpen(GuiContext context, GuiWindow window, uint id, GuiTreeNodeFlags flags)
    {
        if ((flags & GuiTreeNodeFlags.Leaf) != 0)
            return true;
        var storage = window.StateStorage;
        ref var next = ref context.NextItemData;
        bool open;
        if (next.OpenCond != GuiCond.None)
        {
            var known = storage.TryGetValue(id, out var stored);
            var apply = next.OpenCond == GuiCond.Always || (next.OpenCond == GuiCond.Appearing && window.Appearing) || !known;
            open = apply ? next.OpenVal : stored != 0;
            storage[id] = open ? 1 : 0;
            next.OpenCond = GuiCond.None;
            return open;
        }

        open = storage.TryGetValue(id, out var value) ? value != 0 : (flags & GuiTreeNodeFlags.DefaultOpen) != 0;
        return open;
    }

    private static bool TreeNodeBehavior(uint id, GuiTreeNodeFlags flags, ReadOnlySpan<char> label)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var framed = (flags & GuiTreeNodeFlags.Framed) != 0;
        var padding = framed || (flags & GuiTreeNodeFlags.FramePadding) != 0 ? style.FramePadding : new Vector2(style.FramePadding.X, float.Min(window.DC.CurrLineTextBaseOffset, style.FramePadding.Y));
        var labelSize = CalcTextSize(label);
        var textOffsetX = context.FontSize + (framed ? padding.X * FramedTextPaddings : padding.X * 2);
        var textOffsetY = float.Max(padding.Y, window.DC.CurrLineTextBaseOffset);
        var textWidth = context.FontSize + (labelSize.X > 0 ? labelSize.X + (padding.X * 2) : 0);
        var frameHeight = float.Max(float.Min(window.DC.CurrLineSize.Y, context.FontSize + (style.FramePadding.Y * 2)), labelSize.Y + (padding.Y * 2));
        var span = framed || (flags & (GuiTreeNodeFlags.SpanAvailWidth | GuiTreeNodeFlags.SpanFullWidth)) != 0;
        var frame = new GuiRect(window.DC.CursorPos, new Vector2(span ? GetContentRegionMaxAbsolute(window).X : window.DC.CursorPos.X + textWidth, window.DC.CursorPos.Y + frameHeight));
        if ((flags & GuiTreeNodeFlags.SpanFullWidth) != 0)
            frame.Min.X = window.WorkRect.Min.X;
        if (framed)
        {
            frame.Min.X -= float.Floor((window.WindowPadding.X * Half) - 1);
            frame.Max.X += float.Floor(window.WindowPadding.X * Half);
        }

        var textPosition = new Vector2(window.DC.CursorPos.X + textOffsetX, window.DC.CursorPos.Y + textOffsetY);
        ItemSize(new Vector2(textWidth, frameHeight), padding.Y);
        var interact = span ? frame : new GuiRect(frame.Min, new Vector2(frame.Min.X + textWidth + (style.ItemSpacing.X * 2), frame.Max.Y));
        var open = TreeNodeUpdateNextOpen(context, window, id, flags);
        var leaf = (flags & GuiTreeNodeFlags.Leaf) != 0;
        var pushOnOpen = (flags & GuiTreeNodeFlags.NoTreePushOnOpen) == 0;
        if ((flags & GuiTreeNodeFlags.DrawLinesMask) == 0)
            flags |= style.TreeLinesFlags;
        var markerPosition = new Vector2(textPosition.X - textOffsetX + padding.X, textPosition.Y);
        var lineTarget = new Vector2(markerPosition.X, textPosition.Y + (context.FontSize * Half));
        var storeLines = open && pushOnOpen && (flags & DrawLinesAny) != 0 && style.TreeLinesSize > 0 && frame.Min.Y < window.ClipRect.Max.Y;
        if (!ItemAdd(interact, id))
        {
            TreeNodeDrawLineToChildNode(context, window, lineTarget, false);
            if (open && pushOnOpen)
            {
                if (storeLines)
                    TreeNodeStoreStackData(context, window, id, flags, textPosition.X - textOffsetX, interact.Max.Y);
                TreePushOverrideID(id);
            }

            return open;
        }

        TreeNodeDrawLineToChildNode(context, window, lineTarget, true);

        var buttonFlags = (flags & GuiTreeNodeFlags.AllowOverlap) != 0 ? GuiButtonFlags.AllowOverlap : GuiButtonFlags.None;
        var arrowHit = context.IO.MousePos.X < textPosition.X - style.ItemSpacing.X + padding.X;
        if (!leaf)
            buttonFlags |= GuiButtonFlags.PressedOnDragDropHold;
        if (arrowHit && !leaf)
            buttonFlags |= GuiButtonFlags.PressedOnClick;
        else if ((flags & GuiTreeNodeFlags.OpenOnDoubleClick) != 0)
            buttonFlags |= GuiButtonFlags.PressedOnDoubleClick | GuiButtonFlags.PressedOnClick;
        var selected = (flags & GuiTreeNodeFlags.Selected) != 0;
        var wasSelected = selected;
        var isMultiSelect = (context.LastItemFlags & ItemFlagIsMultiSelect) != 0;
        if (isMultiSelect)
        {
            MultiSelectItemHeader(context, id, ref selected, ref buttonFlags);
            if (arrowHit)
                buttonFlags = (buttonFlags | GuiButtonFlags.PressedOnClick) & ~GuiButtonFlags.PressedOnRelease;
        }

        var pressed = ButtonBehavior(interact, id, out var hovered, out var held, buttonFlags);
        var navToggles = context.NavActivateId == id && !isMultiSelect;
        var toggle = false;
        if (pressed && !leaf)
        {
            var opensOnClick = (flags & (GuiTreeNodeFlags.OpenOnArrow | GuiTreeNodeFlags.OpenOnDoubleClick)) == 0;
            var doubleClicked = (flags & GuiTreeNodeFlags.OpenOnDoubleClick) != 0 && context.MouseDoubleClicked[(int)GuiMouseButton.Left];
            toggle = navToggles || opensOnClick || doubleClicked || (arrowHit && !context.NavHighlightItemUnderNav) || context.DragDropHoldJustPressedId == id;
        }

        if (!leaf && context.NavId == id && context.NavMoveScoringItems && ((context.NavMoveDir == GuiDir.Left && open) || (context.NavMoveDir == GuiDir.Right && !open)))
        {
            toggle = true;
            NavMoveRequestCancel(context);
        }

        if (toggle)
        {
            open = !open;
            window.StateStorage[id] = open ? 1 : 0;
            context.LastItemStatus |= GuiItemStatusFlags.ToggledOpen;
        }

        if (isMultiSelect)
        {
            var selectionPressed = pressed && !toggle;
            MultiSelectItemFooter(context, window, id, ref selected, ref selectionPressed);
        }

        if (selected != wasSelected)
            context.LastItemStatus |= GuiItemStatusFlags.ToggledSelection;
        var color = GetColorU32(held && hovered ? GuiCol.HeaderActive : hovered ? GuiCol.HeaderHovered : GuiCol.Header);
        var textColor = GetColorU32(GuiCol.Text);
        if (framed)
            RenderFrame(frame.Min, frame.Max, color, true, style.FrameRounding);
        else if (hovered || selected)
            RenderFrame(frame.Min, frame.Max, color, false);
        if ((flags & GuiTreeNodeFlags.Bullet) != 0)
            RenderBullet(window.DrawList, markerPosition + new Vector2(context.FontSize * Half), textColor);
        else if (!leaf)
            RenderArrow(window.DrawList, markerPosition, textColor, open ? GuiDir.Down : GuiDir.Right);
        if (!label.IsEmpty)
            window.DrawList.AddText(context.Font, context.FontSize, textPosition, textColor, label);
        if (open && pushOnOpen)
        {
            if (storeLines)
                TreeNodeStoreStackData(context, window, id, flags, textPosition.X - textOffsetX, interact.Max.Y);
            TreePushOverrideID(id);
        }

        return open;
    }

    /// <summary>Keeps what the lines of an open node need until its <see cref="TreePop"/>; call before its <see cref="TreePushOverrideID"/>.</summary>
    private static void TreeNodeStoreStackData(GuiContext context, GuiWindow window, uint id, GuiTreeNodeFlags flags, float nodeX, float nodeBottom)
    {
        var depth = window.DC.TreeDepth;
        if (depth >= TreeDepthMaskBits)
            return;
        context.TreeNodeStack.Add(new GuiTreeNodeStackData
        {
            Id = id,
            Flags = flags,
            DrawLinesX1 = nodeX + (context.FontSize * Half) + context.Style.FramePadding.X,
            DrawLinesY1 = nodeBottom,
            DrawLinesToNodesY2 = float.MinValue,
        });
        window.DC.TreeHasStackDataDepthMask |= 1u << depth;
    }

    /// <summary>Draws the horizontal line from the parent node's vertical line to a child node whose arrow is at <paramref name="target"/>.</summary>
    private static void TreeNodeDrawLineToChildNode(GuiContext context, GuiWindow window, Vector2 target, bool visible)
    {
        var parentDepth = window.DC.TreeDepth - 1;
        if (parentDepth is < 0 or >= TreeDepthMaskBits || (window.DC.TreeHasStackDataDepthMask & (1u << parentDepth)) == 0)
            return;
        ref var parent = ref context.TreeNodeStack.AsSpan()[^1];
        var style = context.Style;
        var x1 = float.Truncate(parent.DrawLinesX1);
        var x2 = float.Truncate(target.X - style.ItemInnerSpacing.X);
        var y = float.Truncate(target.Y);
        var rounding = style.TreeLinesRounding > 0 ? float.Max(0, float.Min(x2 - x1, style.TreeLinesRounding)) : 0;
        parent.DrawLinesToNodesY2 = float.Max(parent.DrawLinesToNodesY2, y - rounding);
        if (!visible || x1 >= x2)
            return;
        var color = GetColorU32(GuiCol.TreeLines);
        var drawList = window.DrawList;
        if (rounding <= 0)
        {
            drawList.AddLine(new Vector2(x1, y), new Vector2(x2, y), color, style.TreeLinesSize);
            return;
        }

        const int arcFromLeft = GuiDrawListSharedData.ArcFastSampleCount / 2;
        const int arcToBottom = GuiDrawListSharedData.ArcFastSampleCount / 4;
        x1 += Half + rounding;
        drawList.PathArcToFast(new Vector2(x1, y - rounding), rounding, arcFromLeft, arcToBottom);
        if (x1 < x2)
            drawList.PathLineTo(new Vector2(x2, y));
        drawList.PathStroke(color, GuiDrawFlags.None, style.TreeLinesSize);
    }

    /// <summary>Draws the vertical line of an open node at its <see cref="TreePop"/>: to its lowest child node, or past all its items.</summary>
    private static void TreeNodeDrawLineToTreePop(GuiContext context, GuiWindow window, in GuiTreeNodeStackData data)
    {
        var style = context.Style;
        var y1 = float.Max(data.DrawLinesY1, window.ClipRect.Min.Y);
        var y2 = data.DrawLinesToNodesY2;
        if ((data.Flags & GuiTreeNodeFlags.DrawLinesFull) != 0)
        {
            var fullY2 = float.Truncate(window.DC.CursorPos.Y - style.ItemSpacing.Y - (context.FontSize * Half));
            if (y2 + style.ItemSpacing.Y + style.TreeLinesRounding < fullY2)
                y2 = fullY2;
        }

        y2 = float.Min(y2, window.ClipRect.Max.Y);
        if (y2 <= y1)
            return;
        var x = float.Truncate(data.DrawLinesX1);
        window.DrawList.AddLine(new Vector2(x, y1), new Vector2(x, y2), GetColorU32(GuiCol.TreeLines), style.TreeLinesSize);
    }
}
