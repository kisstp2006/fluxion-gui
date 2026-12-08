// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What an open tree node keeps until its <see cref="Gui.TreePop"/>, to draw the lines to its children.</summary>
internal struct GuiTreeNodeStackData
{
    /// <summary>The node's id.</summary>
    public uint Id;

    /// <summary>The node's flags, with the style's line flags when it asked for none.</summary>
    public GuiTreeNodeFlags Flags;

    /// <summary>Where the vertical line runs: under the node's arrow.</summary>
    public float DrawLinesX1;

    /// <summary>Where the vertical line starts: the bottom of the node.</summary>
    public float DrawLinesY1;

    /// <summary>The middle of the lowest child node, where <see cref="GuiTreeNodeFlags.DrawLinesToNodes"/> ends the vertical line.</summary>
    public float DrawLinesToNodesY2;
}
