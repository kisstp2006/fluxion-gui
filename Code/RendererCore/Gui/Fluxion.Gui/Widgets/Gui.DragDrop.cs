// SPDX-License-Identifier: BSD-2-Clause
using System.Runtime.InteropServices;

namespace Fluxion.Gui;

public static partial class Gui
{
    private const float DragDropHoldToOpenSeconds = 0.7f;
    private const string ExternSourceName = "#SourceExtern";
    private const string MissingSourceTooltip = "...";

    /// <summary>
    /// Makes the last item a drag source while it is dragged: then set the data with <see cref="SetDragDropPayload(string, ReadOnlySpan{byte}, GuiCond)"/>,
    /// declare what the tooltip next to the mouse shows, and call <see cref="EndDragDropSource"/>.
    /// </summary>
    public static bool BeginDragDropSource(GuiDragDropFlags flags = GuiDragDropFlags.None)
    {
        var context = Context;
        GuiWindow? window = context.CurrentWindow!;
        var button = (int)GuiMouseButton.Left;
        uint sourceId;
        var parentId = 0u;
        bool dragging;
        if ((flags & GuiDragDropFlags.SourceExtern) == 0)
        {
            sourceId = context.LastItemId;
            if (sourceId != 0)
            {
                if (context.ActiveId != sourceId)
                    return false;
                button = context.ActiveIdMouseButton;
                if (!context.IO.MouseDown[button] || window.SkipItems)
                    return false;
                context.ActiveIdAllowOverlap = false;
            }
            else
            {
                if (!context.IO.MouseDown[button] || window.SkipItems || (flags & GuiDragDropFlags.SourceAllowNullID) == 0)
                    return false;
                if ((context.LastItemStatus & GuiItemStatusFlags.HoveredRect) == 0 && (context.ActiveId == 0 || context.ActiveIdWindow != window))
                    return false;
                sourceId = context.LastItemId = window.GetIDFromRectangle(context.LastItemRect);
                KeepAliveID(sourceId);
                var hovered = ItemHoverable(context.LastItemRect, sourceId);
                if (hovered && context.MouseClicked[button])
                {
                    SetActiveID(sourceId, window);
                    FocusWindow(window);
                }

                if (context.ActiveId == sourceId)
                    context.ActiveIdAllowOverlap = hovered;
            }

            if (context.ActiveId != sourceId)
                return false;
            parentId = window.IDStack.IsEmpty ? window.ID : window.IDStack.Last();
            dragging = IsMouseDragging((GuiMouseButton)button);
        }
        else
        {
            window = null;
            sourceId = HashString(ExternSourceName, 0);
            dragging = true;
            button = context.IO.MouseDown[0] ? 0 : -1;
            KeepAliveID(sourceId);
            SetActiveID(sourceId, null);
        }

        if (!dragging)
            return false;
        if (!context.DragDropActive)
        {
            ClearDragDrop(context);
            var payload = context.DragDropPayload;
            (payload.SourceId, payload.SourceParentId) = (sourceId, parentId);
            (context.DragDropActive, context.DragDropSourceFlags, context.DragDropMouseButton) = (true, flags, button);
        }

        context.DragDropSourceFrameCount = context.FrameCount;
        context.DragDropWithinSource = true;
        if ((flags & GuiDragDropFlags.SourceNoPreviewTooltip) == 0)
        {
            BeginTooltip();
            if (context.DragDropAcceptIdPrev != 0 && (context.DragDropAcceptFlags & GuiDragDropFlags.AcceptNoPreviewTooltip) != 0)
                context.CurrentWindow!.Hidden = true;
        }

        if ((flags & (GuiDragDropFlags.SourceNoDisableHover | GuiDragDropFlags.SourceExtern)) == 0)
            context.LastItemStatus &= ~GuiItemStatusFlags.HoveredRect;
        return true;
    }

    /// <summary>Ends the drag source of the last <see cref="BeginDragDropSource"/> that returned true; a source that set no data stops dragging.</summary>
    public static void EndDragDropSource()
    {
        var context = Context;
        if (!context.DragDropWithinSource)
            return;
        if ((context.DragDropSourceFlags & GuiDragDropFlags.SourceNoPreviewTooltip) == 0)
            EndTooltip();
        if (context.DragDropPayload.DataFrameCount == -1)
            ClearDragDrop(context);
        context.DragDropWithinSource = false;
    }

