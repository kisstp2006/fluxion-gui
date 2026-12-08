// SPDX-License-Identifier: BSD-2-Clause
using System.Text;
using System.Globalization;

namespace Fluxion.Gui;

public static partial class Gui
{
    private const string DockSpaceKeyword = "DockSpace";
    private const string DockNodeKeyword = "DockNode";
    private const string DockIndent = "  ";
    private const char SplitHorizontalMark = 'X';
    private const char SplitVerticalMark = 'Y';

    private static void WriteDockSettings(GuiContext context, StringBuilder text)
    {
        if (context.DockNodeList.IsEmpty)
            return;
        text.Append($"[{DockingSection}][Data]\n");
        foreach (var node in context.DockNodeList)
        {
            if (node.Parent is null)
                WriteDockNode(text, node, 0);
        }

        text.Append("\n");
    }

    private static void WriteDockNode(StringBuilder text, GuiDockNode node, int depth)
    {
        for (var index = 0; index < depth; ++index)
            text.Append(DockIndent);
        text.Append(node.Parent is null && node.IsDockSpace ? DockSpaceKeyword : DockNodeKeyword);
        text.Append(" ID=");
        AppendHex(text, node.Id);
        if (node.Parent is { } parent)
        {
            text.Append(" Parent=");
            AppendHex(text, parent.Id);
        }
        else
        {
            if (node.IsDockSpace)
            {
                text.Append(" Window=");
                AppendHex(text, node.HostWindowId);
            }

            text.Append($" Pos={(int)node.Pos.X},{(int)node.Pos.Y} Size={(int)node.Size.X},{(int)node.Size.Y}");
        }

        if (!node.IsLeaf)
            text.Append($" Split={(node.Split == GuiDockSplit.Horizontal ? SplitHorizontalMark : SplitVerticalMark)} Ratio={node.SplitRatio.ToString(WeightFormat, CultureInfo.InvariantCulture)}");
        if (node.IsCentralNode)
            text.Append(" CentralNode=1");
        if (node.SelectedTabId != 0)
        {
            text.Append(" Selected=");
            AppendHex(text, node.SelectedTabId);
        }

        text.Append("\n");
        if (node.First is { } first)
            WriteDockNode(text, first, depth + 1);
        if (node.Second is { } second)
            WriteDockNode(text, second, depth + 1);
    }

    private static void ParseDockLine(GuiContext context, ReadOnlySpan<char> line)
    {
        var space = line.IndexOf(' ');
        if (space < 0)
            return;
        var keyword = line[..space];
        var isDockSpace = keyword.SequenceEqual(DockSpaceKeyword);
        if (!isDockSpace && !keyword.SequenceEqual(DockNodeKeyword))
            return;
        GuiDockNode? node = null;
        foreach (var range in line[(space + 1)..].Split(' '))
        {
            var token = line[(space + 1)..][range];
            var equals = token.IndexOf('=');
            if (equals < 0)
                continue;
            var key = token[..equals];
            var value = token[(equals + 1)..];
            if (key.SequenceEqual("ID") && TryParseHex(value, out var id))
            {
                node = GetOrCreateDockNode(context, id);
                node.IsDockSpace = isDockSpace;
                continue;
            }

            if (node is not null)
                ParseDockNodeValue(context, node, key, value);
        }
    }

    private static void ParseDockNodeValue(GuiContext context, GuiDockNode node, ReadOnlySpan<char> key, ReadOnlySpan<char> value)
    {
        if (key.SequenceEqual("Parent") && TryParseHex(value, out var parentId))
        {
            var parent = GetOrCreateDockNode(context, parentId);
            node.Parent = parent;
            if (parent.First is null)
                parent.First = node;
            else
                parent.Second = node;
        }
        else if (key.SequenceEqual("Window") && TryParseHex(value, out var windowId))
        {
            node.HostWindowId = windowId;
        }
        else if (key.SequenceEqual("Pos") && TryParseVec2(value, out var pos))
        {
            node.Pos = pos;
        }
        else if (key.SequenceEqual("Size") && TryParseVec2(value, out var size))
        {
            node.Size = size;
        }
        else if (key.SequenceEqual("Split") && value.Length == 1)
        {
            node.Split = value[0] == SplitHorizontalMark ? GuiDockSplit.Horizontal : GuiDockSplit.Vertical;
        }
        else if (key.SequenceEqual("Ratio") && float.TryParse(value, CultureInfo.InvariantCulture, out var ratio))
        {
            node.SplitRatio = float.Clamp(ratio, 0, 1);
        }
        else if (key.SequenceEqual("CentralNode"))
        {
            node.IsCentralNode = value.SequenceEqual("1");
        }
        else if (key.SequenceEqual("Selected") && TryParseHex(value, out var selected))
        {
            node.SelectedTabId = selected;
        }
    }
}
