// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class PlotTest
{
    private const float Width = 120;
    private const float Height = 60;

    private static readonly float[] s_lines = [0, 1, 0.5f, 1];
    private static readonly float[] s_bars = [1, 0.5f, 0.25f, 0];
    private static readonly float[] s_ring = [0, 1, 2, 3];
    internal static void PlotLines() => UITestContext.Run(static ui =>
    {
        var (frame, first, count) = (default(GuiRect), 0, 0);
        GuiDrawVert[] vertices = [];
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            var drawList = Gui.GetWindowDrawList();
            first = drawList.VtxBuffer.Count;
            Gui.PlotLines("##lines", s_lines, 0, default, 0, 1, new Vector2(Width, Height));
            frame = WidgetTest.LastItem();
            count = drawList.VtxBuffer.Count - first;
            vertices = drawList.VtxBuffer.AsSpan().Slice(first, count).ToArray();
            Gui.End();
        };
        ui.Frames(2);
        var padding = Gui.GetStyle().FramePadding;
        var inner = new GuiRect(frame.Min + padding, frame.Max - padding);
        Test.Float(frame.Width, Width, 0);
        Test.Float(frame.Height, Height, 0);
        for (var index = 0; index < s_lines.Length; ++index)
        {
            var point = new Vector2(float.Lerp(inner.Min.X, inner.Max.X, (float)index / (s_lines.Length - 1)), float.Lerp(inner.Max.Y, inner.Min.Y, s_lines[index]));
            Test.Bool(HasVertexNear(vertices, point, 1.5f));
        }

        Test.Bool(!HasVertexNear(vertices, new Vector2(inner.Center.X, inner.Max.Y), 1.5f));
    });

    internal static void PlotHistogram() => UITestContext.Run(static ui =>
    {
        var frame = default(GuiRect);
        GuiDrawVert[] vertices = [];
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            var drawList = Gui.GetWindowDrawList();
            var first = drawList.VtxBuffer.Count;
            Gui.PlotHistogram("Bars", s_bars, 0, "overlay", 0, 1, new Vector2(Width, Height));
            frame = WidgetTest.LastItem();
            vertices = drawList.VtxBuffer.AsSpan()[first..].ToArray();
            Gui.End();
        };
        ui.Frames(2);
        var padding = Gui.GetStyle().FramePadding;
        var inner = new GuiRect(frame.Min + padding, new Vector2(frame.Min.X + Width, frame.Max.Y) - padding);
        var barWidth = inner.Width / s_bars.Length;
        Test.Bool(frame.Width > Width);
        for (var index = 0; index < s_bars.Length - 1; ++index)
        {
            var left = inner.Min.X + (barWidth * index);
            Test.Bool(HasVertexNear(vertices, new Vector2(left, float.Lerp(inner.Max.Y, inner.Min.Y, s_bars[index])), 0.01f));
            Test.Bool(HasVertexNear(vertices, new Vector2(left + barWidth - 1, inner.Max.Y), 0.01f));
        }

        var hovered = GuiColor.Pack(Gui.GetStyle().Colors[(int)GuiCol.PlotHistogramHovered]);
        Test.Bool(!HasColor(vertices, hovered));
        var lists = Gui.GetDrawData().CmdListsCount;
        ui.MoveMouse(new Vector2(inner.Min.X + (barWidth * 1.5f), inner.Center.Y));
        ui.Frame();
        Test.Bool(HasColor(vertices, hovered));
        Test.Int(Gui.GetDrawData().CmdListsCount, lists + 1);
    });

    internal static void PlotGetterAndOffset() => UITestContext.Run(static ui =>
    {
        GuiDrawVert[] spanVertices = [];
        GuiDrawVert[] getterVertices = [];
        var capture = true;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            var drawList = Gui.GetWindowDrawList();
            var first = drawList.VtxBuffer.Count;
            Gui.PlotLines("##ring", s_ring, 2, default, float.MaxValue, float.MaxValue, new Vector2(Width, Height));
            if (capture)
                spanVertices = drawList.VtxBuffer.AsSpan()[first..].ToArray();
            first = drawList.VtxBuffer.Count;
            Gui.PlotLines("##getter", static index => s_ring[(index + 2) % 4], 4, 0, default, float.MaxValue, float.MaxValue, new Vector2(Width, Height));
            if (capture)
                getterVertices = drawList.VtxBuffer.AsSpan()[first..].ToArray();
            Gui.End();
        };
        ui.Frames(2);
        Test.Int(getterVertices.Length, spanVertices.Length);
        var offset = getterVertices[0].Pos.Y - spanVertices[0].Pos.Y;
        var same = true;
        for (var index = 0; index < spanVertices.Length; ++index)
            same &= float.Abs(getterVertices[index].Pos.Y - spanVertices[index].Pos.Y - offset) < 0.01f && getterVertices[index].Pos.X == spanVertices[index].Pos.X;
        Test.Bool(same);
        capture = false;
        ui.Frames(5);
        var before = GC.GetAllocatedBytesForCurrentThread();
        ui.Frames(20);
        Test.Int(GC.GetAllocatedBytesForCurrentThread() - before, 0);
    });

    private static bool HasVertexNear(GuiDrawVert[] vertices, Vector2 point, float distance)
    {
        foreach (var vertex in vertices)
        {
            if ((vertex.Pos - point).Length() <= distance)
                return true;
        }

        return false;
    }

    private static bool HasColor(GuiDrawVert[] vertices, uint color)
    {
        foreach (var vertex in vertices)
        {
            if (vertex.Col == color)
                return true;
        }

        return false;
    }
}
