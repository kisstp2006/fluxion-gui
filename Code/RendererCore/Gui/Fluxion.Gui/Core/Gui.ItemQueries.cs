// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>True when the mouse is over the last item and nothing blocks it, see <see cref="GuiHoveredFlags"/>.</summary>
    public static bool IsItemHovered(GuiHoveredFlags flags = GuiHoveredFlags.None)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (context.NavHighlightItemUnderNav && context.NavCursorVisible && context.NavId != 0 && (flags & GuiHoveredFlags.NoNavOverride) == 0)
        {
            if (context.NavId != context.LastItemId || (context.DisabledStackSize > 0 && (flags & GuiHoveredFlags.AllowWhenDisabled) == 0))
                return false;
            if ((flags & GuiHoveredFlags.ForTooltip) != 0)
                flags |= context.Style.HoverFlagsForTooltipNav;
            return ApplyHoverDelay(context, window, flags);
        }

        if ((context.LastItemStatus & GuiItemStatusFlags.HoveredRect) == 0)
            return false;
        if ((flags & GuiHoveredFlags.ForTooltip) != 0)
            flags |= context.Style.HoverFlagsForTooltipMouse;
        if ((flags & GuiHoveredFlags.AllowWhenOverlappedByWindow) == 0)
        {
            if (context.HoveredWindow != window && !(context.HoveredWindow is { } hovered && hovered.IsChildOf(window) && context.LastItemId != 0 && context.LastItemId == hovered.ID))
                return false;
            if (!IsWindowContentHoverable(context, context.HoveredWindow!, (flags & GuiHoveredFlags.AllowWhenBlockedByPopup) != 0))
                return false;
        }

        var id = context.LastItemId;
        if ((flags & GuiHoveredFlags.AllowWhenBlockedByActiveItem) == 0 && context.ActiveId != 0 && context.ActiveId != id && !context.ActiveIdAllowOverlap && context.ActiveId != window.MoveId)
            return false;

        if ((flags & GuiHoveredFlags.AllowWhenOverlappedByItem) == 0 && id != 0
            && ((context.HoveredId != 0 && context.HoveredId != id && !context.HoveredIdAllowOverlap) || (context.LastItemAllowOverlap && context.HoveredIdPreviousFrame != id)))
            return false;
        if ((flags & GuiHoveredFlags.AllowWhenDisabled) == 0 && context.DisabledStackSize > 0)
            return false;
        return ApplyHoverDelay(context, window, flags);
    }

    /// <summary>The waits of <see cref="GuiHoveredFlags.Stationary"/>, <see cref="GuiHoveredFlags.DelayShort"/> and <see cref="GuiHoveredFlags.DelayNormal"/> for the hovered last item.</summary>
    private static bool ApplyHoverDelay(GuiContext context, GuiWindow window, GuiHoveredFlags flags)
    {
        const GuiHoveredFlags waits = GuiHoveredFlags.Stationary | GuiHoveredFlags.DelayShort | GuiHoveredFlags.DelayNormal;
        if ((flags & waits) == 0 || (flags & GuiHoveredFlags.DelayNone) != 0 && (flags & GuiHoveredFlags.Stationary) == 0)
            return true;
        var id = context.LastItemId;
        var delayId = id != 0 ? id : HashInt((int)context.LastItemRect.Min.X, HashInt((int)context.LastItemRect.Min.Y, window.ID));
        context.HoverDelayId = delayId;
        if ((flags & GuiHoveredFlags.Stationary) != 0 && context.HoverItemUnlockedStationaryId != delayId)
        {
            if (context.MouseStationaryTimer < context.Style.HoverStationaryDelay)
                return false;
            context.HoverItemUnlockedStationaryId = delayId;
        }

        if ((flags & GuiHoveredFlags.DelayNone) != 0)
            return true;
        var delay = (flags & GuiHoveredFlags.DelayNormal) != 0 ? context.Style.HoverDelayNormal : (flags & GuiHoveredFlags.DelayShort) != 0 ? context.Style.HoverDelayShort : 0;
        if ((flags & GuiHoveredFlags.NoSharedDelay) == 0 && context.HoverDelaySharedTimer > 0)
            return true;
        var passed = context.HoverDelayIdPreviousFrame == delayId && context.HoverDelayTimer >= delay;
        if (passed)
            context.HoverDelaySharedId = delayId;
        return passed;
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

    /// <summary>True when the last item has the keyboard focus: it was clicked, navigated to or is being typed into.</summary>
    public static bool IsItemFocused()
    {
        var context = Context;
        return (context.NavId != 0 && context.NavId == context.LastItemId && context.NavWindow == context.CurrentWindow) || (IsItemActive() && context.ActiveIdUsingKeyboard);
    }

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

    /// <summary>
    /// Lets items submitted after the next item overlap it and take the mouse from it; the next item is then only hovered when it was hovered in the
    /// last frame, so the item on top wins.
    /// </summary>
    public static void SetNextItemAllowOverlap() => Context.NextItemData.AllowOverlap = true;

    /// <summary>Lets the items that follow overlap the last item and take the mouse from it; prefer <see cref="SetNextItemAllowOverlap"/>.</summary>
    public static void SetItemAllowOverlap()
    {
        var context = Context;
        if (context.HoveredId == context.LastItemId)
            context.HoveredIdAllowOverlap = true;
        if (context.ActiveId == context.LastItemId)
            context.ActiveIdAllowOverlap = true;
    }
}
