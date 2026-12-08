// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class NavTest
{
    private const int ListLength = 40;
    private static readonly string[] s_comboItems = ["Zero", "One", "Two"];

    internal static void Arrows() => UITestContext.Run(static ui =>
    {
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableKeyboard;
        var focused = string.Empty;
        var presses = 0;
        var check = false;
        GuiRect buttonA = default;
        ui.Build = () =>
        {
            focused = string.Empty;
            WidgetTest.BeginTestWindow();
            Gui.Button("A");
            buttonA = WidgetTest.LastItem();
            Track(ref focused, "A");
            Gui.SameLine();
            Gui.Button("B");
            Track(ref focused, "B");
            if (Gui.Button("C"))
                ++presses;
            Track(ref focused, "C");
            Gui.Checkbox("D", ref check);
            Track(ref focused, "D");
            Gui.End();
        };
        ui.Frames(2);
        Test.String(focused, "A");
        Test.Bool(!Gui.IsAnyItemFocused() && !ui.IO.NavVisible && ui.IO.NavActive);
        ui.Key(GuiKey.RightArrow);
        Test.String(focused, "B");
        Test.Bool(Gui.IsAnyItemFocused() && ui.IO.NavVisible && ui.IO.WantCaptureKeyboard);
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "C");
        ui.Key(GuiKey.Space);
        Test.Int(presses, 1);
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "D");
        ui.Key(GuiKey.Space);
        Test.Bool(check);
        ui.Key(GuiKey.UpArrow);
        ui.Key(GuiKey.UpArrow);
        Test.String(focused, "A");
        ui.Key(GuiKey.Escape);
        Test.String(focused, string.Empty);
        ui.Key(GuiKey.DownArrow);
        Test.Bool(focused.Length > 0 && Gui.IsAnyItemFocused());
        ui.Click(buttonA.Center);
        Test.String(focused, "A");
        Test.Bool(!Gui.IsAnyItemFocused());
        ui.Key(GuiKey.Space);
        Test.Int(presses, 1);
    });

    internal static void Tabbing() => UITestContext.Run(static ui =>
    {
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableKeyboard;
        var focused = string.Empty;
        var text = "abc";
        var textActive = false;
        ui.Build = () =>
        {
            focused = string.Empty;
            WidgetTest.BeginTestWindow();
            Gui.Button("One");
            Track(ref focused, "One");
            Gui.Button("Two");
            Track(ref focused, "Two");
            Gui.InputText("Text", ref text);
            Track(ref focused, "Text");
            textActive = Gui.IsItemActive();
            Gui.End();
        };
        ui.Frames(2);
        ui.Key(GuiKey.Tab);
        Test.String(focused, "One");
        Test.Bool(Gui.IsAnyItemFocused());
        ui.Key(GuiKey.Tab);
        Test.String(focused, "Two");
        ui.Key(GuiKey.Tab);
        Test.Bool(focused == "Text" && textActive);
        ui.Type("x");
        Test.String(text, "x");
        ui.Key(GuiKey.Tab);
        Test.Bool(focused == "One" && !textActive);
        ui.Key(GuiKey.Tab, false, true);
        Test.Bool(focused == "Text" && textActive);
        ui.Key(GuiKey.Escape);
        Test.Bool(!textActive && focused == "Text");
        ui.Key(GuiKey.Escape);
        Test.String(focused, string.Empty);
    });

    internal static void Tweak() => UITestContext.Run(static ui =>
    {
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableKeyboard;
        var focused = string.Empty;
        var slider = 0.5f;
        var drag = 5;
        var sliderActive = false;
        ui.Build = () =>
        {
            focused = string.Empty;
            WidgetTest.BeginTestWindow();
            Gui.SliderFloat("Slider", ref slider, 0, 1);
            Track(ref focused, "Slider");
            sliderActive = Gui.IsItemActive();
            Gui.DragInt("Drag", ref drag, 1, 0, 100);
            Track(ref focused, "Drag");
            Gui.End();
        };
        ui.Frames(2);
        ui.Key(GuiKey.DownArrow);
        ui.Key(GuiKey.UpArrow);
        Test.String(focused, "Slider");
        ui.Key(GuiKey.Space);
        Test.Bool(sliderActive);
        ui.Key(GuiKey.RightArrow);
        Test.Float(slider, 0.51, 1e-5);
        ui.Key(GuiKey.RightArrow, false, true);
        Test.Float(slider, 0.61, 1e-5);
        ui.Key(GuiKey.LeftArrow, true);
        Test.Float(slider, 0.609, 1e-5);
        Test.Bool(sliderActive && focused == "Slider");
        ui.Key(GuiKey.Space);
        Test.Bool(!sliderActive);
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "Drag");
        ui.Key(GuiKey.Space);
        ui.Key(GuiKey.RightArrow);
        ui.Key(GuiKey.RightArrow);
        Test.Int(drag, 7);
        ui.Key(GuiKey.Escape);
        ui.Key(GuiKey.RightArrow);
        Test.Int(drag, 7);
        ui.Key(GuiKey.Enter);
        ui.Frame();
        ui.Type("42");
        ui.Key(GuiKey.Enter);
        Test.Int(drag, 42);
        Test.String(focused, "Drag");
    });

    internal static void Menus() => UITestContext.Run(static ui =>
    {
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableKeyboard;
        var focused = string.Empty;
        var opened = 0;
        var recent = 0;
        var editOpen = false;
        ui.Build = () =>
        {
            focused = string.Empty;
            editOpen = false;
            Gui.SetNextWindowPos(new Vector2(100, 100));
            Gui.SetNextWindowSize(new Vector2(320, 240));
            Gui.Begin("Menus", GuiWindowFlags.MenuBar | GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoMove | GuiWindowFlags.NoResize);
            if (Gui.BeginMenuBar())
            {
                var file = Gui.BeginMenu("File");
                Track(ref focused, "File");
                if (file)
                {
                    if (Gui.MenuItem("Open"))
                        ++opened;
                    Track(ref focused, "Open");
                    var submenu = Gui.BeginMenu("Recent");
                    Track(ref focused, "Recent");
                    if (submenu)
                    {
                        if (Gui.MenuItem("One"))
                            ++recent;
                        Track(ref focused, "One");
                        Gui.EndMenu();
                    }

                    Gui.EndMenu();
                }

                editOpen = Gui.BeginMenu("Edit");
                Track(ref focused, "Edit");
                if (editOpen)
                {
                    Gui.MenuItem("Undo");
                    Track(ref focused, "Undo");
                    Gui.EndMenu();
                }

                Gui.EndMenuBar();
            }

            Gui.Button("Body");
            Track(ref focused, "Body");
            Gui.End();
        };
        ui.Frames(2);
        Test.String(focused, "Body");
        ui.Key(GuiKey.LeftAlt);
        ui.Frame();
        Test.String(focused, "File");
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "Open");
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "Recent");
        ui.Key(GuiKey.RightArrow);
        Test.String(focused, "One");
        ui.Key(GuiKey.LeftArrow);
        Test.String(focused, "Recent");
        ui.Key(GuiKey.RightArrow);
        ui.Key(GuiKey.Space);
        ui.Frame();
        Test.Int(recent, 1);
        Test.String(focused, "Body");
        ui.Key(GuiKey.LeftAlt);
        ui.Frame();
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "Open");
        ui.Key(GuiKey.RightArrow);
        ui.Frames(2);
        Test.Bool(editOpen && focused == "Undo");
        ui.Key(GuiKey.Escape);
        Test.Bool(!editOpen && focused == "Body");
        Test.Int(opened, 0);
    });

    internal static void ComboAndChild() => UITestContext.Run(static ui =>
    {
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableKeyboard;
        var focused = string.Empty;
        var item = 1;
        ui.Build = () =>
        {
            focused = string.Empty;
            WidgetTest.BeginTestWindow();
            Gui.SetNextItemWidth(200);
            var comboOpen = Gui.BeginCombo("Combo", s_comboItems[item]);
            Track(ref focused, "Combo");
            if (comboOpen)
            {
                for (var index = 0; index < s_comboItems.Length; ++index)
                {
                    if (Gui.Selectable(s_comboItems[index], index == item))
                        item = index;
                    Track(ref focused, s_comboItems[index]);
                    if (index == item)
                        Gui.SetItemDefaultFocus();
                }

                Gui.EndCombo();
            }
            if (Gui.BeginChild("Child", new Vector2(200, 100), true))
            {
                Gui.Button("Inner1");
                Track(ref focused, "Inner1");
                Gui.Button("Inner2");
                Track(ref focused, "Inner2");
            }

            Gui.EndChild();
            Track(ref focused, "Child");
            Gui.Button("After");
            Track(ref focused, "After");
            Gui.End();
        };
        ui.Frames(3);
        Test.String(focused, "Combo");
        ui.Key(GuiKey.DownArrow);
        ui.Key(GuiKey.UpArrow);
        Test.String(focused, "Combo");
        ui.Key(GuiKey.Space);
        ui.Frame();
        Test.Bool(focused == "One");
        ui.Key(GuiKey.DownArrow);
        ui.Key(GuiKey.Space);
        ui.Frame();
        Test.Int(item, 2);
        Test.String(focused, "Combo");
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "Child");
        ui.Key(GuiKey.Space);
        Test.String(focused, "Inner1");
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "Inner2");
        ui.Key(GuiKey.Escape);
        Test.String(focused, "Child");
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "After");
    });

    internal static void TreeAndPages() => UITestContext.Run(static ui =>
    {
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableKeyboard;
        var focused = string.Empty;
        var nodeOpen = false;
        var scroll = 0f;
        var scrollMax = 0f;
        ui.Build = () =>
        {
            focused = string.Empty;
            WidgetTest.BeginTestWindow();
            nodeOpen = Gui.TreeNode("Node");
            Track(ref focused, "Node");
            if (nodeOpen)
            {
                Gui.Button("Leaf");
                Track(ref focused, "Leaf");
                Gui.TreePop();
            }

            for (var index = 0; index < ListLength; ++index)
            {
                Gui.PushID(index);
                Gui.Button("Row");
                if (Gui.IsItemFocused())
                    focused = index.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Gui.PopID();
            }

            scroll = Gui.GetScrollY();
            scrollMax = Gui.GetScrollMaxY();
            Gui.End();
        };
        ui.Frames(2);
        Test.String(focused, "Node");
        ui.Key(GuiKey.RightArrow);
        Test.Bool(nodeOpen && focused == "Node");
        ui.Key(GuiKey.DownArrow);
        Test.String(focused, "Leaf");
        ui.Key(GuiKey.UpArrow);
        ui.Key(GuiKey.LeftArrow);
        Test.Bool(!nodeOpen && focused == "Node");
        ui.Key(GuiKey.End);
        Test.String(focused, (ListLength - 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
        Test.Bool(scrollMax > 0 && scroll == scrollMax);
        ui.Key(GuiKey.PageUp);
        Test.Bool(int.TryParse(focused, out var row) && row < ListLength - 1 && row > 0);
        ui.Key(GuiKey.Home);
        Test.String(focused, "Node");
        Test.Float(scroll, 0, 0);
    });

    internal static void Windowing() => UITestContext.Run(static ui =>
    {
        var firstFocused = false;
        var secondFocused = false;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(new Vector2(20, 20), GuiCond.FirstUseEver);
            Gui.Begin("First");
            Gui.Button("F");
            firstFocused = Gui.IsWindowFocused();
            Gui.End();
            Gui.SetNextWindowPos(new Vector2(300, 20), GuiCond.FirstUseEver);
            Gui.Begin("Second");
            Gui.Button("S");
            secondFocused = Gui.IsWindowFocused();
            Gui.End();
        };
        ui.Frames(2);
        Test.Bool(secondFocused && !firstFocused);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, true);
        ui.Frame();
        ui.IO.AddKeyEvent(GuiKey.Tab, true);
        ui.Frame();
        ui.IO.AddKeyEvent(GuiKey.Tab, false);
        ui.Frames(20);
        Test.Bool(secondFocused && ui.IO.NavVisible);
        Test.Bool(Gui.GetDrawData().CmdListsCount > 3);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, false);
        ui.Frame();
        Test.Bool(firstFocused && !secondFocused);
    });

    internal static void FocusApiAndGamepad() => UITestContext.Run(static ui =>
    {
        var name = "old";
        var focusNext = false;
        var focused = string.Empty;
        var presses = 0;
        ui.Build = () =>
        {
            focused = string.Empty;
            WidgetTest.BeginTestWindow();
            if (Gui.Button("X"))
                ++presses;
            Track(ref focused, "X");
            if (focusNext)
            {
                Gui.SetKeyboardFocusHere();
                focusNext = false;
            }

            Gui.InputText("Name", ref name);
            Track(ref focused, "Name");
            Gui.End();
        };
        ui.Frames(2);
        focusNext = true;
        ui.Frame();
        ui.Type("hi");
        Test.String(name, "hi");
        Test.String(focused, "Name");
        ui.Key(GuiKey.Enter);
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableGamepad;
        ui.IO.BackendFlags |= GuiBackendFlags.HasGamepad;
        ui.Key(GuiKey.GamepadDpadUp);
        Test.String(focused, "X");
        ui.Key(GuiKey.GamepadFaceDown);
        Test.Int(presses, 1);
    });

    private static void Track(ref string focused, string name)
    {
        if (Gui.IsItemFocused())
            focused = name;
    }
}
