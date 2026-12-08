// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>True when the current window has the focus, see <see cref="GuiFocusedFlags"/>.</summary>
    public static bool IsWindowFocused(GuiFocusedFlags flags = GuiFocusedFlags.None)
    {
        var context = Context;
        var focused = context.NavWindow;
        if ((flags & GuiFocusedFlags.AnyWindow) != 0)
            return focused is not null;
        if (focused is null || context.CurrentWindow is not { } window)
            return false;
        if ((flags & GuiFocusedFlags.RootWindow) != 0)
            window = window.RootWindow;
        return (flags & GuiFocusedFlags.ChildWindows) != 0 ? focused.IsChildOf(window) : focused == window;
    }

    /// <summary>True when the mouse is over the current window and nothing blocks it, see <see cref="GuiHoveredFlags"/>.</summary>
    public static bool IsWindowHovered(GuiHoveredFlags flags = GuiHoveredFlags.None)
    {
        var context = Context;
        var hovered = context.HoveredWindow;
        if (hovered is null)
            return false;
        if ((flags & GuiHoveredFlags.AnyWindow) == 0)
        {
            var window = context.CurrentWindow!;
            if ((flags & GuiHoveredFlags.RootWindow) != 0)
                window = window.RootWindow;
            var match = (flags & GuiHoveredFlags.ChildWindows) != 0 ? hovered.IsChildOf(window) : hovered == window;
            if (!match)
                return false;
        }

        return (flags & GuiHoveredFlags.AllowWhenBlockedByActiveItem) != 0 || context.ActiveId == 0 || context.ActiveIdAllowOverlap || context.ActiveId == hovered.MoveId;
    }

    /// <summary>Gives the focus to the current window and moves it in front.</summary>
    public static void SetWindowFocus() => FocusWindow(CurrentWindow);

    /// <summary>Gives the focus to the next window that begins.</summary>
    public static void SetNextWindowFocus() => Context.NextWindowData.HasFocus = true;

    /// <summary>Gives the keyboard focus to the next item of the current window; a text field, drag or slider also starts typing.</summary>
    public static void SetKeyboardFocusHere()
    {
        var context = Context;
        context.FocusRequestId = uint.MaxValue;
        context.FocusRequestWindow = context.CurrentWindow;
    }

    internal static void SetActiveID(uint id, GuiWindow? window)
    {
        var context = Context;
        context.ActiveIdJustActivated = context.ActiveId != id;
        if (context.ActiveIdJustActivated)
        {
            context.ActiveIdHasBeenEditedBefore = false;
            context.ActiveIdHasBeenPressedBefore = false;
            context.ActiveIdUsingNavDirMask = 0;
            context.ActiveIdUsingTab = false;
            context.ActiveIdSource = id != 0 ? GuiInputSource.Mouse : GuiInputSource.None;
        }

        context.ActiveId = id;
        context.ActiveIdWindow = window;
        context.ActiveIdAllowOverlap = false;
        context.ActiveIdUsingKeyboard = false;
        if (id != 0)
        {
            context.LastActiveId = id;
            context.ActiveIdIsAlive = id;
        }
    }

    internal static void ClearActiveID() => SetActiveID(0, null);

    internal static void SetHoveredID(uint id)
    {
        var context = Context;
        context.HoveredId = id;
        context.HoveredIdAllowOverlap = false;
    }

    internal static void KeepAliveID(uint id)
    {
        var context = Context;
        if (context.ActiveId == id)
            context.ActiveIdIsAlive = id;
    }

    internal static void MarkItemEdited(uint id)
    {
        var context = Context;
        if (context.ActiveId == id || context.ActiveId == 0)
        {
            context.ActiveIdHasBeenEditedThisFrame = true;
            context.ActiveIdHasBeenEditedBefore = true;
        }

        context.LastItemStatus |= GuiItemStatusFlags.Edited;
    }

    internal static void FocusWindow(GuiWindow? window)
    {
        var context = Context;
        if (context.NavWindow != window && context.ActiveId != 0 && context.ActiveIdWindow is { } activeWindow && activeWindow != window && context.MovingWindow is null)
            ClearActiveID();
        if (context.NavWindow != window)
        {
            context.NavWindow = window;
            context.NavFocusScopeId = window?.ID ?? 0;
            context.NavId = window?.NavLastIds[(int)GuiNavLayer.Main] ?? 0;
            context.NavLayer = GuiNavLayer.Main;
            context.NavIdIsAlive = false;
        }

        if (window is null)
            return;
        if (window.RootWindow.DockNode is { } node && window.RootWindow.DockIsActive)
            node.SelectedTabId = window.RootWindow.ID;
        var root = window.RootWindowDockTree;
        if ((root.Flags & GuiWindowFlags.NoBringToFrontOnFocus) == 0)
            BringWindowToDisplayFront(context, root);
    }

    internal static void BringWindowToDisplayFront(GuiContext context, GuiWindow window)
    {
        var windows = context.Windows;
        if (windows.Last() == window)
            return;
        for (var index = 0; index < windows.Count; ++index)
        {
            if (windows[index] != window)
                continue;
            windows.RemoveAt(index);
            windows.Add(window);
            return;
        }
    }

    internal static GuiWindow? GetTopMostModal(GuiContext context)
    {
        for (var index = context.OpenPopupStack.Count - 1; index >= 0; --index)
        {
            if (context.OpenPopupStack[index].Window is { } popup && (popup.Flags & GuiWindowFlags.Modal) != 0 && (popup.Active || popup.WasActive))
                return popup;
        }

        return null;
    }

    private static void UpdateMovingWindow(GuiContext context)
    {
        if (context.MovingWindow is not { } moving)
            return;
        KeepAliveID(context.ActiveId);
        var root = moving.RootWindow;
        if (context.IO.MouseDown[0] && context.ActiveId == moving.MoveId && IsMousePosValid(context.IO.MousePos))
        {
            var position = context.IO.MousePos - context.ActiveIdClickOffset;
            var moved = new Vector2(float.Floor(position.X), float.Floor(position.Y));
            if (moved != root.Pos)
                MarkIniSettingsDirty(root);
            root.Pos = moved;
            FocusWindow(moving);
            return;
        }

        if (context.ActiveId == moving.MoveId)
        {
            ClearActiveID();
            TryDockOnRelease(context, moving);
        }

        context.MovingWindow = null;
    }

    private static void UpdateHoveredWindowAndCaptureFlags(GuiContext context)
    {
        var io = context.IO;
        context.HoveredWindow = context.MovingWindow ?? FindHoveredWindow(context);
        var modal = GetTopMostModal(context);
        if (modal is not null && context.HoveredWindow is { } hovered && !hovered.IsChildOf(modal) && !IsInPopupChainAbove(context, hovered, modal))
            context.HoveredWindow = null;
        var anyOwned = false;
        for (var index = 0; index < io.MouseDown.Length; ++index)
        {
            if (context.MouseClicked[index])
                context.MouseDownOwned[index] = context.HoveredWindow is not null || !context.OpenPopupStack.IsEmpty;
            anyOwned |= io.MouseDown[index] && context.MouseDownOwned[index];
        }

        var anyDown = false;
        foreach (var down in io.MouseDown)
            anyDown |= down;
        io.WantCaptureMouse = (context.HoveredWindow is not null && (!anyDown || anyOwned)) || anyOwned || !context.OpenPopupStack.IsEmpty || context.ActiveId != 0;
        io.WantCaptureKeyboard = (context.ActiveId != 0 && context.ActiveIdUsingKeyboard) || (io.NavActive && IsNavKeyboardActive(io)) || context.NavWindowingTarget is not null;
        io.WantTextInput = context.ActiveId != 0 && context.ActiveIdUsingKeyboard;
    }

    private static bool IsInPopupChainAbove(GuiContext context, GuiWindow window, GuiWindow modal)
    {
        var above = false;
        foreach (var popup in context.OpenPopupStack)
        {
            if (popup.Window == modal)
                above = true;
            else if (above && popup.Window is { } open && window.IsChildOf(open))
                return true;
        }

        return false;
    }

    private static GuiWindow? FindHoveredWindow(GuiContext context)
    {
        var mouse = context.IO.MousePos;
        if (!IsMousePosValid(mouse))
            return null;
        for (var index = context.Windows.Count - 1; index >= 0; --index)
        {
            var window = context.Windows[index];
            if (!IsHoverableRoot(window, mouse))
                continue;
            if (GetLayer(window) == GetFrontLayer(context, mouse))
                return FindHoveredDocked(window, mouse);
        }

        return null;
    }

    private static int GetFrontLayer(GuiContext context, Vector2 mouse)
    {
        var front = 0;
        foreach (var window in context.Windows)
        {
            if (IsHoverableRoot(window, mouse))
                front = int.Max(front, GetLayer(window));
        }

        return front;
    }

    private static bool IsHoverableRoot(GuiWindow window, Vector2 mouse) =>
        window.ParentWindow is null && !window.DockIsActive && window.Active && !window.Hidden && (window.Flags & GuiWindowFlags.NoMouseInputs) == 0
        && window.OuterRectClipped.Contains(mouse) && !window.HitTestHole.Contains(mouse);

    private static GuiWindow FindHoveredDocked(GuiWindow host, Vector2 mouse)
    {
        if (host.IsDockHost && (host.Flags & GuiWindowFlags.NoResize) == 0)
        {
            var corner = host.Pos + host.Size;
            if (new GuiRect(corner - new Vector2(GetResizeGripSize(Context, host)), corner).Contains(mouse))
                return host;
        }

        foreach (var docked in host.DockedWindows)
        {
            if (docked.Active && !docked.Hidden && (docked.Flags & GuiWindowFlags.NoMouseInputs) == 0 && docked.OuterRectClipped.Contains(mouse))
                return FindHoveredDocked(docked, mouse);
        }

        return FindHoveredChild(host, mouse);
    }

    private static GuiWindow FindHoveredChild(GuiWindow window, Vector2 mouse)
    {
        for (var index = window.ChildWindows.Count - 1; index >= 0; --index)
        {
            var child = window.ChildWindows[index];
            if (child.Active && !child.Hidden && (child.Flags & GuiWindowFlags.NoMouseInputs) == 0 && child.OuterRectClipped.Contains(mouse))
                return FindHoveredChild(child, mouse);
        }

        return window;
    }
}
