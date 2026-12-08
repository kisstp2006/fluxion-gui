// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const GuiPopupFlags PopupButtonMask = GuiPopupFlags.MouseButtonRight | GuiPopupFlags.MouseButtonMiddle;
    private const GuiWindowFlags PopupWindowFlags = GuiWindowFlags.AlwaysAutoResize | GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoSavedSettings | GuiWindowFlags.NoMove;
    private const string WindowContextId = "window_context";
    private const string VoidContextId = "void_context";

    /// <summary>Opens the popup with the id; the popup shows while <see cref="BeginPopup"/> is called every frame, until it is closed.</summary>
    public static void OpenPopup(string strId, GuiPopupFlags flags = GuiPopupFlags.MouseButtonLeft) => OpenPopupEx(CurrentWindow.GetID(strId), flags);

    /// <summary>Opens the popup with an id from <see cref="GetID(string)"/>.</summary>
    public static void OpenPopup(uint id, GuiPopupFlags flags = GuiPopupFlags.MouseButtonLeft) => OpenPopupEx(id, flags);

    /// <summary>Opens the popup when the last item is released with the mouse button of the flags, the right one by default.</summary>
    public static void OpenPopupOnItemClick(string? strId = null, GuiPopupFlags flags = GuiPopupFlags.MouseButtonRight)
    {
        var context = Context;
        if (IsMouseReleased(GetPopupButton(flags)) && IsItemHovered(GuiHoveredFlags.AllowWhenBlockedByPopup))
            OpenPopupEx(strId is null ? context.LastItemId : CurrentWindow.GetID(strId), flags);
    }

    /// <summary>True when the popup with the id is open at the current level of popups.</summary>
    public static bool IsPopupOpen(string strId) => IsPopupOpenAtLevel(Context, CurrentWindow.GetID(strId));

    /// <summary>Begins the popup with the id when it is open; returns false otherwise. Call <see cref="EndPopup"/> only when it returned true.</summary>
    public static bool BeginPopup(string strId, GuiWindowFlags flags = GuiWindowFlags.None) => BeginPopupEx(CurrentWindow.GetID(strId), flags | PopupWindowFlags);

    /// <summary>Begins a modal popup with a title bar that blocks all other windows; returns false when it is not open.</summary>
    public static bool BeginPopupModal(string name, GuiWindowFlags flags = GuiWindowFlags.None)
    {
        var open = true;
        return BeginPopupModalCore(name, false, ref open, flags);
    }

    /// <summary>Begins a modal popup with a close button that sets <paramref name="open"/> to false and closes the popup.</summary>
    public static bool BeginPopupModal(string name, ref bool open, GuiWindowFlags flags = GuiWindowFlags.None) => BeginPopupModalCore(name, true, ref open, flags);

    /// <summary>Ends the popup of a <see cref="BeginPopup"/> that returned true.</summary>
    public static void EndPopup()
    {
        var context = Context;
        if (context.CurrentWindow is { } window && (window.Flags & GuiWindowFlags.Popup) != 0)
            EndCore(context);
    }

    /// <summary>Closes the popup that is being declared, and the menus it belongs to.</summary>
    public static void CloseCurrentPopup()
    {
        var context = Context;
        var level = context.BeginPopupStack.Count - 1;
        if (level < 0 || level >= context.OpenPopupStack.Count || context.BeginPopupStack[level].PopupId != context.OpenPopupStack[level].PopupId)
            return;
        while (level > 0)
        {
            var popup = context.OpenPopupStack[level].Window;
            var parent = context.OpenPopupStack[level - 1].Window;
            if (popup is null || (popup.Flags & GuiWindowFlags.ChildMenu) == 0 || parent is null || (parent.Flags & GuiWindowFlags.MenuBar) != 0)
                break;
            --level;
        }

        ClosePopupToLevel(level, true);
    }

    /// <summary>Begins a popup that opens when the last item is released with the mouse button, the right one by default.</summary>
    public static bool BeginPopupContextItem(string? strId = null, GuiPopupFlags flags = GuiPopupFlags.MouseButtonRight)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var id = strId is null ? context.LastItemId : window.GetID(strId);
        if (id == 0)
            return false;
        if (IsMouseReleased(GetPopupButton(flags)) && IsItemHovered(GuiHoveredFlags.AllowWhenBlockedByPopup))
            OpenPopupEx(id, flags);
        return BeginPopupEx(id, PopupWindowFlags);
    }

    /// <summary>Begins a popup that opens when the current window is released over with the mouse button.</summary>
    public static bool BeginPopupContextWindow(string? strId = null, GuiPopupFlags flags = GuiPopupFlags.MouseButtonRight)
    {
        var window = CurrentWindow;
        var id = window.GetID(strId ?? WindowContextId);
        if (IsMouseReleased(GetPopupButton(flags)) && IsWindowHovered(GuiHoveredFlags.AllowWhenBlockedByPopup)
            && ((flags & GuiPopupFlags.NoOpenOverItems) == 0 || !IsAnyItemHovered()))
        {
            OpenPopupEx(id, flags);
        }

        return BeginPopupEx(id, PopupWindowFlags);
    }

    /// <summary>Begins a popup that opens when the mouse button is released over no window.</summary>
    public static bool BeginPopupContextVoid(string? strId = null, GuiPopupFlags flags = GuiPopupFlags.MouseButtonRight)
    {
        var context = Context;
        var id = CurrentWindow.GetID(strId ?? VoidContextId);
        if (IsMouseReleased(GetPopupButton(flags)) && context.HoveredWindow is null)
            OpenPopupEx(id, flags);
        return BeginPopupEx(id, PopupWindowFlags);
    }

    internal static void OpenPopupEx(uint id, GuiPopupFlags flags)
    {
        var context = Context;
        var parent = context.CurrentWindow!;
        var level = context.BeginPopupStack.Count;
        var stack = context.OpenPopupStack;
        if ((flags & GuiPopupFlags.NoOpenOverExistingPopup) != 0 && stack.Count > level)
            return;
        var data = new GuiPopupData
        {
            PopupId = id,
            BackupNavWindow = context.NavWindow,
            SourceWindow = parent,
            OpenFrameCount = context.FrameCount,
            OpenParentId = parent.IDStack.Last(),
            OpenPopupPos = context.IO.MousePos,
            OpenMousePos = context.IO.MousePos,
        };
        if (!IsMousePosValid(data.OpenPopupPos))
            data.OpenPopupPos = context.LastItemRect.Max;
        if (stack.Count <= level)
        {
            stack.Add(data);
            return;
        }

        ref var existing = ref stack[level];
        if (existing.PopupId == id && existing.OpenFrameCount >= context.FrameCount - 1)
        {
            existing.OpenFrameCount = context.FrameCount;
            return;
        }

        ClosePopupToLevel(level, false);
        stack.Add(data);
    }

    internal static bool BeginPopupEx(uint id, GuiWindowFlags flags)
    {
        var context = Context;
        if (!IsPopupOpenAtLevel(context, id))
        {
            context.NextWindowData.Clear();
            return false;
        }

        var name = GetPopupName(context, id);
        var open = true;
        var visible = BeginCore(name, HashString(name, 0), false, ref open, flags | GuiWindowFlags.Popup);
        if (!visible)
            EndPopup();
        return visible;
    }

    internal static bool IsPopupOpenAtLevel(GuiContext context, uint id) =>
        context.OpenPopupStack.Count > context.BeginPopupStack.Count && context.OpenPopupStack[context.BeginPopupStack.Count].PopupId == id;

    internal static void ClosePopupToLevel(int remaining, bool restoreFocus)
    {
        var context = Context;
        var stack = context.OpenPopupStack;
        if (remaining < 0 || remaining >= stack.Count)
            return;
        var focus = stack[remaining].SourceWindow;
        stack.SetCount(remaining);
        if (restoreFocus && focus is not null && (focus.Active || focus.WasActive))
            FocusWindow(focus);
    }

    internal static string GetPopupName(GuiContext context, uint id)
    {
        if (context.PopupNames.TryGetValue(id, out var name))
            return name;
        name = $"##Popup_{id:X8}";
        context.PopupNames[id] = name;
        return name;
    }

    private static bool BeginPopupModalCore(string name, bool hasClose, ref bool open, GuiWindowFlags flags)
    {
        var context = Context;
        var id = CurrentWindow.GetID(name);
        if (!IsPopupOpenAtLevel(context, id))
        {
            context.NextWindowData.Clear();
            return false;
        }

        if (context.NextWindowData.PosCond == GuiCond.None)
            SetNextWindowPos(context.IO.DisplaySize * Half, GuiCond.Appearing, new Vector2(Half));
        flags |= GuiWindowFlags.Popup | GuiWindowFlags.Modal | GuiWindowFlags.NoCollapse | GuiWindowFlags.NoSavedSettings;
        var visible = BeginCore(name, HashLabel(name, 0), hasClose, ref open, flags);
        var level = context.BeginPopupStack.Count - 1;
        if (visible && open)
            return true;
        EndPopup();
        if (!open)
            ClosePopupToLevel(level, true);
        return false;
    }

    private static GuiMouseButton GetPopupButton(GuiPopupFlags flags) => (GuiMouseButton)(int)(flags & PopupButtonMask);
}
