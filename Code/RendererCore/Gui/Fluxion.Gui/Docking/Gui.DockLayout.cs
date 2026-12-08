// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float DockSeparatorSize = 2;
    private const float DockSeparatorHitExtra = 2;
    private const float DockMinNodeSizeInFonts = 4;
    private const string DockSplitId = "#SPLIT";

    internal static void UpdateDockTree(GuiContext context, GuiDockNode node, GuiRect rect)
    {
        var appearing = node.LastFrameActive < context.FrameCount - 1;
        (node.Pos, node.Size, node.LastFrameActive) = (rect.Min, rect.Size, context.FrameCount);
        if (node.IsLeaf)
        {
            UpdateDockLeaf(context, node, appearing);
            return;
        }

        var horizontal = node.Split == GuiDockSplit.Horizontal;
        var available = float.Max(0, (horizontal ? rect.Width : rect.Height) - DockSeparatorSize);
        var minimum = float.Min(context.FontSize * DockMinNodeSizeInFonts, available * Half);
        var origin = horizontal ? rect.Min.X : rect.Min.Y;
        var firstSize = float.Floor(float.Clamp(available * node.SplitRatio, minimum, available - minimum));
        var separator = MakeDockSeparator(rect, horizontal, origin + firstSize);
        if (UpdateDockSeparator(context, node, separator, horizontal, origin, available, minimum, out var dragged))
            separator = MakeDockSeparator(rect, horizontal, origin + dragged);

        var firstRect = horizontal ? new GuiRect(rect.Min, new Vector2(separator.Min.X, rect.Max.Y)) : new GuiRect(rect.Min, new Vector2(rect.Max.X, separator.Min.Y));
        var secondRect = horizontal ? new GuiRect(new Vector2(separator.Max.X, rect.Min.Y), rect.Max) : new GuiRect(new Vector2(rect.Min.X, separator.Max.Y), rect.Max);
        UpdateDockTree(context, node.First!, firstRect);
        UpdateDockTree(context, node.Second!, secondRect);
    }

    private static bool UpdateDockSeparator(GuiContext context, GuiDockNode node, GuiRect separator, bool horizontal, float origin, float available, float minimum, out float firstSize)
    {
        firstSize = 0;
        var window = context.CurrentWindow!;
        var color = GuiCol.Separator;
        var changed = false;
        if ((node.Root.Flags & GuiDockNodeFlags.NoResize) == 0)
        {
            var id = HashString(DockSplitId, node.Id);
            var hit = separator;
            hit.Expand(horizontal ? new Vector2(DockSeparatorHitExtra, 0) : new Vector2(0, DockSeparatorHitExtra));
            ItemAdd(hit, id);
            ButtonBehavior(hit, id, out var hovered, out var held, GuiButtonFlags.PressedOnClick | GuiButtonFlags.NoFocusOnClick);
            if (hovered || held)
                context.MouseCursor = horizontal ? GuiMouseCursor.ResizeEW : GuiMouseCursor.ResizeNS;
            color = held ? GuiCol.SeparatorActive : hovered ? GuiCol.SeparatorHovered : GuiCol.Separator;
            if (held)
            {
                var mouse = horizontal ? context.IO.MousePos.X : context.IO.MousePos.Y;
                var start = horizontal ? separator.Min.X : separator.Min.Y;
                if (context.ActiveIdJustActivated)
                    context.ActiveIdClickOffset = new Vector2(mouse - start, 0);
                firstSize = float.Floor(float.Clamp(mouse - context.ActiveIdClickOffset.X - origin, minimum, available - minimum));
                var ratio = available > 0 ? firstSize / available : Half;
                if (ratio != node.SplitRatio)
                {
                    node.SplitRatio = ratio;
                    MarkIniSettingsDirty();
                }

                changed = true;
            }
        }

        if (changed)
            separator = MakeDockSeparator(separator, horizontal, origin + firstSize);
        window.DrawList.AddRectFilled(separator.Min, separator.Max, GetColorU32(color));
        return changed;
    }

    private static GuiRect MakeDockSeparator(GuiRect area, bool horizontal, float start) =>
        horizontal ? new GuiRect(start, area.Min.Y, start + DockSeparatorSize, area.Max.Y) : new GuiRect(area.Min.X, start, area.Max.X, start + DockSeparatorSize);

    private static void UpdateDockLeaf(GuiContext context, GuiDockNode node, bool appearing)
    {
        var frame = context.FrameCount;
        var root = node.Root;
        var visible = node.CountVisibleWindows(frame);
        node.IsFocused = context.NavWindow is { } focused && focused.RootWindow.DockNode == node;
        if (visible == 0)
        {
            node.TabBarHeight = 0;
            var passthrough = node.IsCentralNode && (root.Flags & GuiDockNodeFlags.PassthruCentralNode) != 0;
            if (root.IsDockSpace && !passthrough)
                context.CurrentWindow!.DrawList.AddRectFilled(node.Pos, node.Pos + node.Size, GetColorU32(GuiCol.DockingEmptyBg));
            return;
        }

        if (!IsSelectedTabVisible(node, frame, appearing))
        {
            foreach (var window in node.Windows)
            {
                if (!node.IsVisibleTab(window, frame))
                    continue;
                node.SelectedTabId = window.ID;
                break;
            }
        }

        var hideTabBar = (root.Flags & GuiDockNodeFlags.AutoHideTabBar) != 0 && visible == 1;
        node.TabBarHeight = hideTabBar ? 0 : GetFrameHeight();
        if (!hideTabBar)
            DockTabBar(context, node);
    }

    private static bool IsSelectedTabVisible(GuiDockNode node, int frame, bool appearing)
    {
        foreach (var window in node.Windows)
        {
            if (window.ID == node.SelectedTabId)
                return node.IsVisibleTab(window, frame);
        }

        return appearing && node.SelectedTabId != 0;
    }
}
