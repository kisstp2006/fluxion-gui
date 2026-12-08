// SPDX-License-Identifier: BSD-2-Clause
using System.Globalization;

namespace Fluxion.Gui.Tests;

internal static class MultiSelectTest
{
    private const int ItemCount = 10;
    private const int LongListCount = 1000;
    private const float VoidY = 360;
    private static readonly string[] s_labels = CreateLabels(LongListCount);

    internal static void Mouse() => UITestContext.Run(static ui =>
    {
        var selection = new GuiSelectionBasicStorage();
        var rects = new GuiRect[ItemCount];
        var toggled = 0;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            toggled = BuildList(selection, GuiMultiSelectFlags.ClearOnEscape | GuiMultiSelectFlags.ClearOnClickVoid, rects);
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(rects[2].Center);
        Test.String(Selected(selection), "2");
        Test.Int(toggled, 0);
        CtrlClick(ui, rects[5].Center);
        Test.String(Selected(selection), "2 5");
        ShiftClick(ui, rects[7].Center, false);
        Test.String(Selected(selection), "5 6 7");
        ShiftClick(ui, rects[0].Center, true);
        Test.String(Selected(selection), "0 1 2 3 4 5 6 7");
        CtrlClick(ui, rects[3].Center);
        Test.String(Selected(selection), "0 1 2 4 5 6 7");
        ui.Key(GuiKey.A, true);
        Test.Int(selection.Size, ItemCount);
        ui.Key(GuiKey.Escape);
        Test.Int(selection.Size, 0);
        ui.Click(rects[4].Center);
        Test.String(Selected(selection), "4");
        ui.Click(new Vector2(rects[4].Center.X, VoidY));
        Test.Int(selection.Size, 0);
        ui.Click(rects[1].Center, GuiMouseButton.Right);
        Test.String(Selected(selection), "1");
    });

    internal static void Keyboard() => UITestContext.Run(static ui =>
    {
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableKeyboard;
        var selection = new GuiSelectionBasicStorage();
        var rects = new GuiRect[ItemCount];
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            BuildList(selection, GuiMultiSelectFlags.None, rects);
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(rects[0].Center);
        ui.Key(GuiKey.DownArrow);
        Test.String(Selected(selection), "1");
        ui.Key(GuiKey.DownArrow, false, true);
        ui.Key(GuiKey.DownArrow, false, true);
        Test.String(Selected(selection), "1 2 3");
        ui.Key(GuiKey.DownArrow, true);
        Test.String(Selected(selection), "1 2 3");
        ui.Key(GuiKey.Space, true);
        Test.String(Selected(selection), "1 2 3 4");
        ui.Key(GuiKey.UpArrow, false, true);
        Test.String(Selected(selection), "3 4");
        ui.Key(GuiKey.UpArrow);
        Test.String(Selected(selection), "2");
        ui.Key(GuiKey.Tab);
        ui.Key(GuiKey.Tab, false, true);
        Test.Int(selection.Size, 1);
    });