    /// <summary>
    /// Copies the data of the dragged payload, in the source between <see cref="BeginDragDropSource"/> and <see cref="EndDragDropSource"/>; with
    /// <see cref="GuiCond.Once"/> only the first time. True when a target accepted it in this frame or the last.
    /// </summary>
    public static bool SetDragDropPayload(string type, ReadOnlySpan<byte> data, GuiCond cond = GuiCond.None)
    {
        var context = Context;
        var payload = context.DragDropPayload;
        if (payload.SourceId == 0)
            return false;
        if (cond != GuiCond.Once || payload.DataFrameCount == -1)
            payload.SetData(type, data);
        payload.DataFrameCount = context.FrameCount;
        return context.DragDropAcceptFrameCount == context.FrameCount || context.DragDropAcceptFrameCount == context.FrameCount - 1;
    }

    /// <summary>Sets a value without references as the dragged payload; the target reads it with <see cref="GuiPayload.Read{T}"/>.</summary>
    public static bool SetDragDropPayload<T>(string type, in T value, GuiCond cond = GuiCond.None) where T : unmanaged
        => SetDragDropPayload(type, MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)), cond);

    /// <summary>Sets text as the dragged payload; the target reads it with <see cref="GuiPayload.Text"/>.</summary>
    public static bool SetDragDropPayload(string type, ReadOnlySpan<char> text, GuiCond cond = GuiCond.None)
        => SetDragDropPayload(type, MemoryMarshal.AsBytes(text), cond);

    /// <summary>Makes the last item a drop target while a payload is dragged over it: then call <see cref="AcceptDragDropPayload"/> and <see cref="EndDragDropTarget"/>.</summary>
    public static bool BeginDragDropTarget()
    {
        var context = Context;
        if (!context.DragDropActive)
            return false;
        var window = context.CurrentWindow!;
        if ((context.LastItemStatus & GuiItemStatusFlags.HoveredRect) == 0)
            return false;
        if (context.HoveredWindow is not { } hovered || window.RootWindowDockTree != hovered.RootWindowDockTree || window.SkipItems)
            return false;
        var rect = context.LastItemRect;
        var id = context.LastItemId;
        if (id == 0)
        {
            id = window.GetIDFromRectangle(rect);
            KeepAliveID(id);
        }

        return BeginDragDropTargetCore(context, window, rect, id);
    }

    /// <summary>Makes a rectangle that is no item a drop target, such as the empty part of a window, with an id of its own.</summary>
    public static bool BeginDragDropTargetCustom(GuiRect rect, uint id)
    {
        var context = Context;
        if (!context.DragDropActive)
            return false;
        var window = context.CurrentWindow!;
        if (context.HoveredWindow is not { } hovered || window.RootWindowDockTree != hovered.RootWindowDockTree || window.SkipItems)
            return false;
        if (!IsMouseHoveringRect(rect.Min, rect.Max))
            return false;
        return BeginDragDropTargetCore(context, window, rect, id);
    }

    private static bool BeginDragDropTargetCore(GuiContext context, GuiWindow window, GuiRect rect, uint id)
    {
        if (context.DragDropPayload.SourceId == id || context.DragDropWithinSource)
            return false;
        context.DragDropTargetRect = rect;
        context.DragDropTargetClipRect = window.ClipRect.Contains(rect) ? window.ClipRect : window.InnerClipRect;
        context.DragDropTargetId = id;
        context.DragDropWithinTarget = true;
        return true;
    }

    /// <summary>
    /// The payload of the type when it is dropped on the current target, or before it is with <see cref="GuiDragDropFlags.AcceptBeforeDelivery"/>;
    /// null otherwise. The smallest of nested targets takes it.
    /// </summary>
    public static GuiPayload? AcceptDragDropPayload(string? type, GuiDragDropFlags flags = GuiDragDropFlags.None)
    {
        var context = Context;
        var payload = context.DragDropPayload;
        if (!context.DragDropActive || payload.DataFrameCount == -1 || (type is not null && !payload.IsDataType(type)))
            return null;
        var acceptedBefore = context.DragDropAcceptIdPrev == context.DragDropTargetId;
        var rect = context.DragDropTargetRect;
        var surface = rect.Width * rect.Height;
        if (surface > context.DragDropAcceptIdCurrRectSurface)
            return null;
        context.DragDropAcceptFlags = flags;
        context.DragDropAcceptIdCurr = context.DragDropTargetId;
        context.DragDropAcceptIdCurrRectSurface = surface;
        payload.Preview = acceptedBefore;
        flags |= context.DragDropSourceFlags & GuiDragDropFlags.AcceptNoDrawDefaultRect;
        if ((flags & GuiDragDropFlags.AcceptNoDrawDefaultRect) == 0 && payload.Preview)
            RenderDragDropTargetRect(context, rect, context.DragDropTargetClipRect);
        context.DragDropAcceptFrameCount = context.FrameCount;
        payload.Delivery = (context.DragDropSourceFlags & GuiDragDropFlags.SourceExtern) != 0 && context.DragDropMouseButton == -1
            ? acceptedBefore && context.DragDropSourceFrameCount < context.FrameCount
            : acceptedBefore && !context.IO.MouseDown[context.DragDropMouseButton];
        if (!payload.Delivery && (flags & GuiDragDropFlags.AcceptBeforeDelivery) == 0)
            return null;
        return payload;
    }

    /// <summary>Ends the drop target of the last <see cref="BeginDragDropTarget"/> that returned true.</summary>
    public static void EndDragDropTarget() => Context.DragDropWithinTarget = false;

    /// <summary>The payload being dragged, or null when nothing is.</summary>
    public static GuiPayload? GetDragDropPayload()
    {
        var context = Context;
        return context.DragDropActive && context.DragDropPayload.DataFrameCount != -1 ? context.DragDropPayload : null;
    }

    /// <summary>True while a payload is dragged, from the frame its source began.</summary>
    public static bool IsDragDropActive() => Context.DragDropActive;

    private static void RenderDragDropTargetRect(GuiContext context, GuiRect rect, GuiRect clip)
    {
        var drawList = context.CurrentWindow!.DrawList;
        var padding = context.Style.DragDropTargetPadding;
        var outer = new GuiRect(rect.Min - new Vector2(padding), rect.Max + new Vector2(padding));
        var pushClip = !clip.Contains(outer);
        if (pushClip)
            drawList.PushClipRect(clip.Min, clip.Max);
        drawList.AddRect(outer.Min, outer.Max, GetColorU32(GuiCol.DragDropTarget), 0, GuiDrawFlags.None, context.Style.NavCursorThickness);
        if (pushClip)
            drawList.PopClipRect();
    }

    private static void ClearDragDrop(GuiContext context)
    {
        context.DragDropActive = false;
        context.DragDropPayload.Clear();
        context.DragDropAcceptFlags = GuiDragDropFlags.None;
        (context.DragDropAcceptIdCurr, context.DragDropAcceptIdPrev, context.DragDropAcceptIdCurrRectSurface, context.DragDropAcceptFrameCount) = (0, 0, float.MaxValue, -1);
    }

    /// <summary>At the start of a frame: forgets which target accepted, keeps the source alive.</summary>
    private static void NewFrameDragDrop(GuiContext context)
    {
        context.DragDropAcceptIdPrev = context.DragDropAcceptIdCurr;
        context.DragDropAcceptIdCurr = 0;
        context.DragDropAcceptIdCurrRectSurface = float.MaxValue;
        context.DragDropWithinSource = false;
        context.DragDropWithinTarget = false;
        context.DragDropHoldJustPressedId = 0;
        if (context.DragDropActive && context.DragDropPayload.SourceId == context.ActiveId)
            KeepAliveID(context.DragDropPayload.SourceId);
    }

    /// <summary>At the end of a frame: ends a delivered payload and one whose source is gone, and shows a tooltip for a source that stopped declaring one.</summary>
    private static void EndFrameDragDrop(GuiContext context)
    {
        if (!context.DragDropActive)
            return;
        var delivered = context.DragDropPayload.Delivery;
        var expired = context.DragDropSourceFrameCount + 1 < context.FrameCount
            && ((context.DragDropSourceFlags & GuiDragDropFlags.PayloadAutoExpire) != 0 || context.DragDropMouseButton == -1 || !context.IO.MouseDown[context.DragDropMouseButton]);
        if (delivered || expired)
        {
            ClearDragDrop(context);
            return;
        }

        if (context.DragDropSourceFrameCount + 1 < context.FrameCount && (context.DragDropSourceFlags & GuiDragDropFlags.SourceNoPreviewTooltip) == 0)
        {
            context.DragDropWithinSource = true;
            SetTooltip(MissingSourceTooltip);
            context.DragDropWithinSource = false;
        }
    }

    /// <summary>For tree nodes and tabs: true once when a dragged payload is held over the item long enough to open it.</summary>
    private static bool DragDropHoldBehavior(GuiContext context, GuiWindow window, uint id, ref bool hovered)
    {
        if (!context.DragDropActive || (context.DragDropSourceFlags & GuiDragDropFlags.SourceNoHoldToOpenOthers) != 0)
            return false;
        if (!IsItemHovered(GuiHoveredFlags.AllowWhenBlockedByActiveItem))
            return false;
        hovered = true;
        SetHoveredID(id);
        if (context.HoveredIdTimerPreviousFrame >= DragDropHoldToOpenSeconds || context.HoveredIdTimer < DragDropHoldToOpenSeconds)
            return false;
        context.DragDropHoldJustPressedId = id;
        FocusWindow(window);
        return true;
    }
}
