// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    internal static bool IsWindowContentHoverable(GuiContext context, GuiWindow window, bool ignorePopups = false)
    {
        if (context.HoveredWindow != window)
            return false;
        if (ignorePopups || context.NavWindow is not { } focused)
            return true;
        var focusedRoot = focused.RootWindow;
        if ((!focusedRoot.WasActive && !focusedRoot.Active) || focusedRoot == window.RootWindow || (focusedRoot.Flags & GuiWindowFlags.Popup) == 0)
            return true;
        foreach (var entry in context.OpenPopupStack)
        {
            if (entry.Window == window.RootWindow)
                return true;
        }

        return false;
    }

    private static void UpdateFocusAndPopupsOnClick(GuiContext context)
    {
        var anyClick = false;
        for (var index = 0; index < (int)GuiMouseButton.Middle + 1; ++index)
            anyClick |= context.MouseClicked[index];
        if (!anyClick)
            return;
        ClosePopupsOverWindow(context, context.HoveredWindow);
        if (!context.MouseClicked[0] || context.ActiveId != 0 || context.HoveredId != 0)
            return;
        if (context.HoveredWindow is { } hovered)
        {
            FocusWindow(hovered);
            if ((hovered.Flags & GuiWindowFlags.NoMove) == 0 && (hovered.RootWindow.Flags & GuiWindowFlags.NoMove) == 0)
            {
                context.MovingWindow = hovered;
                SetActiveID(hovered.MoveId, hovered);
                context.ActiveIdClickOffset = context.IO.MousePos - hovered.RootWindow.Pos;
            }
        }
        else if (GetTopMostModal(context) is null)
        {
            FocusWindow(null);
        }
    }

    private static void ClosePopupsOverWindow(GuiContext context, GuiWindow? window)
    {
        var stack = context.OpenPopupStack;
        if (stack.IsEmpty)
            return;
        var keep = 0;
        for (var index = stack.Count - 1; index >= 0; --index)
        {
            var entry = stack[index];
            var openedNow = entry.OpenFrameCount == context.FrameCount;
            var modal = entry.Window is { } popup && (popup.Flags & GuiWindowFlags.Modal) != 0;
            var contains = window is not null && entry.Window is { } open && window.IsChildOf(open);
            if (openedNow || modal || contains)
            {
                keep = index + 1;
                break;
            }
        }

        if (keep < stack.Count)
            ClosePopupToLevel(keep, true);
    }

    private static void ResolveTabFocus(GuiContext context)
    {
        if (context.FocusRequestId == uint.MaxValue)
            context.FocusRequestId = 0;
        if (context.TabFocusSourceId == 0)
            return;
        var ids = context.FocusableIds;
        var source = -1;
        for (var index = 0; index < ids.Count; ++index)
        {
            if (ids[index] == context.TabFocusSourceId)
                source = index;
        }

        if (source >= 0 && ids.Count > 1)
        {
            var target = context.TabFocusBackward ? (source + ids.Count - 1) % ids.Count : (source + 1) % ids.Count;
            context.FocusRequestId = ids[target];
        }

        context.TabFocusSourceId = 0;
    }

    internal static bool RegisterFocusable(uint id)
    {
        var context = Context;
        context.FocusableIds.Add(id);
        if (context.FocusRequestId == 0 || (context.FocusRequestId != id && context.FocusRequestId != uint.MaxValue))
            return false;
        context.FocusRequestId = 0;
        return true;
    }
}
