// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class ColorPickerTest
{
    private const float PickerWidth = 200;
    internal static void ColorPicker() => UITestContext.Run(static ui =>
    {
        var color = GuiColor.FromBytes(200, 50, 50);
        var origin = Vector2.Zero;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            origin = Gui.GetCursorScreenPos();
            Gui.SetNextItemWidth(PickerWidth);
            Gui.ColorPicker4("##picker", ref color, GuiColorEditFlags.NoSidePreview);
            Gui.End();
        };
        ui.Frames(2);
        var bars = Gui.GetFrameHeight();
        var spacing = Gui.GetStyle().ItemInnerSpacing.X;
        var square = PickerWidth - (2 * (bars + spacing));
        ui.Click(origin + new Vector2(square - 1, 0));
        ExpectBytes(color, 255, 0, 0, 2);
        ui.Click(origin + new Vector2(square + spacing + (bars * 0.5f), float.Floor(square / 3)));
        ExpectBytes(color, 0, 255, 0, 6);
        ui.Click(origin + new Vector2(0, square - 1));
        ExpectBytes(color, 0, 0, 0, 2);
        ui.Click(origin + new Vector2(square - 1, 0));
        ExpectBytes(color, 0, 255, 0, 6);
        ui.Click(origin + new Vector2(square + bars + (2 * spacing) + (bars * 0.5f), square - 1));
        Test.Float(color.W, 0, 0.01f);
        var style = Gui.GetStyle();
        var hex = origin + new Vector2(20, square + style.ItemSpacing.Y + (2 * (bars + style.ItemSpacing.Y)) + (bars * 0.5f));
        ui.Click(hex);
        ui.Key(GuiKey.A, ctrl: true);
        ui.Type("3366CC80");
        ExpectBytes(color, 0x33, 0x66, 0xCC, 0);
        Test.Int(new GuiColorBytes(color).Alpha, 0x80);
        ui.Key(GuiKey.Enter);
    });

    internal static void ColorPickerWheel() => UITestContext.Run(static ui =>
    {
        var color = GuiColor.FromBytes(0, 0, 255);
        var origin = Vector2.Zero;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            origin = Gui.GetCursorScreenPos();
            Gui.SetNextItemWidth(PickerWidth);
            Gui.ColorPicker3("##wheel", ref color, GuiColorEditFlags.PickerHueWheel | GuiColorEditFlags.NoSidePreview | GuiColorEditFlags.NoInputs);
            Gui.End();
        };
        ui.Frames(2);
        var bars = Gui.GetFrameHeight();
        var size = PickerWidth;
        var center = origin + new Vector2(size * 0.5f);
        var ring = (size * 0.5f) - (bars * 0.4f);
        ui.Click(center + new Vector2(ring, 0));
        ExpectBytes(color, 255, 0, 0, 2);
        ui.Click(center + new Vector2(0, ring));
        ExpectBytes(color, 128, 255, 0, 6);
        ui.Click(center + new Vector2(-ring * 0.3f, ring * 0.3f));
        var colorBytes = new GuiColorBytes(color);
        Test.Bool(colorBytes.Green > colorBytes.Blue && colorBytes.Green < 255);
    });

    internal static void ColorEditPopup() => UITestContext.Run(static ui =>
    {
        var color = GuiColor.FromBytes(10, 20, 30);
        var open = false;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.ColorEdit4("Color", ref color);
            Gui.PushID("Color");
            open = Gui.IsPopupOpen("picker");
            Gui.PopID();
            Gui.End();
        };
        ui.Frames(2);
        var height = Gui.GetFrameHeight();
        Test.Bool(!open);
        var window = new Vector2(100, 100) + Gui.GetStyle().WindowPadding;
        var itemWidth = float.Floor(320 * 0.65f);
        var previewCenter = window + new Vector2(itemWidth - (height * 0.5f), height * 0.5f);
        ui.Click(previewCenter);
        ui.Frame();
        Test.Bool(open);
        ui.Frames(3);
        var before = GC.GetAllocatedBytesForCurrentThread();
        ui.Frames(20);
        Test.Int(GC.GetAllocatedBytesForCurrentThread() - before, 0);
        ui.Key(GuiKey.Escape);
        Test.Bool(!open);
    });

    private static void ExpectBytes(Vector4 color, int red, int green, int blue, int tolerance)
    {
        var colorBytes = new GuiColorBytes(color);
        Test.Bool(int.Abs(colorBytes.Red - red) <= tolerance && int.Abs(colorBytes.Green - green) <= tolerance && int.Abs(colorBytes.Blue - blue) <= tolerance);
    }
}
