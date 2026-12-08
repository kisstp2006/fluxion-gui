// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>True when the mouse is over the last item and nothing blocks it, see <see cref="GuiHoveredFlags"/>.</summary>
    public static bool IsItemHovered(GuiHoveredFlags flags = GuiHoveredFlags.None)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if ((context.LastItemStatus & GuiItemStatusFlags.HoveredRect) == 0)
            return false;
        if (context.HoveredWindow != window && !(context.HoveredWindow is { } hovered && hovered.IsChildOf(window) && context.LastItemId != 0 && context.LastItemId == hovered.ID))
            return false;
        if (!IsWindowContentHoverable(context, context.HoveredWindow!, (flags & GuiHoveredFlags.AllowWhenBlockedByPopup) != 0))
            return false;
        var id = context.LastItemId;
        if ((flags & GuiHoveredFlags.AllowWhenBlockedByActiveItem) == 0 && context.ActiveId != 0 && context.ActiveId != id && !context.ActiveIdAllowOverlap && context.ActiveId != window.MoveId)
            return false;
        if ((flags & GuiHoveredFlags.AllowWhenOverlapped) == 0 && context.HoveredId != 0 && id != 0 && context.HoveredId != id && !context.HoveredIdAllowOverlap)
            return false;
        if ((flags & GuiHoveredFlags.AllowWhenDisabled) == 0 && context.DisabledStackSize > 0)
            return false;
        if ((flags & GuiHoveredFlags.DelayNormal) != 0)
        {
            var delayId = id != 0 ? id : HashInt((int)context.LastItemRect.Min.X, HashInt((int)context.LastItemRect.Min.Y, window.ID));
            context.HoverDelayId = delayId;
            return context.HoverDelayIdPreviousFrame == delayId && context.HoverDelayTimer >= context.IO.HoverDelayNormal;
        }

        return true;
    }

    /// <summary>True while the last item is held or edited.</summary>
    public static bool IsItemActive()
    {
        var context = Context;
        return context.ActiveId != 0 && context.ActiveId == context.LastItemId;
    }

    /// <summary>True in the frame the last item became active.</summary>
    public static bool IsItemActivated()
    {
        var context = Context;
        return context.ActiveId != 0 && context.ActiveId == context.LastItemId && context.ActiveIdPreviousFrame != context.LastItemId;
    }

    /// <summary>True in the frame the last item stopped being active.</summary>
    public static bool IsItemDeactivated()
    {
        var context = Context;
        return context.ActiveIdPreviousFrame != 0 && context.ActiveIdPreviousFrame == context.LastItemId && context.ActiveId != context.LastItemId;
    }

    /// <summary>True in the frame the last item stopped being active after it changed its value.</summary>
    public static bool IsItemDeactivatedAfterEdit()
    {
        var context = Context;
        return IsItemDeactivated() && (context.ActiveIdPreviousFrameHasBeenEdited || (context.ActiveId == 0 && context.ActiveIdHasBeenEditedBefore));
    }

    /// <summary>True when the last item changed its value in this frame.</summary>
    public static bool IsItemEdited() => (Context.LastItemStatus & GuiItemStatusFlags.Edited) != 0;

    /// <summary>True when the last item was clicked with the button in this frame.</summary>
    public static bool IsItemClicked(GuiMouseButton button = GuiMouseButton.Left) => IsMouseClicked(button) && IsItemHovered();

    /// <summary>True when the last item is a text field with the keyboard focus.</summary>
    public static bool IsItemFocused() => IsItemActive() && Context.ActiveIdUsingKeyboard;

    /// <summary>True when the last item is not clipped away.</summary>
    public static bool IsItemVisible() => (Context.LastItemStatus & GuiItemStatusFlags.Visible) != 0;

    /// <summary>True when the last item, a tree node, opened or closed in this frame.</summary>
    public static bool IsItemToggledOpen() => (Context.LastItemStatus & GuiItemStatusFlags.ToggledOpen) != 0;

    /// <summary>True when any item is hovered.</summary>
    public static bool IsAnyItemHovered() => Context.HoveredId != 0 || Context.HoveredIdPreviousFrame != 0;

    /// <summary>True when any item is active.</summary>
    public static bool IsAnyItemActive() => Context.ActiveId != 0;

    /// <summary>The top left corner of the last item.</summary>
    public static Vector2 GetItemRectMin() => Context.LastItemRect.Min;

    /// <summary>The bottom right corner of the last item.</summary>
    public static Vector2 GetItemRectMax() => Context.LastItemRect.Max;

    /// <summary>The size of the last item.</summary>
    public static Vector2 GetItemRectSize() => Context.LastItemRect.Size;

    /// <summary>Lets the items that follow overlap the last item and take the mouse from it.</summary>
    public static void SetItemAllowOverlap()
    {
        var context = Context;
        if (context.HoveredId == context.LastItemId)
            context.HoveredIdAllowOverlap = true;
        if (context.ActiveId == context.LastItemId)
            context.ActiveIdAllowOverlap = true;
    }
}
