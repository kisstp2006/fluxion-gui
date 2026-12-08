// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const uint DockNodeIdSeed = 0x9E3779B9;
    private const string DockHostNameFormat = "##DockNode_";

    internal static GuiDockNode? FindDockNode(GuiContext context, uint id) => id != 0 && context.DockNodes.TryGetValue(id, out var node) ? node : null;

    internal static GuiDockNode CreateDockNode(GuiContext context, uint id)
    {
        if (id == 0)
            id = NewDockNodeId(context);
        var node = new GuiDockNode(id);
        context.DockNodes[id] = node;
        context.DockNodeList.Add(node);
        return node;
    }

    internal static GuiDockNode GetOrCreateDockNode(GuiContext context, uint id) => FindDockNode(context, id) ?? CreateDockNode(context, id);

    private static uint NewDockNodeId(GuiContext context)
    {
        uint id;
        do
            id = HashInt((int)++context.DockNodeIdCounter, DockNodeIdSeed);
        while (context.DockNodes.Contains(id));
        return id;
    }

    internal static void RemoveDockNode(GuiContext context, GuiDockNode node)
    {
        if (node.First is { } first)
            RemoveDockNode(context, first);
        if (node.Second is { } second)
            RemoveDockNode(context, second);
        foreach (var window in node.Windows)
            (window.DockNode, window.DockId, window.DockIsActive) = (null, 0, false);
        node.Windows.Clear();
        context.DockNodes.Remove(node.Id);
        for (var index = 0; index < context.DockNodeList.Count; ++index)
        {
            if (context.DockNodeList[index] != node)
                continue;
            context.DockNodeList.RemoveAt(index);
            break;
        }

        if (context.DockTarget.Node == node)
            context.DockTarget.Clear();
        node.Dispose();
    }

    internal static void ClearAllDockNodes(GuiContext context)
    {
        foreach (var window in context.Windows)
            (window.DockNode, window.DockIsActive) = (null, false);
        foreach (var node in context.DockNodeList)
            node.Dispose();
        context.DockNodeList.Clear();
        context.DockNodes.Clear();
        context.DockTarget.Clear();
    }

    internal static int IndexOfDockedWindow(GuiDockNode node, GuiWindow window)
    {
        for (var index = 0; index < node.Windows.Count; ++index)
        {
            if (node.Windows[index] == window)
                return index;
        }

        return -1;
    }

    internal static void AddWindowToDockNode(GuiContext context, GuiWindow window, GuiDockNode node, bool select)
    {
        if (window.DockNode == node)
            return;
        if (window.DockNode is not null)
            UndockWindow(context, window);
        if (!node.IsLeaf)
            node = FindCentralOrFirstLeaf(node);
        if (window.SizeUndocked.X <= 0 || window.SizeUndocked.Y <= 0)
            window.SizeUndocked = window.SizeFull;
        var index = node.Windows.Count;
        while (window.DockOrder >= 0 && index > 0 && node.Windows[index - 1].DockOrder > window.DockOrder)
            --index;
        node.Windows.Insert(index, window);
        (window.DockNode, window.DockId) = (node, node.Id);
        if (select || node.SelectedTabId == 0)
            node.SelectedTabId = window.ID;
        MarkIniSettingsDirty();
    }

    internal static void UndockWindow(GuiContext context, GuiWindow window)
    {
        if (window.DockNode is not { } node)
        {
            window.DockId = 0;
            return;
        }

        var index = IndexOfDockedWindow(node, window);
        if (index >= 0)
            node.Windows.RemoveAt(index);
        (window.DockNode, window.DockId, window.DockIsActive, window.DockOrder) = (null, 0, false, -1);
        if (window.SizeUndocked.X > 0 && window.SizeUndocked.Y > 0)
            window.SizeFull = window.SizeUndocked;
        if (node.SelectedTabId == window.ID)
            node.SelectedTabId = node.Windows.IsEmpty ? 0 : node.Windows[int.Min(index, node.Windows.Count - 1)].ID;
        MarkIniSettingsDirty();
        CleanUpDockNode(context, node);
    }

    internal static GuiDockNode FindCentralOrFirstLeaf(GuiDockNode node)
    {
        if (node.IsLeaf)
            return node;
        var central = FindCentralNode(node);
        if (central is not null)
            return central;
        return FindCentralOrFirstLeaf(node.First!);
    }

    internal static GuiDockNode? FindCentralNode(GuiDockNode node)
    {
        if (node.IsLeaf)
            return node.IsCentralNode ? node : null;
        return FindCentralNode(node.First!) ?? FindCentralNode(node.Second!);
    }

    internal static GuiDockNode SplitDockNode(GuiContext context, GuiDockNode node, GuiDir direction, float ratio)
    {
        var first = CreateDockNode(context, 0);
        var second = CreateDockNode(context, 0);
        var newFirst = direction is GuiDir.Left or GuiDir.Up;
        var keep = newFirst ? second : first;
        MoveDockNodeContent(node, keep);
        (first.Parent, second.Parent) = (node, node);
        (node.First, node.Second) = (first, second);
        node.Split = direction is GuiDir.Left or GuiDir.Right ? GuiDockSplit.Horizontal : GuiDockSplit.Vertical;
        node.SplitRatio = newFirst ? ratio : 1 - ratio;
        MarkIniSettingsDirty();
        return newFirst ? first : second;
    }

    private static void MoveDockNodeContent(GuiDockNode source, GuiDockNode target)
    {
        foreach (var window in source.Windows)
        {
            target.Windows.Add(window);
            (window.DockNode, window.DockId) = (target, target.Id);
        }

        source.Windows.Clear();
        (target.First, target.Second, target.Split, target.SplitRatio) = (source.First, source.Second, source.Split, source.SplitRatio);
        (target.SelectedTabId, target.IsCentralNode, target.Pos, target.Size) = (source.SelectedTabId, source.IsCentralNode, source.Pos, source.Size);
        if (target.First is { } first)
            first.Parent = target;
        if (target.Second is { } second)
            second.Parent = target;
        (source.First, source.Second, source.Split, source.SelectedTabId, source.IsCentralNode) = (null, null, GuiDockSplit.None, 0, false);
    }

    private static void CleanUpDockNode(GuiContext context, GuiDockNode node)
    {
        if (node.IsLeaf && node.Windows.IsEmpty && !node.IsCentralNode && node.Parent is { } parent)
        {
            var sibling = parent.First == node ? parent.Second! : parent.First!;
            (parent.First, parent.Second, parent.Split) = (null, null, GuiDockSplit.None);
            MoveDockNodeContent(sibling, parent);
            RemoveDockNode(context, node);
            RemoveDockNode(context, sibling);
            node = parent;
        }

        var root = node.Root;
        if (root.IsDockSpace)
            return;
        var count = root.CountWindowsInTree();
        if (count == 0)
        {
            RemoveDockNode(context, root);
            return;
        }

        if (count != 1 || !root.IsLeaf)
            return;
        var last = root.Windows[0];
        var (pos, size) = (root.Pos, root.Size);
        RemoveDockNode(context, root);
        (last.Pos, last.SizeFull, last.SizeUndocked) = (pos, size, size);
    }

    internal static string GetDockHostName(GuiDockNode node) => node.HostName ??= $"{DockHostNameFormat}{node.Id:X8}";
}
