// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const string DockSpaceViewportName = "##DockSpaceViewport";
    private const string DockSpaceViewportId = "DockSpace";
    private const int DockSpaceViewportStyleVars = 3;
    private const GuiWindowFlags DockedWindowFlags = GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoResize | GuiWindowFlags.NoMove | GuiWindowFlags.NoCollapse;
    private const GuiWindowFlags DockHostFlags = GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoCollapse | GuiWindowFlags.NoScrollbar | GuiWindowFlags.NoScrollWithMouse
        | GuiWindowFlags.NoSavedSettings | GuiWindowFlags.NoDocking | GuiWindowFlags.NoBackground;
    private const GuiWindowFlags DockSpaceViewportFlags = GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoCollapse | GuiWindowFlags.NoResize | GuiWindowFlags.NoMove
        | GuiWindowFlags.NoDocking | GuiWindowFlags.NoBringToFrontOnFocus | GuiWindowFlags.NoSavedSettings | GuiWindowFlags.NoScrollbar | GuiWindowFlags.NoScrollWithMouse;
    private const GuiWindowFlags NotDockableFlags = GuiWindowFlags.ChildWindow | GuiWindowFlags.Popup | GuiWindowFlags.Tooltip | GuiWindowFlags.NoDocking;

    /// <summary>
    /// A dock space with the id in the current window: an area that windows can be docked into by dragging them over it, split into nodes with draggable
    /// separators. A size component of 0 takes the remaining space. Call it every frame, before or after the windows that are docked into it.
    /// Docking needs <see cref="GuiConfigFlags.DockingEnable"/> to drag windows; <see cref="DockBuilderDockWindow"/> docks without it. Returns the id.
    /// </summary>
    public static uint DockSpace(uint id, Vector2 size = default, GuiDockNodeFlags flags = GuiDockNodeFlags.None)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        var node = GetOrCreateDockNode(context, id);
        if (!node.IsDockSpace)
        {
            node.IsDockSpace = true;
            if (node.IsLeaf && FindCentralNode(node) is null)
                node.IsCentralNode = true;
        }

        (node.Flags, node.HostWindow, node.HostWindowId, node.LastFrameAlive) = (flags, window, window.ID, context.FrameCount);
        if ((flags & GuiDockNodeFlags.KeepAliveOnly) != 0 || window.SkipItems)
            return id;
        var area = CalcItemSize(size, GetContentRegionAvail().X, GetContentRegionAvail().Y);
        var rect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + new Vector2(float.Floor(area.X), float.Floor(area.Y)));
        UpdateDockTree(context, node, rect);
        if ((flags & GuiDockNodeFlags.PassthruCentralNode) != 0 && FindCentralNode(node) is { } central && central.CountVisibleWindows(context.FrameCount) == 0)
            window.HitTestHole = central.Rect;
        ItemSize(rect.Size);
        ItemAdd(rect, 0);
        return id;
    }

    /// <summary>A dock space that covers the display below the main menu bar, behind all windows; returns its id.</summary>
    public static uint DockSpaceOverViewport(GuiDockNodeFlags flags = GuiDockNodeFlags.None)
    {
        var context = Context;
        var top = context.MainMenuBarFrame >= context.FrameCount - 1 ? context.MainMenuBarHeight : 0;
        SetNextWindowPos(new Vector2(0, top));
        SetNextWindowSize(new Vector2(context.IO.DisplaySize.X, float.Max(1, context.IO.DisplaySize.Y - top)));
        PushStyleVar(GuiStyleVar.WindowRounding, 0);
        PushStyleVar(GuiStyleVar.WindowBorderSize, 0);
        PushStyleVar(GuiStyleVar.WindowPadding, Vector2.Zero);
        var windowFlags = DockSpaceViewportFlags | ((flags & GuiDockNodeFlags.PassthruCentralNode) != 0 ? GuiWindowFlags.NoBackground : GuiWindowFlags.None);
        Begin(DockSpaceViewportName, windowFlags);
        PopStyleVar(DockSpaceViewportStyleVars);
        var id = DockSpace(GetID(DockSpaceViewportId), Vector2.Zero, flags);
        End();
        return id;
    }

    /// <summary>Docks the next window into the node with the id, for example a node of <see cref="DockSpace"/>.</summary>
    public static void SetNextWindowDockID(uint dockId, GuiCond cond = GuiCond.Always)
    {
        ref var next = ref Context.NextWindowData;
        (next.DockId, next.DockCond) = (dockId, cond == GuiCond.None ? GuiCond.Always : cond);
    }

    /// <summary>The id of the dock node of the current window; 0 when it is not docked.</summary>
    public static uint GetWindowDockID() => CurrentWindow.DockNode?.Id ?? 0;

    /// <summary>True when the current window is docked.</summary>
    public static bool IsWindowDocked() => CurrentWindow.DockIsActive;

    internal static bool IsDockingEnabled(GuiContext context) => (context.IO.ConfigFlags & GuiConfigFlags.DockingEnable) != 0;

    internal static bool IsDockableWindow(GuiWindow window, GuiWindowFlags flags) => (flags & NotDockableFlags) == 0 && !window.IsDockHost;

    private static void BeginDocking(GuiContext context, GuiWindow window, ref GuiWindowFlags flags, in GuiNextWindowData next)
    {
        window.DockIsActive = false;
        window.DockHostWindow = null;
        if (!IsDockableWindow(window, flags))
            return;
        if (next.DockCond != GuiCond.None && IsConditionAllowed(window.SetWindowPosAllowFlags | GuiCond.Always, next.DockCond, window.Appearing))
        {
            if (next.DockId == 0)
                UndockWindow(context, window);
            else
                window.DockId = next.DockId;
        }

        if (window.DockNode is null && window.DockId != 0)
        {
            if (FindDockNode(context, window.DockId) is { } target)
                AddWindowToDockNode(context, window, target, false);
            else
                window.DockId = 0;
        }

        if (window.DockNode is not { } node)
            return;
        var root = node.Root;
        if (!root.IsDockSpace && root.LastFrameActive != context.FrameCount)
            BeginFloatingDockHost(context, root);
        var alive = root.IsDockSpace ? root.LastFrameAlive >= context.FrameCount - 1 && (root.Flags & GuiDockNodeFlags.KeepAliveOnly) == 0 : root.HostWindow is not null;
        if (!alive)
            return;
        window.DockIsActive = true;
        window.DockHostWindow = root.HostWindow;
        root.HostWindow?.DockedWindows.Add(window);
        flags |= DockedWindowFlags;
        window.Pos = node.Pos + new Vector2(0, node.TabBarHeight);
        window.SizeFull = new Vector2(float.Max(1, node.Size.X), float.Max(1, node.Size.Y - node.TabBarHeight));
        (window.AutoFitFramesX, window.AutoFitFramesY, window.Collapsed) = (0, 0, false);
    }

    private static void EndDockingSetup(GuiContext context, GuiWindow window, ref bool open)
    {
        if (!window.DockIsActive || window.DockNode is not { } node)
            return;
        if (window.DockTabWantClose)
        {
            window.DockTabWantClose = false;
            open = false;
        }

        if (node.SelectedTabId == window.ID && node.LastFrameActive >= context.FrameCount - 1)
            return;
        (window.Hidden, window.SkipItems) = (true, true);
    }

    private static void BeginFloatingDockHost(GuiContext context, GuiDockNode root)
    {
        var backup = context.NextWindowData;
        context.NextWindowData.Clear();
        root.LastFrameActive = context.FrameCount;
        if (root.CountVisibleWindowsInTree(context.FrameCount) == 0)
        {
            root.HostWindow = null;
            context.NextWindowData = backup;
            return;
        }

        SetNextWindowPos(root.Pos, GuiCond.Appearing);
        SetNextWindowSize(root.Size, GuiCond.Appearing);
        PushStyleVar(GuiStyleVar.WindowPadding, Vector2.Zero);
        var name = GetDockHostName(root);
        var open = true;
        BeginCore(name, HashString(name, 0), false, ref open, DockHostFlags);
        PopStyleVar();
        var host = context.CurrentWindow!;
        host.IsDockHost = true;
        (root.HostWindow, root.HostWindowId, root.Pos, root.Size) = (host, host.ID, host.Pos, host.SizeFull);
        if (!host.Collapsed)
            UpdateDockTree(context, root, new GuiRect(host.Pos, host.Pos + host.SizeFull));
        EndCore(context);
        context.NextWindowData = backup;
    }
}
