// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class TableFeatureTest
{
    private const int Columns = 3;
    private const int ScrollRows = 50;
    internal static void Resize() => UITestContext.Run(static ui =>
    {
        var probe = new TableProbe();
        ui.Build = () => BuildTable(probe, GuiTableFlags.Resizable | GuiTableFlags.Borders, "a long content text");
        ui.Frames(3);
        var widths = probe.Widths();
        var total = probe.Right - probe.Left[0];
        var border = new Vector2(probe.Left[1], probe.Top + 4);
        ui.Drag(border, border + new Vector2(20, 0));
        ui.Frame();
        Test.Float(probe.Widths()[0], widths[0] + 20, 0);
        Test.Float(probe.Right - probe.Left[0], total, 0);
        widths = probe.Widths();
        border = new Vector2(probe.Left[2], probe.Top + 4);
        ui.Drag(border, border - new Vector2(30, 0));
        ui.Frame();
        Test.Float(probe.Widths()[1], widths[1] - 30, 1);
        Test.Float(probe.Widths()[2], widths[2] + 30, 1);
        Test.Float(probe.Widths()[0], widths[0], 0);
        ui.DoubleClick(new Vector2(probe.Left[1], probe.Top + 4));
        ui.Frames(2);
        var fit = Gui.CalcTextSize("a long content text").X + (Gui.GetStyle().CellPadding.X * 2);
        Test.Float(probe.Widths()[0], float.Ceiling(fit), 1);
    });

    internal static void Sort() => UITestContext.Run(static ui =>
    {
        var probe = new TableProbe();
        var dirty = 0;
        var specs = new GuiTableColumnSortSpecs[Columns];
        var count = 0;
        ui.Build = () => BuildTable(probe, GuiTableFlags.Sortable | GuiTableFlags.SortMulti | GuiTableFlags.SortTristate | GuiTableFlags.Borders, "x", sorted =>
        {
            if (!sorted.SpecsDirty)
                return;
            ++dirty;
            count = sorted.SpecsCount;
            sorted.Specs.CopyTo(specs);
            sorted.SpecsDirty = false;
        });
        ui.Frames(2);
        Test.Int(dirty, 1);
        Test.Int(count, 1);
        Test.Bool(specs[0].ColumnIndex == 0 && specs[0].SortDirection == GuiSortDirection.Ascending && specs[0].ColumnUserID == 100);
        ClickHeader(ui, probe, 1);
        Test.Int(dirty, 2);
        Test.Bool(count == 1 && specs[0].ColumnIndex == 1 && specs[0].SortDirection == GuiSortDirection.Ascending);
        ClickHeader(ui, probe, 1);
        Test.Bool(count == 1 && specs[0].ColumnIndex == 1 && specs[0].SortDirection == GuiSortDirection.Descending);
        ui.IO.AddKeyEvent(GuiKey.LeftShift, true);
        ClickHeader(ui, probe, 2);
        ui.IO.AddKeyEvent(GuiKey.LeftShift, false);
        Test.Int(count, 2);
        Test.Bool(specs[0].ColumnIndex == 1 && specs[1].ColumnIndex == 2 && specs[1].SortOrder == 1);
        ClickHeader(ui, probe, 2);
        Test.Bool(count == 1 && specs[0].ColumnIndex == 2 && specs[0].SortDirection == GuiSortDirection.Descending);
        ClickHeader(ui, probe, 2);
        Test.Int(count, 0);
        ui.Frames(2);
        Test.Int(dirty, 6);
    });

    internal static void ReorderAndHide() => UITestContext.Run(static ui =>
    {
        var probe = new TableProbe();
        ui.Build = () => BuildTable(probe, GuiTableFlags.Reorderable | GuiTableFlags.Hideable | GuiTableFlags.Borders, "x");
        ui.Frames(2);
        var start = probe.HeaderCenter(0);
        var widths = probe.Widths();
        ui.Drag(start, new Vector2(probe.Left[1] + (widths[1] * 0.75f), start.Y), 6);
        ui.Frame();
        Test.Bool(probe.Left[1] < probe.Left[0]);
        Test.Bool(probe.Left[0] < probe.Left[2]);
        Test.Bool(probe.Enabled[1] && probe.Shown[1]);
        var menu = probe.HeaderCenter(2);
        ui.Click(menu, GuiMouseButton.Right);
        ui.Frame();
        var style = Gui.GetStyle();
        var line = Gui.GetFontSize() + style.ItemSpacing.Y;
        var sizeItem = menu + new Vector2(style.WindowPadding.X + 10, style.WindowPadding.Y + (line * 2) + 1 + style.ItemSpacing.Y + (Gui.GetFontSize() * 0.5f));
        ui.Click(sizeItem);
        ui.Frames(2);
        Test.Bool(!probe.Enabled[1] && !probe.Shown[1]);
        Test.Bool(probe.Enabled[0] && probe.Enabled[2]);
        Test.Float(probe.Left[1], probe.Left[0], 0);
    });

    internal static void ScrollFreeze() => UITestContext.Run(static ui =>
    {
        var header = 0.0f;
        var row = 0.0f;
        var firstColumnX = 0.0f;
        var secondColumnX = 0.0f;
        var rowVisible = true;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.BeginTable("scroll", Columns, GuiTableFlags.ScrollX | GuiTableFlags.ScrollY | GuiTableFlags.Borders | GuiTableFlags.RowBg, new Vector2(0, 150)))
            {
                Gui.TableSetupScrollFreeze(1, 1);
                for (var column = 0; column < Columns; ++column)
                    Gui.TableSetupColumn(column == 0 ? "Key" : "Value", GuiTableColumnFlags.WidthFixed, 200);
                Gui.TableHeadersRow();
                header = Gui.GetItemRectMin().Y;
                for (var index = 0; index < ScrollRows; ++index)
                {
                    Gui.TableNextColumn();
                    Gui.Text($"Row {index}");
                    if (index == 2)
                        (row, rowVisible, firstColumnX) = (Gui.GetItemRectMin().Y, Gui.IsItemVisible(), Gui.GetItemRectMin().X);
                    Gui.TableNextColumn();
                    Gui.Text("value");
                    if (index == 2)
                        secondColumnX = Gui.GetItemRectMin().X;
                    Gui.TableNextColumn();
                    Gui.Text("more");
                }

                Gui.EndTable();
            }

            Gui.End();
        };
        ui.Frames(3);
        var (headerY, rowY, firstX, secondX) = (header, row, firstColumnX, secondColumnX);
        ui.IO.AddMousePosEvent(200, 200);
        ui.IO.AddMouseWheelEvent(0, -1);
        ui.Frames(2);
        Test.Float(header, headerY, 0);
        Test.Bool(row < rowY - 10);
        Test.Bool(!rowVisible);
        ui.IO.AddKeyEvent(GuiKey.LeftShift, true);
        ui.IO.AddMouseWheelEvent(0, -1);
        ui.Frames(2);
        ui.IO.AddKeyEvent(GuiKey.LeftShift, false);
        ui.IO.AddMouseWheelEvent(0, 2);
        ui.Frames(2);
        Test.Float(firstColumnX, firstX, 0);
        Test.Bool(secondColumnX < secondX - 10);
        Test.Float(header, headerY, 0);
    });

    internal static void TreeIndent() => UITestContext.Run(static ui =>
    {
        var node = 0.0f;
        var leaf = 0.0f;
        var nested = 0.0f;
        var after = 0.0f;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.BeginTable("tree", 2, GuiTableFlags.BordersInnerV))
            {
                Gui.TableNextRow();
                Gui.TableSetColumnIndex(0);
                Gui.SetNextItemOpen(true);
                var open = Gui.TreeNode("Group");
                node = Gui.GetItemRectMin().X;
                Gui.TableSetColumnIndex(1);
                Gui.Text("value");
                if (open)
                {
                    Gui.TableNextRow();
                    Gui.TableSetColumnIndex(0);
                    Gui.Text("leaf");
                    leaf = Gui.GetItemRectMin().X;
                    Gui.TableSetColumnIndex(1);
                    Gui.Text("value");
                    nested = Gui.GetItemRectMin().X;
                    Gui.TreePop();
                }

                Gui.TableNextRow();
                Gui.TableSetColumnIndex(0);
                Gui.Text("after");
                after = Gui.GetItemRectMin().X;
                Gui.EndTable();
            }

            Gui.End();
        };
        ui.Frames(2);
        Test.Float(leaf, node + Gui.GetStyle().IndentSpacing, 0);
        Test.Float(after, node, 0);
        Test.Bool(nested > leaf);
    });

    internal static void NoAllocations() => UITestContext.Run(static ui =>
    {
        var probe = new TableProbe();
        ui.Build = () => BuildTable(probe, GuiTableFlags.Resizable | GuiTableFlags.Sortable | GuiTableFlags.Reorderable | GuiTableFlags.Hideable | GuiTableFlags.Borders | GuiTableFlags.RowBg, "x", static specs => specs.SpecsDirty = false);
        ui.Frames(3);
        var border = new Vector2(probe.Left[1], probe.Top + 4);
        ui.MoveMouse(border);
        ui.MouseButton(true);
        ui.Frames(10);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 30; ++index)
            ui.MoveMouse(border + new Vector2(index % 10, 0));
        Test.Int(GC.GetAllocatedBytesForCurrentThread() - before, 0);
        ui.MouseButton(false);
    });

    private static void ClickHeader(UITestContext ui, TableProbe probe, int column)
    {
        ui.Click(probe.HeaderCenter(column));
        ui.Frame();
    }

    private static void BuildTable(TableProbe probe, GuiTableFlags flags, string content, Action<GuiTableSortSpecs>? sort = null)
    {
        WidgetTest.BeginTestWindow();
        probe.Top = Gui.GetCursorScreenPos().Y;
        if (Gui.BeginTable("features", Columns, flags))
        {
            Gui.TableSetupColumn("Name", GuiTableColumnFlags.WidthFixed | GuiTableColumnFlags.DefaultSort, 60, 100);
            Gui.TableSetupColumn("Size", GuiTableColumnFlags.None, 0, 101);
            Gui.TableSetupColumn("Kind", GuiTableColumnFlags.None, 0, 102);
            if (Gui.TableGetSortSpecs() is { } specs)
                sort?.Invoke(specs);
            Gui.TableHeadersRow();
            Gui.TableNextRow();
            for (var column = 0; column < Columns; ++column)
            {
                probe.Shown[column] = Gui.TableSetColumnIndex(column);
                probe.Left[column] = Gui.GetCursorScreenPos().X - Gui.GetStyle().CellPadding.X;
                probe.Enabled[column] = (Gui.TableGetColumnFlags(column) & GuiTableColumnFlags.IsEnabled) != 0;
                Gui.Text(column == 0 ? content : "x");
            }

            Gui.EndTable();
            probe.Right = Gui.GetItemRectMax().X;
        }

        Gui.End();
    }

    private sealed class TableProbe
    {
        public readonly float[] Left = new float[Columns];
        public readonly bool[] Enabled = new bool[Columns];
        public readonly bool[] Shown = new bool[Columns];
        public float Top;
        public float Right;

        public float[] Widths()
        {
            var widths = new float[Columns];
            for (var column = 0; column < Columns; ++column)
            {
                var next = Right;
                foreach (var other in Left)
                {
                    if (other > Left[column] && other < next)
                        next = other;
                }

                widths[column] = next - Left[column];
            }

            return widths;
        }

        public Vector2 HeaderCenter(int column) => new(Left[column] + (Widths()[column] * 0.5f), Top + (Gui.GetTextLineHeight() * 0.5f) + Gui.GetStyle().CellPadding.Y);
    }
}
