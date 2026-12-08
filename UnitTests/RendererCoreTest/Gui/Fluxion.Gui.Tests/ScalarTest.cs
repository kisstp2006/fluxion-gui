// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class ScalarTest
{
    private const float Width = 200;

    internal static void Types() => UITestContext.Run(static ui =>
    {
        byte small = 250;
        long big = 1L << 40;
        ushort slider = 0;
        sbyte typed = 0;
        double precise = 0.5;
        GuiRect smallRect = default, sliderRect = default, typedRect = default, bigRect = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.SetNextItemWidth(Width);
            Gui.DragScalar("Byte", ref small, 1);
            smallRect = WidgetTest.LastItem();
            Gui.SetNextItemWidth(Width);
            Gui.DragScalar("Long", ref big, 1);
            bigRect = WidgetTest.LastItem();
            Gui.SetNextItemWidth(Width);
            Gui.SliderScalar("UShort", ref slider, (ushort)0, (ushort)1000);
            sliderRect = WidgetTest.LastItem();
            Gui.SetNextItemWidth(Width);
            Gui.InputScalar("SByte", ref typed);
            typedRect = WidgetTest.LastItem();
            Gui.InputScalar("Double", ref precise, 0.25, 1, "%.2f");
            Gui.End();
        };
        ui.Frames(2);
        ui.Drag(smallRect.Center, smallRect.Center + new Vector2(40, 0));
        Test.Int(small, byte.MaxValue);
        ui.Frames(30);
        ui.Drag(smallRect.Center, smallRect.Center - new Vector2(300, 0), 12);
        Test.Int(small, 0);
        ui.Drag(bigRect.Center, bigRect.Center + new Vector2(10, 0));
        Test.Int(big, (1L << 40) + 10);
        ui.Click(new Vector2(sliderRect.Min.X + Width - 2, sliderRect.Center.Y));
        Test.Int(slider, 1000);
        ui.Click(new Vector2(typedRect.Min.X + 10, typedRect.Center.Y));
        ui.Type("300");
        Test.Int(typed, sbyte.MaxValue);
        Test.Float(precise, 0.5, 0);
    });

    internal static void TypeIntoDragAndSlider() => UITestContext.Run(static ui =>
    {
        var dragged = 1.5f;
        var slid = 10;
        var clamped = 0f;
        GuiRect dragRect = default, sliderRect = default, clampRect = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.SetNextItemWidth(Width);
            Gui.DragFloat("Drag", ref dragged, 0.1f);
            dragRect = WidgetTest.LastItem();
            Gui.SetNextItemWidth(Width);
            Gui.SliderInt("Slider", ref slid, 0, 100);
            sliderRect = WidgetTest.LastItem();
            Gui.SetNextItemWidth(Width);
            Gui.SliderFloat("Clamped", ref clamped, 0, 1, "%.2f", GuiSliderFlags.ClampOnInput);
            clampRect = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        ui.DoubleClick(dragRect.Center);
        ui.Frames(2);
        ui.Type("7.25");
        ui.Key(GuiKey.Enter);
        Test.Float(dragged, 7.25, 1e-6);
        ui.Frames(2);
        Test.Bool(ui.Context.TempInputId == 0);

        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, true);
        ui.Click(sliderRect.Center);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, false);
        ui.Frames(2);
        ui.Type("42");
        ui.Key(GuiKey.Enter);
        Test.Int(slid, 42);

        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, true);
        ui.Click(clampRect.Center);
        ui.IO.AddKeyEvent(GuiKey.LeftCtrl, false);
        ui.Frames(2);
        ui.Type("5");
        ui.Key(GuiKey.Enter);
        Test.Float(clamped, 1, 1e-6);
    });

    internal static void RangesAndVertical() => UITestContext.Run(static ui =>
    {
        float low = 2, high = 4;
        var level = 0;
        var wrapped = 9;
        GuiRect rangeRect = default, verticalRect = default, wrapRect = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.SetNextItemWidth(Width);
            Gui.DragFloatRange2("Range", ref low, ref high, 0.1f, 0, 10);
            rangeRect = WidgetTest.LastItem();
            Gui.VSliderInt("##level", new Vector2(20, 100), ref level, 0, 10);
            verticalRect = WidgetTest.LastItem();
            Gui.SetNextItemWidth(Width);
            Gui.DragInt("Wrap", ref wrapped, 1, 0, 9, "%d", GuiSliderFlags.WrapAround);
            wrapRect = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        var lowCenter = new Vector2(rangeRect.Min.X + (Width * 0.25f), rangeRect.Center.Y);
        ui.Drag(lowCenter, lowCenter + new Vector2(100, 0), 10);
        Test.Float(low, high, 1e-6);
        Test.Float(high, 4, 1e-6);
        ui.Click(new Vector2(verticalRect.Center.X, verticalRect.Min.Y + 2));
        Test.Int(level, 10);
        ui.Click(new Vector2(verticalRect.Center.X, verticalRect.Max.Y - 2));
        Test.Int(level, 0);
        ui.Drag(wrapRect.Center, wrapRect.Center + new Vector2(2, 0), 2);
        Test.Int(wrapped, 1);
    });
}
