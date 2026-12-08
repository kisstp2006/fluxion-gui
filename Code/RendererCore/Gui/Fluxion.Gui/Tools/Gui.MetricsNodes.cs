// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float MetricsOutlineThickness = 1;

    private static void MetricsNodeWindow(GuiContext context, GuiWindow window)
    {
        var shown = window.WasActive || window.Active;
        var open = MetricsTreeNode(window.ID, Format($"'{window.Name}'{(shown ? string.Empty : ", hidden")}"));
        if (IsItemHovered() && shown)
            context.ForegroundDrawList.AddRect(window.Pos, window.Pos + window.Size, MetricsHighlightColor);
        if (!open)
            return;
        Text($"Position ({window.Pos.X:F0}, {window.Pos.Y:F0}), size ({window.Size.X:F0}, {window.Size.Y:F0}), content ({window.ContentSize.X:F0}, {window.ContentSize.Y:F0})");
        Text($"Flags 0x{(int)window.Flags:X8}, scroll ({window.Scroll.X:F1}, {window.Scroll.Y:F1}) of ({window.ScrollMax.X:F1}, {window.ScrollMax.Y:F1}), scroll bars {window.ScrollbarX} {window.ScrollbarY}");
        Text($"Active {window.Active}, was active {window.WasActive}, hidden {window.Hidden}, collapsed {window.Collapsed}, last active in frame {window.LastFrameActive}");
        Text($"Began as {window.BeginOrderWithinFrame}, id stack {window.IDStack.Count} deep, font scale {window.FontWindowScale:F2}, root '{window.RootWindow.Name}'");
        Text($"Navigation: last ids 0x{window.NavLastIds[0]:X8} and 0x{window.NavLastIds[1]:X8}, active layers {window.NavLayersActiveMask}");
        if (window.DockNode is { } node)
            Text($"Docked in 0x{node.Id:X8} as tab {window.DockOrder}, host '{window.DockHostWindow?.Name ?? "none"}'");
        MetricsNodeDrawList(context, window, window.DrawList);
        if (!window.ChildWindows.IsEmpty && MetricsTreeNode("ChildWindows", Format($"Child windows ({window.ChildWindows.Count})")))
        {
            foreach (var child in window.ChildWindows)
                MetricsNodeWindow(context, child);
            TreePop();
        }

        if (!window.DockedWindows.IsEmpty && MetricsTreeNode("DockedWindows", Format($"Docked windows ({window.DockedWindows.Count})")))
        {
            foreach (var docked in window.DockedWindows)
                MetricsNodeWindow(context, docked);
            TreePop();
        }

        TreePop();
    }

    /// <summary>A draw list with its commands; hovering a command outlines its clip rectangle and triangles, a triangle of it alone.</summary>
    private static void MetricsNodeDrawList(GuiContext context, GuiWindow? window, GuiDrawList drawList)
    {
        var commandCount = drawList.CmdBuffer.Count;
        var open = MetricsTreeNode(HashString(drawList.OwnerName, window?.ID ?? 0),
            Format($"Draw list '{drawList.OwnerName}': {drawList.VtxBuffer.Count} vertices, {drawList.IdxBuffer.Count} indices, {commandCount} commands"));
        if (IsItemHovered() && window is not null)
            context.ForegroundDrawList.AddRect(window.Pos, window.Pos + window.Size, MetricsHighlightColor);
        if (drawList == CurrentWindow.DrawList)
        {
            SameLine();
            TextDisabled("(being drawn)");
            if (open)
                TreePop();
            return;
        }

        if (!open)
            return;
        for (var index = 0; index < commandCount; ++index)
        {
            var command = drawList.CmdBuffer[index];
            if (command.UserCallback is not null)
            {
                BulletText($"Callback{(command.UserCallbackData is null ? string.Empty : " with data")}");
                continue;
            }

            var triangles = (int)command.ElemCount / MetricsIndicesPerTriangle;
            var clip = command.ClipRect;
            var commandOpen = MetricsTreeNode((uint)index,
                Format($"Draw {triangles} triangles, texture 0x{command.TextureId.Value:X}, clip ({clip.X:F0}, {clip.Y:F0}) to ({clip.Z:F0}, {clip.W:F0})"));
            if (IsItemHovered())
                MetricsOutlineCommand(context, drawList, command, 0, triangles);
            if (!commandOpen)
                continue;
            var clipper = default(GuiListClipper);
            clipper.Begin(triangles);
            while (clipper.Step())
            {
                for (var triangle = clipper.DisplayStart; triangle < clipper.DisplayEnd; ++triangle)
                {
                    var first = (int)command.IdxOffset + (triangle * MetricsIndicesPerTriangle);
                    var (a, b, c) = (drawList.VtxBuffer[(int)drawList.IdxBuffer[first]].Pos, drawList.VtxBuffer[(int)drawList.IdxBuffer[first + 1]].Pos,
                        drawList.VtxBuffer[(int)drawList.IdxBuffer[first + 2]].Pos);
                    PushID(triangle);
                    Selectable(Format($"Triangle {triangle}: ({a.X:F1}, {a.Y:F1}) ({b.X:F1}, {b.Y:F1}) ({c.X:F1}, {c.Y:F1})"));
                    if (IsItemHovered())
                        MetricsOutlineCommand(context, drawList, command, triangle, triangle + 1);
                    PopID();
                }
            }

            TreePop();
        }

        TreePop();
    }

    private static void MetricsOutlineCommand(GuiContext context, GuiDrawList drawList, in GuiDrawCmd command, int firstTriangle, int endTriangle)
    {
        var foreground = context.ForegroundDrawList;
        var clip = command.ClipRect;
        foreground.AddRect(new Vector2(clip.X, clip.Y), new Vector2(clip.Z, clip.W), MetricsClipRectColor);
        for (var triangle = firstTriangle; triangle < endTriangle; ++triangle)
        {
            var first = (int)command.IdxOffset + (triangle * MetricsIndicesPerTriangle);
            foreground.AddTriangle(drawList.VtxBuffer[(int)drawList.IdxBuffer[first]].Pos, drawList.VtxBuffer[(int)drawList.IdxBuffer[first + 1]].Pos,
                drawList.VtxBuffer[(int)drawList.IdxBuffer[first + 2]].Pos, MetricsHighlightColor, MetricsOutlineThickness);
        }
    }

    private static void MetricsNodeDockNode(GuiContext context, GuiDockNode node)
    {
        var kind = node.IsDockSpace ? "Dock space" : node.IsLeaf ? "Dock node" : "Split node";
        var open = MetricsTreeNode(node.Id, Format($"{kind} 0x{node.Id:X8}: {node.Windows.Count} windows, ({node.Pos.X:F0}, {node.Pos.Y:F0}) size ({node.Size.X:F0}, {node.Size.Y:F0})"));
        if (IsItemHovered())
            context.ForegroundDrawList.AddRect(node.Pos, node.Pos + node.Size, MetricsHighlightColor);
        if (!open)
            return;
        var split = node.Split switch
        {
            GuiDockSplit.Horizontal => "side by side",
            GuiDockSplit.Vertical => "one above the other",
            _ => "not split",
        };
        Text($"Split {split} at {node.SplitRatio:F2}, flags 0x{(int)node.Flags:X}, central {node.IsCentralNode}, focused {node.IsFocused}");
        Text($"Host '{node.HostWindow?.Name ?? "none"}', selected tab 0x{node.SelectedTabId:X8}, last active in frame {node.LastFrameActive}");
        foreach (var window in node.Windows)
            BulletText($"'{window.Name}'");
        if (node.First is { } first)
            MetricsNodeDockNode(context, first);
        if (node.Second is { } second)
            MetricsNodeDockNode(context, second);
        TreePop();
    }
}
