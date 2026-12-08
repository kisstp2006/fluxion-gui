// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class DemoTest
{
    private const int WarmUpFrames = 30;
    private const int MeasuredFrames = 200;

    internal static void Table() => UITestContext.Run(static ui =>
    {
        var cells = new GuiRect[6];
        var tableRect = default(GuiRect);
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.BeginTable("table", 3, GuiTableFlags.Borders | GuiTableFlags.RowBg))
            {
                Gui.TableSetupColumn("A", GuiTableColumnFlags.WidthFixed, 40);
                Gui.TableSetupColumn("B");
                Gui.TableSetupColumn("C");
                for (var index = 0; index < cells.Length; ++index)
                {
                    Gui.TableNextColumn();
                    Gui.Text(index == 4 ? "a long text that is clipped by its column" : "x");
                    cells[index] = WidgetTest.LastItem();
                }

                Gui.EndTable();
                tableRect = WidgetTest.LastItem();
            }

            Gui.End();
        };
        ui.Frames(2);
        var style = Gui.GetStyle();
        var width = UITestContextWidth() - (style.WindowPadding.X * 2);
        Test.Float(tableRect.Width, width, 0);
        Test.Float(cells[0].Min.X, tableRect.Min.X + style.CellPadding.X, 0);
        Test.Float(cells[1].Min.X, tableRect.Min.X + 40 + (style.CellPadding.X * 3), 0);
        var stretched = (width - 40 - (style.CellPadding.X * 2)) / 2;
        Test.Float(cells[2].Min.X - cells[1].Min.X, float.Floor(stretched), 1);
        Test.Float(cells[3].Min.Y, cells[0].Max.Y + (style.CellPadding.Y * 2), 0);
        Test.Float(cells[3].Min.X, cells[0].Min.X, 0);
    });

    internal static void DemoNoAllocations() => UITestContext.Run(static ui =>
    {
        var open = true;
        ui.Build = () =>
        {
            GuiDemo.ShowDemoWindow(ref open);
            GuiDemo.ShowMetricsWindow(ref open);
        };
        ui.IO.AddMousePosEvent(200, 200);
        ui.Frames(WarmUpFrames);
        RunFrames(ui);
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var before = GC.GetAllocatedBytesForCurrentThread();
        RunFrames(ui);
        // Measured before the stopwatch is read: compiled ahead of time, the first read makes room for statics on the heap.
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var elapsed = stopwatch.Elapsed.TotalMilliseconds;
        Test.Int(allocated, 0);
        Test.Bool(open);
        var data = Gui.GetDrawData();
        Test.Bool(data.TotalVtxCount > 1000);
        Test.Duration($"demo window: {elapsed / MeasuredFrames * 1000:F1} us per frame to build and end the frame, {data.TotalVtxCount} vertices, {data.TotalIdxCount / 3} triangles, {data.CmdListsCount} draw lists");
    });

    internal static void DemoAllSectionsNoAllocations() => UITestContext.Run(static ui =>
    {
        var open = true;
        ui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable;
        (GuiDemo.ExpandAllSections, GuiDemo.ShowDockSpaceDemo) = (true, true);
        ui.Build = () => GuiDemo.ShowDemoWindow(ref open);
        ui.IO.AddMousePosEvent(200, 200);
        ui.Frames(WarmUpFrames);
        RunFrames(ui);
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var before = GC.GetAllocatedBytesForCurrentThread();
        RunFrames(ui);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var elapsed = stopwatch.Elapsed.TotalMilliseconds;
        (GuiDemo.ExpandAllSections, GuiDemo.ShowDockSpaceDemo) = (false, false);
        Test.Int(allocated, 0);
        Test.Duration($"demo window with all sections and the dock space: {elapsed / MeasuredFrames * 1000:F1} us per frame, {Gui.GetDrawData().TotalVtxCount} vertices, {Gui.GetDrawData().CmdListsCount} draw lists");
        Test.Bool(Gui.GetDrawData().CmdListsCount > 5);
    });

    private static float UITestContextWidth() => 320;

    private static void RunFrames(UITestContext ui)
    {
        for (var index = 0; index < MeasuredFrames; ++index)
        {
            ui.IO.AddMousePosEvent(100 + (index % WarmUpFrames * 7), 80 + (index % WarmUpFrames * 13));
            ui.Frame();
        }
    }
}
