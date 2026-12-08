// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float DockBoxSizeInFonts = 2;
    private const float DockBoxGapFraction = 0.25f;
    private const float DockInnerSplitRatio = 0.5f;
    private const float DockOuterSplitRatio = 0.25f;
    private const float DockBoxAlpha = 0.6f;
    private const float DockPreviewAlpha = 0.5f;
    private const GuiWindowFlags DockTargetExcludedFlags = GuiWindowFlags.Popup | GuiWindowFlags.Tooltip | GuiWindowFlags.NoMouseInputs;

    private static readonly GuiDir[] s_dockDirections = [GuiDir.Left, GuiDir.Right, GuiDir.Up, GuiDir.Down];

    private static void UpdateDockingDrag(GuiContext context)
    {
        context.DockTarget.Clear();
        if (context.MovingWindow is not { } moving || !context.IO.MouseDown[0])
            return;
        context.DockTarget = FindDockTarget(context, moving, context.IO.MousePos);
        if (context.DockTarget.Node is not null || context.DockTarget.Window is not null)
            DrawDockTargets(context, context.DockTarget);
    }

    private static bool TryDockOnRelease(GuiContext context, GuiWindow moving)
    {
        var target = FindDockTarget(context, moving, context.IO.MousePos);
        context.DockTarget.Clear();
        if (!target.IsValid)
            return false;
        DockWindowAtTarget(context, moving, target);
        return true;
    }

    private static GuiDockTarget FindDockTarget(GuiContext context, GuiWindow moving, Vector2 mouse)
    {
        var target = default(GuiDockTarget);
        target.Clear();
        var allowed = IsDockingEnabled(context) && IsDockableWindow(moving, moving.Flags) && moving.DockNode is null && context.IO.ConfigDockingWithShift == context.IO.KeyShift;
        if (!allowed || !IsMousePosValid(mouse))
            return target;
        var hovered = FindDockTargetWindow(context, moving, mouse);
        if (hovered is null)
            return target;
        var allowCenter = true;
        var allowSplit = true;
        if (FindDockLeafAt(context, hovered, mouse) is { } leaf)
        {
            var root = leaf.Root;
            (target.Node, target.TargetRect) = (leaf, leaf.Rect);
            allowSplit = (root.Flags & GuiDockNodeFlags.NoDockingSplit) == 0;
            allowCenter = !(leaf.IsCentralNode && (root.Flags & GuiDockNodeFlags.NoDockingOverCentralNode) != 0);
            if (root.IsDockSpace && allowSplit && HitDockBoxes(context, root.Rect, mouse, true, false, ref target))
            {
                target.Node = root;
                return target;
            }
        }
        else if ((hovered.Flags & GuiWindowFlags.NoDocking) != 0 || hovered.IsDockHost)
        {
            return target;
        }
        else
        {
            (target.Window, target.TargetRect) = (hovered, new GuiRect(hovered.Pos, hovered.Pos + hovered.Size));
        }

        HitDockBoxes(context, target.TargetRect, mouse, false, allowCenter, ref target);
        if (!allowSplit && !target.Center)
            target.Direction = GuiDir.None;
        if (target.Direction == GuiDir.None && !target.Center && allowCenter && IsOverDockTitle(context, target, mouse))
            (target.Center, target.PreviewRect) = (true, target.TargetRect);
        return target;
    }

    private static GuiWindow? FindDockTargetWindow(GuiContext context, GuiWindow moving, Vector2 mouse)
    {
        for (var index = context.Windows.Count - 1; index >= 0; --index)
        {
            var window = context.Windows[index];
            if (window == moving || !window.Active || window.Hidden || window.ParentWindow is not null || window.DockIsActive || (window.Flags & DockTargetExcludedFlags) != 0)
                continue;
            if (new GuiRect(window.Pos, window.Pos + window.Size).Contains(mouse))
                return window;
        }

        return null;
    }

    private static GuiDockNode? FindDockLeafAt(GuiContext context, GuiWindow host, Vector2 mouse)
    {
        foreach (var node in context.DockNodeList)
        {
            if (node.IsLeaf && node.Root.HostWindow == host && node.Root.LastFrameActive >= context.FrameCount - 1 && node.Rect.Contains(mouse))
                return node;
        }

        return null;
    }

    private static bool IsOverDockTitle(GuiContext context, in GuiDockTarget target, Vector2 mouse)
    {
        var height = target.Node is { } node ? node.TabBarHeight : target.Window!.TitleBarHeight;
        var rect = target.TargetRect;
        return mouse.Y >= rect.Min.Y && mouse.Y < rect.Min.Y + height && mouse.X >= rect.Min.X && mouse.X < rect.Max.X;
    }

    private static GuiRect GetDockBox(GuiContext context, GuiRect rect, GuiDir direction, bool outer)
    {
        var size = context.FontSize * DockBoxSizeInFonts;
        var gap = size * DockBoxGapFraction;
        var center = rect.Center;
        var offset = outer ? new Vector2((rect.Width * Half) - size, (rect.Height * Half) - size) : new Vector2(size + gap);
        center += direction switch
        {
            GuiDir.Left => new Vector2(-offset.X, 0),
            GuiDir.Right => new Vector2(offset.X, 0),
            GuiDir.Up => new Vector2(0, -offset.Y),
            GuiDir.Down => new Vector2(0, offset.Y),
            _ => Vector2.Zero,
        };
        return new GuiRect(center - new Vector2(size * Half), center + new Vector2(size * Half));
    }

    private static bool HitDockBoxes(GuiContext context, GuiRect rect, Vector2 mouse, bool outer, bool allowCenter, ref GuiDockTarget target)
    {
        if (!outer && allowCenter && GetDockBox(context, rect, GuiDir.None, false).Contains(mouse))
        {
            (target.Center, target.PreviewRect) = (true, rect);
            return true;
        }

        foreach (var direction in s_dockDirections)
        {
            if (!GetDockBox(context, rect, direction, outer).Contains(mouse))
                continue;
            (target.Direction, target.Outer, target.Center) = (direction, outer, false);
            target.PreviewRect = GetDockPreviewRect(rect, direction, outer ? DockOuterSplitRatio : DockInnerSplitRatio);
            return true;
        }

        return false;
    }

    private static GuiRect GetDockPreviewRect(GuiRect rect, GuiDir direction, float ratio) => direction switch
    {
        GuiDir.Left => new GuiRect(rect.Min, new Vector2(rect.Min.X + (rect.Width * ratio), rect.Max.Y)),
        GuiDir.Right => new GuiRect(new Vector2(rect.Max.X - (rect.Width * ratio), rect.Min.Y), rect.Max),
        GuiDir.Up => new GuiRect(rect.Min, new Vector2(rect.Max.X, rect.Min.Y + (rect.Height * ratio))),
        _ => new GuiRect(new Vector2(rect.Min.X, rect.Max.Y - (rect.Height * ratio)), rect.Max),
    };

    private static void DrawDockTargets(GuiContext context, in GuiDockTarget target)
    {
        var drawList = context.ForegroundDrawList;
        var preview = GetColorU32(GuiCol.DockingPreview, DockPreviewAlpha);
        if (target.IsValid)
            drawList.AddRectFilled(target.PreviewRect.Min, target.PreviewRect.Max, preview);
        var rect = target.TargetRect;
        var box = GetColorU32(GuiCol.DockingPreview, DockBoxAlpha);
        var border = GetColorU32(GuiCol.Border);
        var hot = GetColorU32(GuiCol.DockingPreview);
        DrawDockBox(drawList, GetDockBox(context, rect, GuiDir.None, false), target.Center ? hot : box, border);
        foreach (var direction in s_dockDirections)
            DrawDockBox(drawList, GetDockBox(context, rect, direction, false), !target.Outer && target.Direction == direction ? hot : box, border);
        if (target.Node?.Root is not { IsDockSpace: true } dockSpace)
            return;
        foreach (var direction in s_dockDirections)
            DrawDockBox(drawList, GetDockBox(context, dockSpace.Rect, direction, true), target.Outer && target.Direction == direction ? hot : box, border);
    }

    private static void DrawDockBox(GuiDrawList drawList, GuiRect box, uint fill, uint border)
    {
        drawList.AddRectFilled(box.Min, box.Max, fill, Context.Style.FrameRounding);
        drawList.AddRect(box.Min, box.Max, border, Context.Style.FrameRounding);
    }

    private static void DockWindowAtTarget(GuiContext context, GuiWindow moving, in GuiDockTarget target)
    {
        GuiDockNode node;
        if (target.Window is { } floating)
        {
            node = CreateDockNode(context, 0);
            (node.Pos, node.Size) = (floating.Pos, floating.SizeFull);
            AddWindowToDockNode(context, floating, node, true);
        }
        else
        {
            node = target.Node!;
        }

        if (target.Center)
        {
            AddWindowToDockNode(context, moving, FindCentralOrFirstLeaf(node), true);
        }
        else
        {
            var leaf = SplitDockNode(context, node, target.Direction, target.Outer ? DockOuterSplitRatio : DockInnerSplitRatio);
            AddWindowToDockNode(context, moving, leaf, true);
        }

        FocusDockedWindow(context, moving);
    }
}
