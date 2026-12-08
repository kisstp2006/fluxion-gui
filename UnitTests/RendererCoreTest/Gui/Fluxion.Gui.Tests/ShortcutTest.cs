// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class ShortcutTest
{
    private const GuiKey Save = GuiKey.ModCtrl | GuiKey.S;
    private const GuiKey Open = GuiKey.ModCtrl | GuiKey.O;
    private const GuiKey Go = GuiKey.ModCtrl | GuiKey.G;
    private const int HoverFrames = 60;
    private const int HoldFrames = 60;
    private const int MinimumRepeats = 5;

    internal static void Routing() => UITestContext.Run(static ui =>
    {
        var (left, leftOpen, right, child, global, over) = (0, 0, 0, 0, 0, 0);
        var childAsks = false;
        var overFocused = false;
        GuiRect leftButton = default, childButton = default;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(new Vector2(20, 20), GuiCond.FirstUseEver);
            Gui.SetNextWindowSize(new Vector2(260, 260), GuiCond.FirstUseEver);
            Gui.Begin("Left");
            if (Gui.Shortcut(Save))
                ++left;
            if (Gui.Shortcut(Open))
                ++leftOpen;
            Gui.Button("Focus");
            leftButton = WidgetTest.LastItem();
            if (Gui.BeginChild("Inner", new Vector2(200, 100), true))
            {
                if (childAsks && Gui.Shortcut(Save))
                    ++child;
                Gui.Button("InChild");
                childButton = WidgetTest.LastItem();
            }

            Gui.EndChild();
            Gui.End();
            Gui.SetNextWindowPos(new Vector2(320, 20), GuiCond.FirstUseEver);
            Gui.Begin("Right");
            if (Gui.Shortcut(Save))
                ++right;
            if (Gui.Shortcut(Go, GuiInputFlags.RouteGlobal))
                ++global;
            if (Gui.Shortcut(Open, overFocused ? GuiInputFlags.RouteGlobal | GuiInputFlags.RouteOverFocused : GuiInputFlags.RouteGlobal))
                ++over;
            Gui.End();
        };
        ui.Frames(2);
        ui.Key(GuiKey.S, true);
        Test.Bool(right == 1 && left == 0);
        ui.Key(GuiKey.G, true);
        Test.Int(global, 1);
        ui.Click(leftButton.Center);
        ui.Key(GuiKey.S, true);
        Test.Bool(left == 1 && right == 1);
        ui.Key(GuiKey.G, true);
        Test.Int(global, 2);
        ui.Key(GuiKey.O, true);
        Test.Bool(leftOpen == 1 && over == 0);
        overFocused = true;
        ui.Frame();
        ui.Key(GuiKey.O, true);
        Test.Bool(leftOpen == 1 && over == 1);
        ui.Click(childButton.Center);
        ui.Key(GuiKey.S, true);
        Test.Bool(left == 2 && child == 0);
        childAsks = true;
        ui.Frame();
        ui.Key(GuiKey.S, true);
        Test.Bool(left == 2 && child == 1);
        ui.Key(GuiKey.S, true, true);
        ui.Key(GuiKey.S);
        Test.Bool(left == 2 && child == 1 && right == 1);
    });

    internal static void TextField() => UITestContext.Run(static ui =>
    {
        var text = "abc";
        var (letter, save, copy, cutOverActive) = (0, 0, 0, 0);
        var active = false;
        GuiRect field = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.InputText("Field", ref text);
            field = WidgetTest.LastItem();
            active = Gui.IsItemActive();
            if (Gui.Shortcut(GuiKey.G))
                ++letter;
            if (Gui.Shortcut(Save))
                ++save;
            if (Gui.Shortcut(GuiKey.ModCtrl | GuiKey.C))
                ++copy;
            if (Gui.Shortcut(GuiKey.ModCtrl | GuiKey.X, GuiInputFlags.RouteGlobal | GuiInputFlags.RouteOverActive))
                ++cutOverActive;
            Gui.End();
        };
        ui.Frames(2);
        ui.Key(GuiKey.G);
        ui.Key(GuiKey.C, true);
        Test.Bool(letter == 1 && copy == 1);
        ui.Click(field.Center);
        Test.Bool(active && ui.IO.WantTextInput);
        ui.Key(GuiKey.G);
        Test.Int(letter, 1);
        ui.Key(GuiKey.S, true);
        Test.Int(save, 1);
        ui.Key(GuiKey.C, true);
        Test.Int(copy, 1);
        ui.Key(GuiKey.X, true);
        Test.Int(cutOverActive, 1);
        Test.Bool(active);
    });

    internal static void ItemShortcut() => UITestContext.Run(static ui =>
    {
        var presses = 0;
        var check = false;
        var text = "old";
        var textActive = false;
        GuiRect button = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.SetNextItemShortcut(GuiKey.ModCtrl | GuiKey.B, GuiInputFlags.Tooltip);
            if (Gui.Button("Bold"))
                ++presses;
            button = WidgetTest.LastItem();
            Gui.SetNextItemShortcut(GuiKey.ModCtrl | GuiKey.K);
            Gui.Checkbox("Check", ref check);
            Gui.SetNextItemShortcut(GuiKey.ModCtrl | GuiKey.F);
            Gui.InputText("Find", ref text);
            textActive = Gui.IsItemActive();
            Gui.End();
        };
        ui.Frames(2);
        ui.Key(GuiKey.B, true);
        Test.Int(presses, 1);
        Test.Bool(!ui.IO.NavVisible);
        ui.Key(GuiKey.K, true);
        Test.Bool(check);
        ui.Key(GuiKey.K, true);
        Test.Bool(!check);
        ui.Key(GuiKey.F, true);
        Test.Bool(textActive);
        ui.Type("new");
        Test.String(text, "new");
        ui.Key(GuiKey.Enter);
        Test.Bool(!textActive);
        ui.MoveMouse(new Vector2(1, 1));
        ui.Frames(2);
        var listsBefore = Gui.GetDrawData().CmdListsCount;
        ui.MoveMouse(button.Center);
        ui.Frames(HoverFrames);
        Test.Int(Gui.GetDrawData().CmdListsCount, listsBefore + 1);
        Test.Int(presses, 1);
    });

    internal static void RepeatAndNames() => UITestContext.Run(static ui =>
    {
        var (repeats, once, ctrlAlone, ctrlClick) = (0, 0, 0, 0);
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.Shortcut(GuiKey.ModCtrl | GuiKey.R, GuiInputFlags.Repeat))
                ++repeats;
            if (Gui.Shortcut(GuiKey.ModCtrl | GuiKey.R))
                ++once;
            if (Gui.IsKeyChordPressed(GuiKey.ModCtrl))
                ++ctrlAlone;
            if (Gui.IsKeyChordPressed(GuiKey.ModCtrl | GuiKey.MouseLeft))
                ++ctrlClick;
            Gui.End();
        };
        ui.Frames(2);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, true);
        ui.Frame();
        Test.Int(ctrlAlone, 1);
        ui.IO.AddKeyEvent(GuiKey.R, true);
        ui.Frames(HoldFrames);
        Test.Bool(repeats > MinimumRepeats && once == 1);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, false);
        ui.Frame();
        var held = repeats;
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, true);
        ui.Frames(HoldFrames);
        Test.Bool(repeats == held && once == 1);
        ui.IO.AddKeyEvent(GuiKey.R, false);
        ui.MouseButton(true);
        ui.MouseButton(false);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, false);
        ui.Frame();
        Test.Int(ctrlClick, 1);
        Test.String(Gui.GetKeyChordName(GuiKey.ModCtrl | GuiKey.ModShift | GuiKey.S), "Ctrl+Shift+S");
        Test.String(Gui.GetKeyChordName(GuiKey.ModCtrl), "Ctrl");
        Test.String(Gui.GetKeyChordName(GuiKey.ModAlt | GuiKey.Digit1), "Alt+1");
        Test.String(Gui.GetKeyChordName(GuiKey.LeftShift), "Shift+LeftShift");
        Test.String(Gui.GetKeyName(GuiKey.F5), "F5");
        Test.Bool(ReferenceEquals(Gui.GetKeyChordName(Save), Gui.GetKeyChordName(Save)));
    });
}
