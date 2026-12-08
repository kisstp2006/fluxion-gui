// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class IdAndLayoutTest
{
    private static readonly Vector2 s_windowPos = new(100, 50);
    private static readonly Vector2 s_windowSize = new(300, 400);
    internal static void IdStack() => UITestContext.Run(static ui =>
    {
        uint plain = 0, hidden = 0, other = 0, sharedA = 0, sharedB = 0, pushedString = 0, pushedInt = 0, popped = 0, windowB = 0;
        ui.Build = () =>
        {
            Gui.Begin("A");
            plain = Gui.GetID("Label");
            hidden = Gui.GetID("Label##1");
            other = Gui.GetID("Label##2");
            sharedA = Gui.GetID("Visible###Stable");
            sharedB = Gui.GetID("Changed###Stable");
            Gui.PushID("scope");
            pushedString = Gui.GetID("Label");
            Gui.PopID();
            Gui.PushID(7);
            pushedInt = Gui.GetID("Label");
            Gui.PopID();
            popped = Gui.GetID("Label");
            Gui.End();
            Gui.Begin("B");
            windowB = Gui.GetID("Label");
            Gui.End();
        };
        ui.Frame();
        Test.Bool(plain != hidden && hidden != other && plain != other);
        Test.Bool(sharedA == sharedB);
        Test.Bool(pushedString != plain && pushedInt != plain && pushedInt != pushedString);
        Test.Bool(popped == plain);
        Test.Bool(windowB != plain);
    });

    internal static void Layout() => UITestContext.Run(static ui =>
    {
        Vector2 start = default, afterText = default, sameLine = default, afterButton = default, indented = default, groupSize = default, afterGroup = default, avail = default;
        var buttonRect = default(GuiRect);
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(s_windowPos);
            Gui.SetNextWindowSize(s_windowSize);
            Gui.Begin("Layout", GuiWindowFlags.NoTitleBar);
            start = Gui.GetCursorScreenPos();
            avail = Gui.GetContentRegionAvail();
            Gui.Text("Hello");
            afterText = Gui.GetCursorScreenPos();
            Gui.Button("Button");
            buttonRect = new GuiRect(Gui.GetItemRectMin(), Gui.GetItemRectMax());
            Gui.SameLine();
            sameLine = Gui.GetCursorScreenPos();
            Gui.Text("after");
            afterButton = Gui.GetCursorScreenPos();
            Gui.Indent();
            indented = Gui.GetCursorScreenPos();
            Gui.Unindent();
            Gui.BeginGroup();
            Gui.Button("One");
            Gui.Button("Two");
            Gui.EndGroup();
            groupSize = Gui.GetItemRectSize();
            afterGroup = Gui.GetCursorScreenPos();
            Gui.End();
        };
        ui.Frame();
        var style = Gui.GetStyle();
        var line = Gui.GetFontSize();
        var frame = line + (style.FramePadding.Y * 2);
        Test.Bool(start == s_windowPos + style.WindowPadding);
        Test.Bool(avail == s_windowSize - (style.WindowPadding * 2));
        Test.Float(afterText.Y, start.Y + line + style.ItemSpacing.Y, 0);
        Test.Float(afterText.X, start.X, 0);
        var buttonWidth = Gui.CalcTextSize("Button").X + (style.FramePadding.X * 2);
        Test.Float(buttonRect.Width, buttonWidth, 0);
        Test.Float(buttonRect.Height, frame, 0);
        Test.Float(sameLine.X, buttonRect.Max.X + style.ItemSpacing.X, 0);
        Test.Float(sameLine.Y, buttonRect.Min.Y, 0);
        Test.Float(afterButton.Y, buttonRect.Max.Y + style.ItemSpacing.Y, 0);
        Test.Float(indented.X, start.X + style.IndentSpacing, 0);
        Test.Float(groupSize.Y, (frame * 2) + style.ItemSpacing.Y, 0);
        Test.Float(afterGroup.Y, afterButton.Y + groupSize.Y + style.ItemSpacing.Y, 0);
    });

    internal static void TextLayout() => UITestContext.Run(static ui =>
    {
        Vector2 single = default, twoLines = default, wrapped = default, hidden = default;
        ui.Build = () =>
        {
            Gui.Begin("Text");
            single = Gui.CalcTextSize("abcd");
            twoLines = Gui.CalcTextSize("ab\ncdef");
            wrapped = Gui.CalcTextSize("one two three four", false, Gui.CalcTextSize("one two").X + 1);
            hidden = Gui.CalcTextSize("ab##cdef", true);
            Gui.End();
        };
        ui.Frame();
        // A width is the glyphs' advances added up, rounded up to a whole pixel.
        float Width(string text) => Gui.CalcTextSize(text).X;
        var advances = "abcd".Sum(Gui.GetFont().GetCharAdvance) * (Gui.GetFontSize() / Gui.GetFont().FontSize);
        Test.Float(single.X, float.Ceiling(advances), 0);
        Test.Float(single.Y, Gui.GetFontSize(), 0);
        Test.Float(twoLines.X, Width("cdef"), 0);
        Test.Float(twoLines.Y, Gui.GetFontSize() * 2, 0);
        Test.Float(wrapped.Y, Gui.GetFontSize() * 3, 0);
        Test.Float(hidden.X, Width("ab"), 0);
    });

    internal static void Format()
    {
        System.Span<char> buffer = stackalloc char[64];
        Test.String(new string(buffer[..GuiFormat.Format(buffer, "%.3f", 1.23456)]), "1.235");
        Test.String(new string(buffer[..GuiFormat.Format(buffer, "Count: %4d", 42)]), "Count:   42");
        Test.String(new string(buffer[..GuiFormat.Format(buffer, "%d%%", 50)]), "50%");
        Test.String(new string(buffer[..GuiFormat.Format(buffer, "%03d", 7)]), "007");
        Test.String(new string(buffer[..GuiFormat.Format(buffer, "%X", 255)]), "FF");
        Test.Int(GuiFormat.GetPrecision("%.2f"), 2);
        Test.Int(GuiFormat.GetPrecision("%d"), 0);
        Test.Float(GuiFormat.RoundToFormat("%.1f", 1.26), 1.3, 1e-9);
        Test.Bool(GuiFormat.TryParse(" +1.5e2 ", out var value) && value == 150);
    }
}
