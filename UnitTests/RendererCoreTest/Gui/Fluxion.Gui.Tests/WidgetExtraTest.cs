// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class WidgetExtraTest
{
    private const string Url = "https://example.com/docs";
    private const int HoverFrames = 40;
    private static readonly Vector4 s_lineColor = new(1, 0, 1, 1);

    internal static void SeparatorTextAndLinks() => UITestContext.Run(static ui =>
    {
        var presses = 0;
        var opened = string.Empty;
        var tooltipShown = false;
        GuiRect separator = default, link = default, urlLink = default;
        var workWidth = 0f;
        ui.IO.PlatformOpenInShellFn = path =>
        {
            opened = path;
            return true;
        };
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            workWidth = Gui.GetContentRegionAvail().X;
            Gui.SeparatorText("Section##hidden");
            separator = WidgetTest.LastItem();
            if (Gui.TextLink("Link"))
                ++presses;
            link = WidgetTest.LastItem();
            Gui.TextLinkOpenURL("Docs", Url);
            urlLink = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        var style = ui.Context.Style;
        Test.Float(separator.Width, workWidth, 0.5);
        Test.Float(separator.Height, Gui.GetFontSize() + (style.SeparatorTextPadding.Y * 2), 0.5);
        Test.Float(link.Width, Gui.CalcTextSize("Link").X, 0.5);

        ui.Click(link.Center);
        Test.Int(presses, 1);
        Test.Bool(ui.Context.MouseCursor == GuiMouseCursor.Hand);
        ui.Click(urlLink.Center);
        Test.String(opened, Url);

        ui.MoveMouse(urlLink.Center + new Vector2(1, 0));
        for (var frame = 0; frame < HoverFrames && !tooltipShown; ++frame)
        {
            ui.Frame();
            tooltipShown = ui.Context.WindowsById.TryGetValue(Gui.HashString("##Tooltip_00", 0), out var tooltip) && tooltip.Active;
        }

        Test.Bool(tooltipShown);
        Gui.SetClipboardText(string.Empty);
        ui.Click(urlLink.Center, GuiMouseButton.Right);
        ui.Click(urlLink.Center + new Vector2(30, 14));
        Test.String(Gui.GetClipboardText(), Url);
    });

    internal static void ItemTooltip() => UITestContext.Run(static ui =>
    {
        var shown = 0;
        GuiRect button = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.Button("Hover me");
            button = WidgetTest.LastItem();
            if (Gui.BeginItemTooltip())
            {
                ++shown;
                Gui.Text("Tip");
                Gui.EndTooltip();
            }

            Gui.End();
        };
        ui.Frames(2);
        ui.MoveMouse(button.Center);
        Test.Int(shown, 0);
        ui.Frames(HoverFrames);
        Test.Bool(shown > 0);
        ui.MoveMouse(new Vector2(1, 1));
        shown = 0;
        ui.Frames(2);
        Test.Int(shown, 0);
    });

    internal static void AllowOverlap() => UITestContext.Run(static ui =>
    {
        var (under, over) = (0, 0);
        var allow = true;
        var underHovered = false;
        GuiRect underRect = default, overRect = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            var start = Gui.GetCursorPos();
            if (allow)
                Gui.SetNextItemAllowOverlap();
            if (Gui.Button("Under", new Vector2(120, 60)))
                ++under;
            (underRect, underHovered) = (WidgetTest.LastItem(), Gui.IsItemHovered());
            Gui.SetCursorPos(start + new Vector2(10, 10));
            if (Gui.Button("Over", new Vector2(40, 20)))
                ++over;
            overRect = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        ui.MoveMouse(overRect.Center);
        ui.Frame();
        Test.Bool(!underHovered);
        ui.Click(overRect.Center);
        Test.Int(over, 1);
        Test.Int(under, 0);
        ui.Click(new Vector2(underRect.Center.X, underRect.Max.Y - 5));
        Test.Int(under, 1);
        Test.Int(over, 1);

        allow = false;
        ui.Click(overRect.Center);
        Test.Int(under, 2);
        Test.Int(over, 1);
    });

    internal static void TreeLines() => UITestContext.Run(static ui =>
    {
        var lineFlags = GuiTreeNodeFlags.DrawLinesFull;
        var tailY = 0f;
        var childY = 0f;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.PushStyleColor(GuiCol.TreeLines, s_lineColor);
            ui.Context.Style.TreeLinesFlags = lineFlags;
            Gui.SetNextItemOpen(true);
            if (Gui.TreeNode("Root"))
            {
                Gui.SetNextItemOpen(true);
                if (Gui.TreeNode("Child"))
                {
                    childY = WidgetTest.LastItem().Center.Y;
                    Gui.Text("Inside");
                    Gui.TreePop();
                }

                Gui.TreeNodeEx("Leaf", GuiTreeNodeFlags.Leaf | GuiTreeNodeFlags.NoTreePushOnOpen | GuiTreeNodeFlags.DrawLinesNone);
                Gui.Text("Tail");
                tailY = WidgetTest.LastItem().Center.Y;
                Gui.TreePop();
            }

            Gui.PopStyleColor();
            Gui.End();
        };
        ui.Frames(2);
        var (fullCount, fullBottom) = LineVertices(ui);
        Test.Bool(fullCount > 0 && fullBottom >= tailY - 1, $"{fullCount} {fullBottom} {tailY}");
        Test.Int(ui.Context.TreeNodeStack.Count, 0);

        lineFlags = GuiTreeNodeFlags.DrawLinesToNodes;
        ui.Frames(2);
        var (nodesCount, nodesBottom) = LineVertices(ui);
        Test.Bool(nodesCount > 0 && nodesBottom < fullBottom && nodesBottom > childY, $"{nodesBottom} {fullBottom} {childY}");

        lineFlags = GuiTreeNodeFlags.DrawLinesNone;
        ui.Frames(2);
        Test.Int(LineVertices(ui).Count, 0);
        ui.Context.Style.TreeLinesFlags = GuiTreeNodeFlags.DrawLinesNone;
    });

    /// <summary>The vertices in the line color in the test window and the lowest of them.</summary>
    private static (int Count, float Bottom) LineVertices(UITestContext ui)
    {
        var color = GuiColor.Pack(s_lineColor);
        var (count, bottom) = (0, float.MinValue);
        foreach (var list in Gui.GetDrawData().CmdLists)
        {
            foreach (var vertex in list.VtxBuffer.AsSpan())
            {
                if (vertex.Col != color)
                    continue;
                ++count;
                bottom = float.Max(bottom, vertex.Pos.Y);
            }
        }

        return (count, bottom);
    }
}
