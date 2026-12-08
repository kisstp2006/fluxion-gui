// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class WindowTest
{
    private static readonly Vector2 s_pos = new(100, 100);
    private static readonly Vector2 s_size = new(200, 150);
    internal static void WindowMove() => UITestContext.Run(static ui =>
    {
        var pos = Vector2.Zero;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(s_pos, GuiCond.FirstUseEver);
            Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
            Gui.Begin("Movable");
            pos = Gui.GetWindowPos();
            Gui.Text("Content");
            Gui.End();
        };
        ui.Frames(2);
        Test.Bool(pos == s_pos);
        ui.Drag(s_pos + new Vector2(60, 8), s_pos + new Vector2(110, 48));
        ui.Frame();
        Test.Bool(pos == s_pos + new Vector2(50, 40));
        ui.Drag(pos + new Vector2(100, 100), pos + new Vector2(80, 90));
        ui.Frame();
        Test.Bool(pos == s_pos + new Vector2(30, 30));
    });

    internal static void WindowNoMove() => UITestContext.Run(static ui =>
    {
        var pos = Vector2.Zero;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(s_pos);
            Gui.SetNextWindowSize(s_size);
            Gui.Begin("Fixed", GuiWindowFlags.NoMove);
            pos = Gui.GetWindowPos();
            Gui.End();
        };
        ui.Frames(2);
        ui.Drag(s_pos + new Vector2(60, 8), s_pos + new Vector2(110, 48));
        ui.Frame();
        Test.Bool(pos == s_pos);
    });

    internal static void WindowResize() => UITestContext.Run(static ui =>
    {
        var size = Vector2.Zero;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(s_pos, GuiCond.FirstUseEver);
            Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
            Gui.Begin("Resizable");
            size = Gui.GetWindowSize();
            Gui.End();
        };
        ui.Frames(2);
        Test.Bool(size == s_size);
        var corner = s_pos + s_size - new Vector2(3);
        ui.Drag(corner, corner + new Vector2(40, 30));
        ui.Frame();
        Test.Bool(size == s_size + new Vector2(40, 30));
        ui.Drag(corner + new Vector2(40, 30), s_pos + new Vector2(5));
        ui.Frame();
        Test.Bool(size == Gui.GetStyle().WindowMinSize);
    });

    internal static void WindowCollapse() => UITestContext.Run(static ui =>
    {
        var visible = true;
        var open = true;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(s_pos, GuiCond.FirstUseEver);
            Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
            visible = Gui.Begin("Collapsible", ref open);
            if (visible)
                Gui.Text("Content");
            Gui.End();
        };
        ui.Frames(2);
        Test.Bool(visible);
        ui.DoubleClick(s_pos + new Vector2(100, 8));
        ui.Frame();
        Test.Bool(!visible);
        var collapseButton = s_pos + Gui.GetStyle().FramePadding + new Vector2(Gui.GetFontSize() * 0.5f);
        ui.Click(collapseButton);
        ui.Frame();
        Test.Bool(visible);
        Test.Bool(open);
        var closeButton = new Vector2(s_pos.X + s_size.X - Gui.GetStyle().FramePadding.X - (Gui.GetFontSize() * 0.5f), s_pos.Y + Gui.GetStyle().FramePadding.Y + (Gui.GetFontSize() * 0.5f));
        ui.Click(closeButton);
        Test.Bool(!open);
    });

    internal static void WindowFocusOrder() => UITestContext.Run(static ui =>
    {
        var firstFocused = false;
        var secondFocused = false;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(s_pos, GuiCond.FirstUseEver);
            Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
            Gui.Begin("First");
            firstFocused = Gui.IsWindowFocused();
            Gui.End();
            Gui.SetNextWindowPos(s_pos + new Vector2(100, 50), GuiCond.FirstUseEver);
            Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
            Gui.Begin("Second");
            secondFocused = Gui.IsWindowFocused();
            Gui.End();
        };
        ui.Frames(2);
        Test.Bool(secondFocused && !firstFocused);
        Test.String(LastWindowList(), "Second");
        ui.Click(s_pos + new Vector2(20, 60));
        ui.Frame();
        Test.Bool(firstFocused && !secondFocused);
        Test.String(LastWindowList(), "First");
        ui.Click(s_pos + new Vector2(250, 180));
        ui.Frame();
        Test.Bool(secondFocused);
        Test.String(LastWindowList(), "Second");
    });

    internal static void WindowScroll() => UITestContext.Run(static ui =>
    {
        float scroll = 0, scrollMax = 0;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(s_pos);
            Gui.SetNextWindowSize(s_size);
            Gui.Begin("Scrolling");
            for (var index = 0; index < 50; ++index)
                Gui.Text($"Line {index}");
            scroll = Gui.GetScrollY();
            scrollMax = Gui.GetScrollMaxY();
            Gui.End();
        };
        ui.Frames(2);
        Test.Bool(scrollMax > 0 && scroll == 0);
        ui.MoveMouse(s_pos + new Vector2(50, 80));
        ui.IO.AddMouseWheelEvent(0, -1);
        ui.Frames(2);
        Test.Bool(scroll > 0);
        ui.IO.AddMouseWheelEvent(0, -100);
        ui.Frames(2);
        Test.Float(scroll, scrollMax, 0);
        var scrollbarX = s_pos.X + s_size.X - (Gui.GetStyle().ScrollbarSize * 0.5f);
        ui.Drag(new Vector2(scrollbarX, s_pos.Y + s_size.Y - 25), new Vector2(scrollbarX, s_pos.Y + 20), 8);
        ui.Frame();
        Test.Float(scroll, 0, 0);
    });

    internal static void ChildWindow() => UITestContext.Run(static ui =>
    {
        var childRect = default(GuiRect);
        var childClip = Vector4.Zero;
        var hovered = false;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(s_pos);
            Gui.SetNextWindowSize(s_size);
            Gui.Begin("Parent");
            Gui.Text("Above");
            if (Gui.BeginChild("child", new Vector2(0, 60), true))
            {
                for (var index = 0; index < 20; ++index)
                    Gui.Text($"Child line {index}");
                hovered = Gui.IsWindowHovered();
                var list = Gui.GetWindowDrawList();
                childClip = new Vector4(list.GetClipRectMin().X, list.GetClipRectMin().Y, list.GetClipRectMax().X, list.GetClipRectMax().Y);
            }

            Gui.EndChild();
            childRect = new GuiRect(Gui.GetItemRectMin(), Gui.GetItemRectMax());
            Gui.End();
        };
        ui.Frames(2);
        Test.Float(childRect.Height, 60, 0);
        Test.Float(childRect.Width, s_size.X - (Gui.GetStyle().WindowPadding.X * 2), 0);
        Test.Bool(childClip.Y >= childRect.Min.Y && childClip.W <= childRect.Max.Y);
        ui.MoveMouse(childRect.Center);
        ui.Frame();
        Test.Bool(hovered);
        Test.Int(Gui.GetDrawData().CmdListsCount, 2);
    });

    private static string LastWindowList()
    {
        var lists = Gui.GetDrawData().CmdLists;
        for (var index = lists.Count - 1; index >= 0; --index)
        {
            if (!lists[index].OwnerName.StartsWith("##", System.StringComparison.Ordinal))
                return lists[index].OwnerName;
        }

        return string.Empty;
    }
}
