// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class WidgetTest
{
    private static readonly Vector2 s_pos = new(100, 100);
    private static readonly Vector2 s_size = new(320, 300);

    public static void BeginTestWindow(string name = "Widgets")
    {
        Gui.SetNextWindowPos(s_pos);
        Gui.SetNextWindowSize(s_size);
        Gui.Begin(name, GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoMove | GuiWindowFlags.NoResize);
    }

    public static GuiRect LastItem() => new(Gui.GetItemRectMin(), Gui.GetItemRectMax());
    internal static void Button() => UITestContext.Run(static ui =>
    {
        var presses = 0;
        var active = false;
        var hovered = false;
        var rect = default(GuiRect);
        ui.Build = () =>
        {
            BeginTestWindow();
            if (Gui.Button("Press"))
                ++presses;
            (rect, active, hovered) = (LastItem(), Gui.IsItemActive(), Gui.IsItemHovered());
            Gui.End();
        };
        ui.Frames(2);
        ui.MoveMouse(rect.Center);
        Test.Bool(hovered && !active);
        ui.MouseButton(true);
        Test.Bool(active && presses == 0);
        ui.MouseButton(false);
        Test.Int(presses, 1);
        ui.Frame();
        Test.Int(presses, 1);
        ui.MoveMouse(rect.Center);
        ui.MouseButton(true);
        ui.MoveMouse(rect.Max + new Vector2(50));
        ui.MouseButton(false);
        Test.Int(presses, 1);
    });

    internal static void Checkbox() => UITestContext.Run(static ui =>
    {
        var value = false;
        var radio = 0;
        GuiRect check = default, radioB = default;
        ui.Build = () =>
        {
            BeginTestWindow();
            Gui.Checkbox("Check", ref value);
            check = LastItem();
            Gui.RadioButton("A", ref radio, 0);
            Gui.RadioButton("B", ref radio, 1);
            radioB = LastItem();
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(check.Center);
        Test.Bool(value);
        ui.Click(check.Center);
        Test.Bool(!value);
        ui.Click(radioB.Center);
        Test.Int(radio, 1);
    });

    internal static void Slider() => UITestContext.Run(static ui =>
    {
        var value = 0.0f;
        var integer = 0;
        var vector = Vector2.Zero;
        GuiRect slider = default, sliderInt = default, vectorRect = default;
        ui.Build = () =>
        {
            BeginTestWindow();
            Gui.SetNextItemWidth(200);
            Gui.SliderFloat("Float", ref value, 0, 10);
            slider = LastItem();
            Gui.SetNextItemWidth(200);
            Gui.SliderInt("Int", ref integer, 0, 4);
            sliderInt = LastItem();
            Gui.SetNextItemWidth(200);
            Gui.SliderFloat2("Vector2", ref vector, 0, 1);
            vectorRect = LastItem();
            Gui.End();
        };
        ui.Frames(2);
        var centerY = slider.Center.Y;
        ui.Drag(new Vector2(slider.Min.X + 2, centerY), new Vector2(slider.Min.X + 100, centerY));
        Test.Bool(value > 4 && value < 6);
        ui.Drag(new Vector2(slider.Min.X + 100, centerY), new Vector2(slider.Min.X - 50, centerY));
        Test.Float(value, 0, 0);
        ui.Drag(new Vector2(slider.Min.X + 100, centerY), new Vector2(slider.Min.X + 400, centerY));
        Test.Float(value, 10, 0);
        ui.Click(new Vector2(sliderInt.Min.X + 150, sliderInt.Center.Y));
        Test.Int(integer, 3);
        ui.Click(new Vector2(vectorRect.Min.X + 190, vectorRect.Center.Y));
        Test.Bool(vector.Y > 0.8f && vector.X == 0);
    });

    internal static void Drag() => UITestContext.Run(static ui =>
    {
        var value = 1.0f;
        var integer = 5;
        GuiRect dragRect = default, dragInt = default;
        ui.Build = () =>
        {
            BeginTestWindow();
            Gui.DragFloat("Float", ref value, 0.5f);
            dragRect = LastItem();
            Gui.DragInt("Int", ref integer, 1, 0, 10);
            dragInt = LastItem();
            Gui.End();
        };
        ui.Frames(2);
        ui.Drag(dragRect.Center, dragRect.Center + new Vector2(20, 0));
        Test.Float(value, 11, 1e-4);
        ui.Drag(dragInt.Center, dragInt.Center + new Vector2(-100, 0));
        Test.Int(integer, 0);
    });

    internal static void Combo() => UITestContext.Run(static ui =>
    {
        var current = 0;
        var changed = false;
        var comboRect = default(GuiRect);
        string[] items = ["Zero", "One", "Two"];
        ui.Build = () =>
        {
            BeginTestWindow();
            changed |= Gui.Combo("Combo", ref current, items);
            comboRect = LastItem();
            Gui.End();
        };
        ui.Frames(2);
        var frame = comboRect;
        ui.Click(comboRect.Min + new Vector2(10, 5));
        ui.Frame();
        Test.Int(Gui.GetDrawData().CmdLists.Count, 2);
        comboRect = frame;
        var popupItem = new Vector2(comboRect.Min.X + 20, comboRect.Max.Y + Gui.GetStyle().WindowPadding.Y + (Gui.GetTextLineHeightWithSpacing() * 2) + 4);
        ui.Click(popupItem);
        ui.Frame();
        Test.Int(current, 2);
        Test.Bool(changed);
        Test.Int(Gui.GetCurrentContext()!.DrawData.CmdListsCount, 1);
    });

    internal static void TreeNode() => UITestContext.Run(static ui =>
    {
        var open = false;
        var header = false;
        GuiRect node = default, headerRect = default;
        ui.Build = () =>
        {
            BeginTestWindow();
            open = Gui.TreeNode("Node");
            node = LastItem();
            if (open)
            {
                Gui.Text("Child");
                Gui.TreePop();
            }

            header = Gui.CollapsingHeader("Header", GuiTreeNodeFlags.DefaultOpen);
            headerRect = LastItem();
            Gui.End();
        };
        ui.Frames(2);
        Test.Bool(!open && header);
        ui.Click(node.Min + new Vector2(4, 4));
        Test.Bool(open);
        ui.Frame();
        ui.Click(headerRect.Min + new Vector2(30, 4));
        Test.Bool(!header);
        ui.Click(node.Min + new Vector2(4, 4));
        Test.Bool(!open);
    });
}
