// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class TabBarTest
{
    private static readonly string[] s_labels = ["Alpha", "Beta", "Gamma"];

    internal static void Select() => UITestContext.Run(static ui =>
    {
        var shown = new bool[s_labels.Length];
        var rects = new GuiRect[s_labels.Length];
        var contentY = 0f;
        var afterY = 0f;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.BeginTabBar("bar"))
            {
                for (var index = 0; index < s_labels.Length; ++index)
                {
                    shown[index] = Gui.BeginTabItem(s_labels[index]);
                    rects[index] = WidgetTest.LastItem();
                    if (shown[index])
                    {
                        contentY = Gui.GetCursorScreenPos().Y;
                        Gui.Text(s_labels[index]);
                        Gui.EndTabItem();
                    }
                }

                Gui.EndTabBar();
            }

            afterY = Gui.GetCursorScreenPos().Y;
            Gui.End();
        };
        ui.Frames(2);
        Test.Bool(shown[0] && !shown[1] && !shown[2]);
        Test.Bool(rects[0].Max.X <= rects[1].Min.X && rects[1].Max.X <= rects[2].Min.X);
        Test.Bool(contentY >= rects[0].Max.Y && afterY > contentY);
        ui.Click(rects[2].Center);
        ui.Frame();
        Test.Bool(!shown[0] && !shown[1] && shown[2]);
        ui.Click(rects[1].Center);
        ui.Frame();
        Test.Bool(shown[1] && !shown[2]);
    });

    internal static void Close() => UITestContext.Run(static ui =>
    {
        bool[] open = [true, true, true];
        var rects = new GuiRect[s_labels.Length];
        var selected = -1;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.BeginTabBar("bar"))
            {
                for (var index = 0; index < s_labels.Length; ++index)
                {
                    if (Gui.BeginTabItem(s_labels[index], ref open[index]))
                    {
                        selected = index;
                        Gui.EndTabItem();
                    }

                    rects[index] = WidgetTest.LastItem();
                }

                Gui.EndTabBar();
            }

            Gui.End();
        };
        ui.Frames(2);
        Test.Int(selected, 0);
        ui.Click(rects[1].Center, GuiMouseButton.Middle);
        ui.Frames(2);
        Test.Bool(open[0] && !open[1] && open[2]);
        ui.MoveMouse(rects[0].Center);
        var close = new Vector2(rects[0].Max.X - ui.Context.Style.FramePadding.X - (Gui.GetFontSize() * 0.5f), rects[0].Center.Y);
        ui.Click(close);
        ui.Frames(2);
        Test.Bool(!open[0] && open[2]);
        Test.Int(selected, 2);
        open[1] = true;
        ui.Frames(2);
        Test.Bool(rects[1].Max.X <= rects[2].Min.X);
    });

    internal static void Reorder() => UITestContext.Run(static ui =>
    {
        var rects = new GuiRect[s_labels.Length];
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.BeginTabBar("bar", GuiTabBarFlags.Reorderable))
            {
                for (var index = 0; index < s_labels.Length; ++index)
                {
                    if (Gui.BeginTabItem(s_labels[index]))
                        Gui.EndTabItem();
                    rects[index] = WidgetTest.LastItem();
                }

                Gui.EndTabBar();
            }

            Gui.End();
        };
        ui.Frames(2);
        ui.Drag(rects[0].Center, new Vector2(rects[1].Max.X - 2, rects[1].Center.Y), 8);
        ui.Frames(2);
        Test.Bool(rects[1].Max.X <= rects[0].Min.X && rects[0].Max.X <= rects[2].Min.X);
    });

    internal static void Fitting() => UITestContext.Run(static ui =>
    {
        const int count = 12;
        var rects = new GuiRect[count];
        var labels = Enumerable.Range(0, count).Select(index => $"Document {index}").ToArray();
        var flags = GuiTabBarFlags.None;
        var barMaxX = 0f;
        var buttonPressed = 0;
        var selectLast = false;
        GuiRect leading = default, trailing = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            barMaxX = Gui.GetWindowPos().X + Gui.GetWindowWidth() - ui.Context.Style.WindowPadding.X;
            if (Gui.BeginTabBar("bar", flags))
            {
                if (Gui.TabItemButton("+", GuiTabItemFlags.Trailing))
                    ++buttonPressed;
                trailing = WidgetTest.LastItem();
                if (Gui.BeginTabItem("Start", GuiTabItemFlags.Leading))
                    Gui.EndTabItem();
                leading = WidgetTest.LastItem();
                for (var index = 0; index < count; ++index)
                {
                    var select = selectLast && index == count - 1 ? GuiTabItemFlags.SetSelected : GuiTabItemFlags.None;
                    if (Gui.BeginTabItem(labels[index], select))
                        Gui.EndTabItem();
                    rects[index] = WidgetTest.LastItem();
                }

                Gui.EndTabBar();
            }

            selectLast = false;
            Gui.End();
        };
        ui.Frames(3);
        Test.Bool(leading.Max.X <= rects[0].Min.X + 1);
        Test.Bool(trailing.Max.X <= barMaxX + 1 && rects[count - 1].Min.X >= trailing.Min.X - 1, $"{trailing} {rects[count - 1]} {barMaxX}");
        Test.Bool(rects[0].Width >= ui.Context.Style.TabMinWidthShrink - 1, $"{rects[0].Width}");
        ui.Click(trailing.Center);
        Test.Int(buttonPressed, 1);

        flags = GuiTabBarFlags.FittingPolicyScroll;
        ui.Frames(3);
        var first = rects[0];
        Test.Bool(rects[count - 1].Min.X > barMaxX);
        selectLast = true;
        ui.Frames(60);
        Test.Bool(rects[count - 1].Max.X <= trailing.Min.X + 1 && rects[count - 1].Min.X >= leading.Max.X, $"{rects[count - 1]}");
        Test.Bool(rects[0].Min.X < first.Min.X, $"{rects[0]} {first}");
    });
}
