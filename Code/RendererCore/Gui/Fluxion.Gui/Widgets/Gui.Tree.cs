// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const int FramedTextPaddings = 3;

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
        var window = CurrentWindow;
        Unindent();
        window.DC.TreeDepth--;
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
        if (!ItemAdd(interact, id))
        {
            if (open && pushOnOpen)
                TreePushOverrideID(id);
            return open;
        }

        var buttonFlags = (flags & GuiTreeNodeFlags.AllowOverlap) != 0 ? GuiButtonFlags.AllowOverlap : GuiButtonFlags.None;
        var arrowHit = context.IO.MousePos.X < textPosition.X - style.ItemSpacing.X + padding.X;
        if (!leaf)
            buttonFlags |= GuiButtonFlags.PressedOnDragDropHold;
        if (arrowHit && !leaf)
            buttonFlags |= GuiButtonFlags.PressedOnClick;
        else if ((flags & GuiTreeNodeFlags.OpenOnDoubleClick) != 0)
            buttonFlags |= GuiButtonFlags.PressedOnDoubleClick | GuiButtonFlags.PressedOnClick;
        var pressed = ButtonBehavior(interact, id, out var hovered, out var held, buttonFlags);
        if (pressed && !leaf)
        {
            var toggle = (flags & GuiTreeNodeFlags.OpenOnArrow) == 0 || arrowHit || context.DragDropHoldJustPressedId == id;
            if ((flags & GuiTreeNodeFlags.OpenOnDoubleClick) != 0 && !context.MouseDoubleClicked[0] && !arrowHit)
                toggle = false;
            if (toggle)
            {
                open = !open;
                window.StateStorage[id] = open ? 1 : 0;
                context.LastItemStatus |= GuiItemStatusFlags.ToggledOpen;
            }
        }

        var selected = (flags & GuiTreeNodeFlags.Selected) != 0;
        var color = GetColorU32(held && hovered ? GuiCol.HeaderActive : hovered ? GuiCol.HeaderHovered : GuiCol.Header);
        var textColor = GetColorU32(GuiCol.Text);
        var markerPosition = new Vector2(textPosition.X - textOffsetX + padding.X, textPosition.Y);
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
            TreePushOverrideID(id);
        return open;
    }
}
