// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class ClipperTest
{
    private const int Rows = 1000;

    internal static void Window()
    {
        using var ui = new UITestContext();
        var (declared, steps, firstShown, lastShown, rowHeight) = (0, 0, -1, -1, 0f);
        var (contentMaxY, start) = (0f, 0f);
        var scroll = 0f;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(new Vector2(10, 10));
            Gui.SetNextWindowSize(new Vector2(300, 200));
            Gui.Begin("Clipped");
            if (scroll > 0)
                Gui.SetScrollY(scroll);
            (declared, steps, firstShown, lastShown) = (0, 0, -1, -1);
            var clipper = new GuiListClipper();
            clipper.Begin(Rows);
            while (clipper.Step())
            {
                ++steps;
                for (var row = clipper.DisplayStart; row < clipper.DisplayEnd; ++row)
                {
                    if (row > 0 && firstShown < 0)
                        firstShown = row;
                    lastShown = row;
                    ++declared;
                    Gui.Text($"Row {row}");
                }
            }

            (rowHeight, start) = (clipper.ItemsHeight, clipper.StartPosY);
            contentMaxY = Gui.GetCursorScreenPos().Y;
            Gui.End();
        };
        ui.Frames(3);
        Test.Float(rowHeight, Gui.GetTextLineHeightWithSpacing(), 0.01);
        Test.Bool(declared > 5 && declared < 20 && steps == 2);
        Test.Float(contentMaxY, start + (Rows * rowHeight), 0.5);

        scroll = 500 * rowHeight;
        ui.Frames(2);
        Test.Bool(firstShown >= 495 && firstShown <= 500 && lastShown < 520, $"rows {firstShown} to {lastShown}");
        Test.Float(contentMaxY, start + (Rows * rowHeight), 0.5);
    }

    internal static void Table()
    {
        using var ui = new UITestContext();
        var (first, last, declared) = (-1, -1, 0);
        var rowTops = new float[Rows];
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(new Vector2(10, 10));
            Gui.SetNextWindowSize(new Vector2(400, 300));
            Gui.Begin("Table");
            if (Gui.BeginTable("rows", 2, GuiTableFlags.ScrollY | GuiTableFlags.RowBg))
            {
                Gui.TableSetupScrollFreeze(0, 1);
                Gui.TableSetupColumn("A");
                Gui.TableSetupColumn("B");
                Gui.TableHeadersRow();
                (first, last, declared) = (-1, -1, 0);
                var clipper = new GuiListClipper();
                clipper.Begin(Rows);
                while (clipper.Step())
                {
                    for (var row = clipper.DisplayStart; row < clipper.DisplayEnd; ++row)
                    {
                        Gui.TableNextRow();
                        Gui.TableNextColumn();
                        rowTops[row] = Gui.GetCursorScreenPos().Y;
                        Gui.Text($"{row}");
                        Gui.TableNextColumn();
                        Gui.Text("value");
                        first = first < 0 ? row : first;
                        last = row;
                        ++declared;
                    }
                }

                Gui.EndTable();
            }

            Gui.End();
        };
        ui.Frames(3);
        Test.Bool(first == 0 && declared > 5 && declared < 30, $"{declared} rows declared");
        var spacing = rowTops[2] - rowTops[1];
        Test.Bool(spacing > 0);
        Test.Float(rowTops[last] - rowTops[1], (last - 1) * spacing, 0.5);
    }
}
