// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>
    /// Creates a dock node with the id, removing an existing one first; with <see cref="GuiDockNodeFlags.DockSpace"/> it is the root of a <see cref="DockSpace"/>,
    /// otherwise a floating node placed with <see cref="DockBuilderSetNodePos"/> and <see cref="DockBuilderSetNodeSize"/>. An id of 0 makes a new id. Returns the id.
    /// </summary>
    public static uint DockBuilderAddNode(uint nodeId = 0, GuiDockNodeFlags flags = GuiDockNodeFlags.None)
    {
        var context = Context;
        if (FindDockNode(context, nodeId) is not null)
            DockBuilderRemoveNode(nodeId);
        var node = CreateDockNode(context, nodeId);
        node.Flags = flags & ~GuiDockNodeFlags.DockSpace;
        if ((flags & GuiDockNodeFlags.DockSpace) != 0)
            (node.IsDockSpace, node.IsCentralNode) = (true, true);
        MarkIniSettingsDirty();
        return node.Id;
    }

    /// <summary>True when a dock node with the id exists, for example from the ini settings.</summary>
    public static bool DockBuilderNodeExists(uint nodeId) => FindDockNode(Context, nodeId) is not null;

    /// <summary>Removes a dock node and its child nodes; their windows become floating windows.</summary>
    public static void DockBuilderRemoveNode(uint nodeId)
    {
        var context = Context;
        if (FindDockNode(context, nodeId) is not { } node)
            return;
        if (node.Parent is not null)
        {
            DockBuilderRemoveNodeChildren(context, node);
            foreach (var window in node.Windows)
                (window.DockNode, window.DockId, window.DockIsActive) = (null, 0, false);
            node.Windows.Clear();
            CleanUpDockNode(context, node);
            return;
        }

        RemoveDockNode(context, node);
        MarkIniSettingsDirty();
    }

    /// <summary>Places a floating dock node.</summary>
    public static void DockBuilderSetNodePos(uint nodeId, Vector2 pos)
    {
        if (FindDockNode(Context, nodeId) is { } node)
            node.Pos = pos;
    }

    /// <summary>Sizes a floating dock node.</summary>
    public static void DockBuilderSetNodeSize(uint nodeId, Vector2 size)
    {
        if (FindDockNode(Context, nodeId) is { } node)
            node.Size = size;
    }

    /// <summary>
    /// Splits a leaf dock node in two: the part in <paramref name="splitDirection"/> takes <paramref name="sizeRatioForNodeAtDirection"/> of the area, the other part
    /// keeps the windows of the node. Returns the id of the node in the direction.
    /// </summary>
    public static uint DockBuilderSplitNode(uint nodeId, GuiDir splitDirection, float sizeRatioForNodeAtDirection, out uint idAtDirection, out uint idAtOppositeDirection)
    {
        var context = Context;
        (idAtDirection, idAtOppositeDirection) = (0, 0);
        if (FindDockNode(context, nodeId) is not { IsLeaf: true } node || splitDirection == GuiDir.None)
            return 0;
        var created = SplitDockNode(context, node, splitDirection, float.Clamp(sizeRatioForNodeAtDirection, 0, 1));
        idAtDirection = created.Id;
        idAtOppositeDirection = (node.First == created ? node.Second : node.First)!.Id;
        return idAtDirection;
    }

    /// <summary>Docks the window with the name into the node; a window that does not exist yet docks when it begins. A node id of 0 undocks the window.</summary>
    public static void DockBuilderDockWindow(string windowName, uint nodeId)
    {
        var context = Context;
        var id = HashLabel(windowName, 0);
        var node = FindDockNode(context, nodeId);
        if (context.FindWindowById(id) is { } window)
        {
            window.DockOrder = -1;
            if (node is null)
                UndockWindow(context, window);
            else
                AddWindowToDockNode(context, window, FindCentralOrFirstLeaf(node), true);
            return;
        }

        var settings = GetOrCreateWindowSettings(context, windowName);
        (settings.DockId, settings.DockOrder) = (node?.Id ?? 0, -1);
    }

    /// <summary>Ends building a dock layout; the nodes are laid out when their dock space or their windows are submitted.</summary>
    public static void DockBuilderFinish(uint nodeId) => MarkIniSettingsDirty();

    private static void DockBuilderRemoveNodeChildren(GuiContext context, GuiDockNode node)
    {
        if (node.First is { } first)
            RemoveDockNode(context, first);
        if (node.Second is { } second)
            RemoveDockNode(context, second);
        (node.First, node.Second, node.Split) = (null, null, GuiDockSplit.None);
    }
}
