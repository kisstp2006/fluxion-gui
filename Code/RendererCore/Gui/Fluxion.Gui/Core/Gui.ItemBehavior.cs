// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const GuiButtonFlags MouseButtonMask = GuiButtonFlags.MouseButtonLeft | GuiButtonFlags.MouseButtonRight | GuiButtonFlags.MouseButtonMiddle;

    internal static bool ItemAdd(GuiRect rect, uint id)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        context.LastItemId = id;
        context.LastItemRect = rect;
        context.LastItemStatus = GuiItemStatusFlags.None;
        context.LastItemAllowOverlap = context.NextItemData.AllowOverlap;
        context.NextItemData.AllowOverlap = false;
        window.WriteAccessed = true;
        if (id != 0)
            KeepAliveID(id);
        if (!rect.Overlaps(window.ClipRect) && (id == 0 || id != context.ActiveId))
            return false;
        context.LastItemStatus |= GuiItemStatusFlags.Visible;
        if (IsMouseHoveringRect(rect.Min, rect.Max))
            context.LastItemStatus |= GuiItemStatusFlags.HoveredRect;
        return true;
    }

    /// <summary>
    /// True when the mouse is over <paramref name="rect"/> and nothing blocks it; then <paramref name="id"/> becomes hovered. An item that allows
    /// overlap lets items submitted after it take the mouse, and is only hovered when it was the hovered item of the last frame, a front-to-back test.
    /// </summary>
    internal static bool ItemHoverable(GuiRect rect, uint id, bool ignorePopups = false, bool allowOverlap = false)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (!IsWindowContentHoverable(context, window, ignorePopups || context.ItemIgnorePopupBlock))
            return false;
        if (context.HoveredId != 0 && context.HoveredId != id && !context.HoveredIdAllowOverlap)
            return false;
        if (context.ActiveId != 0 && context.ActiveId != id && !context.ActiveIdAllowOverlap)
            return false;
        if (!IsMouseHoveringRect(rect.Min, rect.Max))
            return false;
        if (context.DisabledStackSize > 0)
            return false;
        if (id == 0)
            return true;
        SetHoveredID(id);
        if (!allowOverlap && !(context.LastItemAllowOverlap && context.LastItemId == id))
            return true;
        context.HoveredIdAllowOverlap = true;
        return context.HoveredIdPreviousFrame == id;
    }

    internal static bool ButtonBehavior(GuiRect rect, uint id, out bool hovered, out bool held, GuiButtonFlags flags = GuiButtonFlags.None)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if ((flags & MouseButtonMask) == 0)
            flags |= GuiButtonFlags.MouseButtonLeft;
        if (context.ButtonRepeatStackSize > 0)
            flags |= GuiButtonFlags.Repeat;
        var disabled = (flags & GuiButtonFlags.Disabled) != 0 || context.DisabledStackSize > 0;
        if ((flags & GuiButtonFlags.AllowOverlap) != 0 && context.LastItemId == id)
            context.LastItemAllowOverlap = true;
        hovered = !disabled && ItemHoverable(rect, id, false, (flags & GuiButtonFlags.AllowOverlap) != 0)
            && ((flags & GuiButtonFlags.AllowWhenBlockedByActiveItem) != 0 || context.ActiveId == 0 || context.ActiveId == id);
        held = false;
        var pressed = (flags & GuiButtonFlags.PressedOnDragDropHold) != 0 && DragDropHoldBehavior(context, window, id, ref hovered);
        if (hovered)
        {
            for (var button = 0; button < (int)GuiMouseButton.Middle + 1; ++button)
            {
                if (((int)flags & (1 << button)) == 0)
                    continue;
                var buttonId = (GuiMouseButton)button;
                if (IsMouseClicked(buttonId))
                {
                    if ((flags & GuiButtonFlags.PressedOnClick) != 0)
                    {
                        pressed = true;
                        if ((flags & GuiButtonFlags.NoHoldingActiveId) == 0)
                            SetActiveID(id, window);
                        context.ActiveIdMouseButton = button;
                    }
                    else if ((flags & GuiButtonFlags.PressedOnDoubleClick) != 0)
                    {
                        pressed = IsMouseDoubleClicked(buttonId);
                    }
                    else if ((flags & GuiButtonFlags.PressedOnRelease) == 0 || (flags & GuiButtonFlags.NoHoldingActiveId) == 0)
                    {
                        SetActiveID(id, window);
                        context.ActiveIdMouseButton = button;
                        pressed |= (flags & GuiButtonFlags.Repeat) != 0;
                    }

                    if ((flags & GuiButtonFlags.NoFocusOnClick) == 0)
                        FocusWindow(window);
                }

                if ((flags & GuiButtonFlags.PressedOnRelease) != 0 && IsMouseReleased(buttonId) && context.ActiveId != id && context.ActiveIdPreviousFrame != id)
                    pressed = true;
                if ((flags & GuiButtonFlags.Repeat) != 0 && context.ActiveId == id && context.MouseDownDuration[button] > 0 && IsMouseClicked(buttonId, true))
                    pressed = true;
            }
        }

        if (context.ActiveId == id)
        {
            KeepAliveID(id);
            if (context.IO.MouseDown[context.ActiveIdMouseButton])
            {
                held = true;
            }
            else
            {
                var onClickRelease = (flags & (GuiButtonFlags.PressedOnClick | GuiButtonFlags.PressedOnDoubleClick)) == 0;
                if (hovered && onClickRelease && (flags & GuiButtonFlags.Repeat) == 0 && !context.DragDropActive)
                    pressed = true;
                ClearActiveID();
            }
        }

        if (disabled)
            pressed = false;
        return pressed;
    }

    internal static bool CloseButton(uint id, Vector2 pos)
    {
        var context = Context;
        var size = context.FontSize;
        var rect = new GuiRect(pos, pos + new Vector2(size));
        if (!ItemAdd(rect, id))
            return false;
        var pressed = ButtonBehavior(rect, id, out var hovered, out var held);
        var drawList = CurrentWindow.DrawList;
        var center = rect.Center;
        if (hovered)
            drawList.AddCircleFilled(center, float.Max(2, size * Half), GetColorU32(held ? GuiCol.ButtonActive : GuiCol.ButtonHovered));
        var extent = (size * Half * CrossFraction) - Half;
        var color = GetColorU32(GuiCol.Text);
        center -= new Vector2(Half);
        drawList.AddLine(center + new Vector2(extent), center - new Vector2(extent), color);
        drawList.AddLine(center + new Vector2(extent, -extent), center + new Vector2(-extent, extent), color);
        return pressed;
    }

    internal static bool CollapseButton(uint id, Vector2 pos, bool collapsed)
    {
        var context = Context;
        var size = context.FontSize;
        var rect = new GuiRect(pos, pos + new Vector2(size));
        if (!ItemAdd(rect, id))
            return false;
        var pressed = ButtonBehavior(rect, id, out var hovered, out var held, GuiButtonFlags.None);
        var drawList = CurrentWindow.DrawList;
        if (hovered || held)
            drawList.AddCircleFilled(rect.Center, float.Max(2, size * Half), GetColorU32(held ? GuiCol.ButtonActive : GuiCol.ButtonHovered));
        RenderArrow(drawList, pos, GetColorU32(GuiCol.Text), collapsed ? GuiDir.Right : GuiDir.Down);
        return pressed;
    }

    private const float CrossFraction = 0.7071f;
}
