// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class TextInputTest
{
    internal static void InputText() => UITestContext.Run(static ui =>
    {
        var text = "abc";
        var other = "x";
        var changes = 0;
        var focused = false;
        GuiRect field = default, second = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.InputText("Text", ref text))
                ++changes;
            field = WidgetTest.LastItem();
            focused = Gui.IsItemActive();
            Gui.InputText("Other", ref other);
            second = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(new Vector2(field.Min.X + 200, field.Center.Y));
        Test.Bool(focused && Gui.GetIO().WantCaptureKeyboard);
        ui.Type("de");
        Test.String(text, "abcde");
        Test.Int(changes, 1);
        ui.Key(GuiKey.Backspace);
        Test.String(text, "abcd");
        ui.Key(GuiKey.Home);
        ui.Type("X");
        Test.String(text, "Xabcd");
        ui.Key(GuiKey.RightArrow, false, true);
        ui.Key(GuiKey.RightArrow, false, true);
        ui.Key(GuiKey.C, true);
        ui.Key(GuiKey.Delete);
        Test.String(text, "Xcd");
        ui.Key(GuiKey.End);
        ui.Key(GuiKey.V, true);
        Test.String(text, "Xcdab");
        ui.Key(GuiKey.A, true);
        ui.Type("new");
        Test.String(text, "new");
        ui.Key(GuiKey.Escape);
        Test.String(text, "abc");
        Test.Bool(!focused);
        ui.Click(new Vector2(field.Min.X + 200, field.Center.Y));
        ui.Key(GuiKey.Tab);
        ui.Frame();
        ui.Type("y");
        Test.String(other, "y");
        Test.String(text, "abc");
        ui.Click(new Vector2(second.Min.X + 5, second.Center.Y));
        ui.Key(GuiKey.Enter);
        ui.Type("z");
        Test.String(other, "y");
    });

    internal static void InputTextClipboard() => UITestContext.Run(static ui =>
    {
        var text = "copy me";
        var clipboard = string.Empty;
        ui.IO.GetClipboardTextFn = () => clipboard;
        ui.IO.SetClipboardTextFn = copied => clipboard = copied;
        GuiRect field = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.InputText("Text", ref text);
            field = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(new Vector2(field.Min.X + 200, field.Center.Y));
        ui.Key(GuiKey.A, true);
        ui.Key(GuiKey.X, true);
        Test.String(text, string.Empty);
        Test.String(clipboard, "copy me");
        clipboard = "pasted";
        ui.Key(GuiKey.V, true);
        Test.String(text, "pasted");
        ui.Key(GuiKey.V, true);
        Test.String(text, "pastedpasted");
        clipboard = string.Empty;
        ui.Key(GuiKey.V, true);
        Test.String(text, "pastedpasted");
    });

    internal static void InputTextFlags() => UITestContext.Run(static ui =>
    {
        var number = string.Empty;
        var upper = string.Empty;
        var entered = 0;
        var multiline = "one";
        GuiRect numberRect = default, upperRect = default, multiRect = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.InputText("Number", ref number, 8, GuiInputTextFlags.CharsDecimal);
            numberRect = WidgetTest.LastItem();
            if (Gui.InputText("Upper", ref upper, 64, GuiInputTextFlags.CharsUppercase | GuiInputTextFlags.EnterReturnsTrue))
                ++entered;
            upperRect = WidgetTest.LastItem();
            Gui.InputTextMultiline("Multi", ref multiline, new Vector2(200, 60));
            multiRect = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(numberRect.Min + new Vector2(5, 5));
        ui.Type("1a2.5b-3456789");
        Test.String(number, "12.5-345");
        ui.Click(upperRect.Min + new Vector2(5, 5));
        ui.Type("abc");
        Test.String(upper, "ABC");
        Test.Int(entered, 0);
        ui.Key(GuiKey.Enter);
        Test.Int(entered, 1);
        ui.Click(multiRect.Min + new Vector2(190, 50));
        ui.Key(GuiKey.Enter);
        ui.Type("two");
        Test.String(multiline, "one\ntwo");
        ui.Key(GuiKey.UpArrow);
        ui.Key(GuiKey.Home);
        ui.Type(">");
        Test.String(multiline, ">one\ntwo");
    });

    internal static void InputScalar() => UITestContext.Run(static ui =>
    {
        var value = 5;
        var number = 1.5f;
        GuiRect intRect = default, floatRect = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.SetNextItemWidth(200);
            Gui.InputInt("Int", ref value);
            intRect = WidgetTest.LastItem();
            Gui.SetNextItemWidth(200);
            Gui.InputFloat("Float", ref number, 0, 0, "%.2f");
            floatRect = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        var button = Gui.GetFrameHeight();
        var plus = new Vector2(intRect.Min.X + 200 - (button * 0.5f), intRect.Center.Y);
        var minus = plus - new Vector2(button + Gui.GetStyle().ItemInnerSpacing.X, 0);
        ui.Click(plus);
        Test.Int(value, 6);
        ui.Click(minus);
        ui.Click(minus);
        Test.Int(value, 4);
        ui.Click(new Vector2(intRect.Min.X + 10, intRect.Center.Y));
        ui.Type("42");
        Test.Int(value, 42);
        ui.Click(new Vector2(floatRect.Min.X + 10, floatRect.Center.Y));
        ui.Type("2.25");
        Test.Float(number, 2.25, 1e-6);
    });

    internal static void UndoRedo() => UITestContext.Run(static ui =>
    {
        var text = "one";
        GuiRect field = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.InputText("Text", ref text);
            field = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        ui.Click(new Vector2(field.Min.X + 150, field.Center.Y));
        foreach (var character in " two three")
            ui.Type(character.ToString());
        Test.String(text, "one two three");
        ui.Key(GuiKey.Z, true);
        Test.String(text, "one two");
        ui.Key(GuiKey.Z, true);
        Test.String(text, "one");
        ui.Key(GuiKey.Z, true);
        Test.String(text, "one");
        ui.Key(GuiKey.Y, true);
        Test.String(text, "one two");
        ui.Key(GuiKey.Backspace, true);
        Test.String(text, "one ");
        ui.Key(GuiKey.Z, true, true);
        Test.String(text, "one ");
        ui.Key(GuiKey.Z, true);
        Test.String(text, "one two");
        ui.Key(GuiKey.Z, true, true);
        Test.String(text, "one ");
        ui.Key(GuiKey.A, true);
        ui.Type("x");
        ui.Key(GuiKey.Z, true);
        Test.String(text, "one ");
    });

    internal static void Preedit() => UITestContext.Run(static ui =>
    {
        var text = "ab";
        var ime = default(GuiPlatformImeData);
        var calls = 0;
        ui.IO.SetPlatformImeDataFn = data => (ime, calls) = (data, calls + 1);
        GuiRect field = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.InputText("Text", ref text);
            field = WidgetTest.LastItem();
            Gui.End();
        };
        ui.Frames(2);
        Test.Bool(!ime.WantVisible);
        ui.Click(new Vector2(field.Min.X + 150, field.Center.Y));
        ui.Frame();
        Test.Bool(ime.WantVisible && ime.InputPos.X > field.Min.X && ime.InputLineHeight > 0);
        var before = ime.InputPos.X;
        var callsBefore = calls;
        ui.Frames(3);
        Test.Int(calls, callsBefore);
        ui.IO.AddInputPreedit("xyz", 3);
        ui.Frame();
        Test.Bool(ime.InputPos.X > before + 10);
        Test.String(text, "ab");
        ui.IO.AddInputPreedit(default, 0);
        ui.IO.AddInputCharacters("xyz");
        ui.Frame();
        Test.String(text, "abxyz");
        ui.Key(GuiKey.Escape);
        ui.Frame();
        Test.Bool(!ime.WantVisible);
    });
}
