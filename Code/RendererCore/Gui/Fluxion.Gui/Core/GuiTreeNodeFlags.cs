// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.TreeNodeEx(string, GuiTreeNodeFlags)"/> and <see cref="Gui.CollapsingHeader(string, GuiTreeNodeFlags)"/>.</summary>
[System.Flags]
public enum GuiTreeNodeFlags
{
    /// <summary>A plain tree node.</summary>
    None = 0,

    /// <summary>Draws the node as selected.</summary>
    Selected = 1 << 0,

    /// <summary>Draws a frame around the node, like a header.</summary>
    Framed = 1 << 1,

    /// <summary>Items after the node may overlap it.</summary>
    AllowOverlap = 1 << 2,

    /// <summary>An open node does not indent and does not need <see cref="Gui.TreePop"/>.</summary>
    NoTreePushOnOpen = 1 << 3,

    /// <summary>The node is open when it is shown for the first time.</summary>
    DefaultOpen = 1 << 5,

    /// <summary>The node opens on a double click.</summary>
    OpenOnDoubleClick = 1 << 6,

    /// <summary>The node opens only when the arrow is clicked.</summary>
    OpenOnArrow = 1 << 7,

    /// <summary>A node without children: no arrow, never open.</summary>
    Leaf = 1 << 8,

    /// <summary>Shows a bullet instead of the arrow.</summary>
    Bullet = 1 << 9,

    /// <summary>Uses the frame padding of the style for the height of unframed nodes.</summary>
    FramePadding = 1 << 10,

    /// <summary>The node reaches to the right end of the content region.</summary>
    SpanAvailWidth = 1 << 11,

    /// <summary>The node reaches over the whole width of the window.</summary>
    SpanFullWidth = 1 << 12,

    /// <summary>No lines between the nodes of a tree.</summary>
    DrawLinesNone = 1 << 18,

    /// <summary>A vertical line from an open node down to its last child, with a short horizontal line to each child.</summary>
    DrawLinesFull = 1 << 19,

    /// <summary>A vertical line from an open node down to its last child node, with a short horizontal line to each child node.</summary>
    DrawLinesToNodes = 1 << 20,

    /// <summary>The flags that draw tree lines.</summary>
    DrawLinesMask = DrawLinesNone | DrawLinesFull | DrawLinesToNodes,

    /// <summary>The flags of <see cref="Gui.CollapsingHeader(string, GuiTreeNodeFlags)"/>.</summary>
    CollapsingHeader = Framed | NoTreePushOnOpen,
}