    internal static void BoxSelect() => UITestContext.Run(static ui =>
    {
        var selection = new GuiSelectionBasicStorage();
        var rects = new GuiRect[ItemCount];
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            BuildList(selection, GuiMultiSelectFlags.BoxSelect1d | GuiMultiSelectFlags.ClearOnClickVoid, rects);
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(rects[0].Center);
        ui.Drag(new Vector2(rects[0].Center.X, VoidY), rects[3].Center, 6);
        ui.Frame();
        Test.String(Selected(selection), "3 4 5 6 7 8 9");
        Test.Bool(!Gui.IsAnyItemActive());
        ui.Drag(rects[1].Center, rects[2].Center, 4);
        ui.Frame();
        Test.String(Selected(selection), "1 2");
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, true);
        ui.Drag(new Vector2(rects[0].Center.X, VoidY), rects[8].Center, 4);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, false);
        ui.Frame();
        Test.String(Selected(selection), "1 2 8 9");
    });

    internal static void ClipperAndRange() => UITestContext.Run(static ui =>
    {
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableKeyboard;
        var selection = new GuiSelectionBasicStorage();
        GuiRect first = default;
        var submitted = 0;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            var io = Gui.BeginMultiSelect(GuiMultiSelectFlags.None, selection.Size, LongListCount);
            selection.ApplyRequests(io);
            var clipper = default(GuiListClipper);
            clipper.Begin(LongListCount);
            if (io.RangeSrcItem != Gui.SelectionUserDataInvalid)
                clipper.IncludeItemByIndex((int)io.RangeSrcItem);
            submitted = 0;
            while (clipper.Step())
            {
                for (var index = clipper.DisplayStart; index < clipper.DisplayEnd; ++index)
                {
                    Gui.SetNextItemSelectionUserData(index);
                    Gui.Selectable(s_labels[index], selection.Contains((uint)index));
                    if (index == 0)
                        first = WidgetTest.LastItem();
                    ++submitted;
                }
            }

            selection.ApplyRequests(Gui.EndMultiSelect());
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(first.Center);
        ui.Key(GuiKey.End, false, true);
        ui.Frame();
        Test.Int(selection.Size, LongListCount);
        Test.Bool(submitted < LongListCount / 10);
        ui.Key(GuiKey.UpArrow, false, true);
        Test.Int(selection.Size, LongListCount - 1);
        Test.Bool(selection.Contains(0) && !selection.Contains(LongListCount - 1));
        ui.Key(GuiKey.Home);
        Test.String(Selected(selection), "0");
        var iterator = 0;
        Test.Bool(selection.GetNextSelectedItem(ref iterator, out var id) && id == 0 && !selection.GetNextSelectedItem(ref iterator, out _));
    });

    internal static void TreeAndExternal() => UITestContext.Run(static ui =>
    {
        var flags = new bool[ItemCount];
        var external = new GuiSelectionExternalStorage { AdapterSetItemSelected = (index, selected) => flags[index] = selected };
        var rects = new GuiRect[ItemCount];
        var open = new bool[ItemCount];
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            var io = Gui.BeginMultiSelect(GuiMultiSelectFlags.None, -1, ItemCount);
            external.ApplyRequests(io);
            for (var index = 0; index < ItemCount; ++index)
            {
                Gui.SetNextItemSelectionUserData(index);
                var nodeFlags = GuiTreeNodeFlags.OpenOnArrow | GuiTreeNodeFlags.NoTreePushOnOpen | (flags[index] ? GuiTreeNodeFlags.Selected : GuiTreeNodeFlags.None);
                open[index] = Gui.TreeNodeEx(s_labels[index], nodeFlags);
                rects[index] = WidgetTest.LastItem();
            }

            external.ApplyRequests(Gui.EndMultiSelect());
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(rects[0].Center);
        CtrlClick(ui, rects[2].Center);
        Test.Bool(flags[0] && !flags[1] && flags[2] && !open[0]);
        ui.Click(new Vector2(rects[1].Min.X + 4, rects[1].Center.Y));
        Test.Bool(open[1] && flags[0] && !flags[1] && flags[2]);
        ui.Key(GuiKey.A, true);
        Test.Bool(Array.TrueForAll(flags, static selected => selected));
    });

    private static int BuildList(GuiSelectionBasicStorage selection, GuiMultiSelectFlags flags, GuiRect[] rects)
    {
        var io = Gui.BeginMultiSelect(flags, selection.Size, rects.Length);
        selection.ApplyRequests(io);
        var toggled = 0;
        for (var index = 0; index < rects.Length; ++index)
        {
            Gui.SetNextItemSelectionUserData(index);
            Gui.Selectable(s_labels[index], selection.Contains((uint)index));
            rects[index] = WidgetTest.LastItem();
            if (Gui.IsItemToggledSelection())
                ++toggled;
        }

        selection.ApplyRequests(Gui.EndMultiSelect());
        return toggled;
    }

    private static void CtrlClick(UITestContext ui, Vector2 position)
    {
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, true);
        ui.Click(position);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, false);
        ui.Frame();
    }

    private static void ShiftClick(UITestContext ui, Vector2 position, bool ctrl)
    {
        ui.IO.AddKeyEvent(GuiKey.LeftShift, true);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, ctrl);
        ui.Click(position);
        ui.IO.AddKeyEvent(GuiKey.LeftShift, false);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, false);
        ui.Frame();
    }

    private static string Selected(GuiSelectionBasicStorage selection)
    {
        var iterator = 0;
        var text = string.Empty;
        while (selection.GetNextSelectedItem(ref iterator, out var id))
            text += (text.Length > 0 ? " " : string.Empty) + id.ToString(CultureInfo.InvariantCulture);
        return text;
    }

    private static string[] CreateLabels(int count)
    {
        var labels = new string[count];
        for (var index = 0; index < count; ++index)
            labels[index] = "Item " + index.ToString(CultureInfo.InvariantCulture);
        return labels;
    }
}
