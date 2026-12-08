// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class DockingTest
{
    private static readonly Vector2 s_alphaPos = new(50, 50);
    private static readonly Vector2 s_betaPos = new(420, 120);
    private static readonly Vector2 s_size = new(240, 160);
    internal static void Tabs() => UITestContext.Run(static ui =>
    {
        var windows = new DockProbe[2];
        ui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable;
        ui.Build = () => BuildTwoWindows(windows);
        ui.Frames(2);
        Test.Bool(!windows[0].Docked && !windows[1].Docked);
        ui.Drag(s_betaPos + new Vector2(60, 8), s_alphaPos + (s_size * 0.5f));
        ui.Frames(2);
        Test.Bool(windows[0].Docked && windows[1].Docked);
        Test.Bool(windows[0].DockId == windows[1].DockId && windows[0].DockId != 0);
        Test.Bool(windows[1].Visible && !windows[0].Visible);
        var tabBar = Gui.GetFrameHeight();
        Test.Bool(windows[1].Pos == s_alphaPos + new Vector2(0, tabBar));
        Test.Bool(windows[1].Size == s_size - new Vector2(0, tabBar));

        ui.Click(TabCenter(0, "Alpha", "Beta"));
        ui.Frame();
        Test.Bool(windows[0].Visible && !windows[1].Visible);

        var tab = TabCenter(1, "Alpha", "Beta");
        ui.Drag(tab, tab + new Vector2(40, 200), 8);
        ui.Frames(2);
        Test.Bool(!windows[0].Docked && !windows[1].Docked);
        Test.Bool(windows[0].Visible && windows[1].Visible);
        Test.Bool(windows[1].Size == s_size && windows[0].Size == s_size);
        Test.Bool(windows[0].Pos == s_alphaPos);
        Test.Float(windows[1].Pos.Y, tab.Y + 200 - (tabBar * 0.5f), tabBar);
    });

    internal static void TabOrderAndClose() => UITestContext.Run(static ui =>
    {
        var windows = new DockProbe[2];
        var open = true;
        ui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable;
        ui.Build = () =>
        {
            BuildWindow(ref windows[0], "Alpha", s_alphaPos, null);
            if (open)
                BuildWindow(ref windows[1], "Beta###Beta", s_betaPos, () => open = false);
        };
        ui.Frames(2);
        ui.Drag(s_betaPos + new Vector2(60, 8), s_alphaPos + (s_size * 0.5f));
        ui.Frames(2);
        var first = TabCenter(0, "Alpha", "Beta###Beta");
        ui.Drag(first, first + new Vector2(120, 0), 8);
        ui.Frames(2);
        ui.Click(TabCenter(0, "Beta###Beta", "Alpha"));
        ui.Frame();
        Test.Bool(windows[1].Visible && !windows[0].Visible);
        Test.Bool(open);
        var tabWidth = Gui.CalcTextSize("Beta").X + (Gui.GetStyle().FramePadding.X * 2) + Gui.GetFontSize() + Gui.GetStyle().ItemInnerSpacing.X;
        var close = new Vector2(s_alphaPos.X + Gui.GetStyle().FramePadding.X + tabWidth - Gui.GetStyle().FramePadding.X - (Gui.GetFontSize() * 0.5f), s_alphaPos.Y + (Gui.GetFrameHeight() * 0.5f));
        ui.Click(close);
        ui.Frames(2);
        Test.Bool(!open);
        Test.Bool(windows[0].Visible);
    });

    internal static void SplitAndSeparator() => UITestContext.Run(static ui =>
    {
        var windows = new DockProbe[2];
        ui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable;
        ui.Build = () => BuildTwoWindows(windows);
        ui.Frames(2);
        var box = Gui.GetFontSize() * 2;
        var right = s_alphaPos + (s_size * 0.5f) + new Vector2(box * 1.25f, 0);
        ui.Drag(s_betaPos + new Vector2(60, 8), right);
        ui.Frames(2);
        Test.Bool(windows[0].Visible && windows[1].Visible && windows[0].Docked && windows[1].Docked);
        Test.Bool(windows[0].DockId != windows[1].DockId);
        var half = float.Floor((s_size.X - 2) * 0.5f);
        Test.Float(windows[0].Size.X, half, 0);
        Test.Float(windows[1].Pos.X, s_alphaPos.X + half + 2, 0);
        Test.Float(windows[1].Pos.Y, windows[0].Pos.Y, 0);
        var separator = new Vector2(s_alphaPos.X + half + 1, s_alphaPos.Y + 80);
        ui.Drag(separator, separator + new Vector2(30, 0));
        ui.Frame();
        Test.Float(windows[0].Size.X, half + 30, 0);
        Test.Float(windows[1].Pos.X, s_alphaPos.X + half + 32, 0);
        Test.Float(windows[0].Size.X + windows[1].Size.X + 2, s_size.X, 0);
    });

    internal static void DockSpace() => UITestContext.Run(static ui =>
    {
        var windows = new DockProbe[2];
        var dockSpaceId = 0u;
        var hostContent = Vector2.Zero;
        ui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(Vector2.Zero);
            Gui.SetNextWindowSize(new Vector2(UITestContext.Width, UITestContext.Height));
            Gui.Begin("Host", GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoMove | GuiWindowFlags.NoResize | GuiWindowFlags.NoBringToFrontOnFocus);
            hostContent = Gui.GetCursorScreenPos();
            dockSpaceId = Gui.DockSpace(Gui.GetID("Space"));
            Gui.End();
            BuildTwoWindows(windows);
        };
        ui.Frames(3);
        var space = new Vector2(UITestContext.Width, UITestContext.Height) - (hostContent * 2);
        ui.Drag(s_betaPos + new Vector2(60, 8), hostContent + (space * 0.5f));
        ui.Frames(2);
        Test.Bool(windows[1].Docked && windows[1].Visible);
        Test.Bool(windows[1].Pos == hostContent + new Vector2(0, Gui.GetFrameHeight()));
        Test.Float(windows[1].Size.X, space.X, 0);
        var left = new Vector2(hostContent.X + (Gui.GetFontSize() * 2), hostContent.Y + (space.Y * 0.5f));
        ui.Drag(s_alphaPos + new Vector2(60, 8), left);
        ui.Frames(2);
        Test.Bool(windows[0].Docked && windows[1].Docked && windows[0].Visible && windows[1].Visible);
        var quarter = float.Floor((space.X - 2) * 0.25f);
        Test.Float(windows[0].Size.X, quarter, 0);
        Test.Float(windows[0].Pos.X, hostContent.X, 0);
        Test.Float(windows[1].Pos.X, hostContent.X + quarter + 2, 0);
        Test.Bool(dockSpaceId != 0);
        Test.Bool(ui.Context.FrameCount > 0);
    });

    internal static void Builder() => UITestContext.Run(static ui =>
    {
        var windows = new DockProbe[2];
        var built = false;
        ui.Build = () =>
        {
            Gui.SetNextWindowPos(Vector2.Zero);
            Gui.SetNextWindowSize(new Vector2(UITestContext.Width, UITestContext.Height));
            Gui.Begin("Host", GuiWindowFlags.NoDecoration | GuiWindowFlags.NoMove);
            var id = Gui.GetID("Space");
            if (!built)
            {
                built = true;
                Gui.DockBuilderAddNode(id, GuiDockNodeFlags.DockSpace);
                Gui.DockBuilderSplitNode(id, GuiDir.Down, 0.25f, out var bottom, out var top);
                Gui.DockBuilderDockWindow("Alpha", top);
                Gui.DockBuilderDockWindow("Beta", bottom);
                Gui.DockBuilderFinish(id);
            }

            Gui.DockSpace(id);
            Gui.End();
            BuildTwoWindows(windows);
        };
        ui.Frames(3);
        Test.Bool(windows[0].Docked && windows[1].Docked && windows[0].Visible && windows[1].Visible);
        Test.Bool(windows[1].Pos.Y > windows[0].Pos.Y + windows[0].Size.Y);
        Test.Float(windows[0].Pos.X, windows[1].Pos.X, 0);
        Test.Bool(windows[0].Size.Y > windows[1].Size.Y * 2);
    });

    internal static void FocusAndZOrder() => UITestContext.Run(static ui =>
    {
        var windows = new DockProbe[2];
        var coverHovered = false;
        ui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable;
        ui.Build = () =>
        {
            BuildTwoWindows(windows);
            Gui.SetNextWindowPos(s_alphaPos + new Vector2(100, 60), GuiCond.FirstUseEver);
            Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
            Gui.Begin("Cover", GuiWindowFlags.NoDocking);
            coverHovered = Gui.IsWindowHovered();
            Gui.End();
        };
        ui.Frames(2);
        ui.Drag(s_betaPos + new Vector2(60, 8), s_alphaPos + new Vector2(30, 8));
        ui.Frames(2);
        Test.Bool(windows[1].Docked && windows[1].Visible);
        var overlap = s_alphaPos + new Vector2(150, 100);
        ui.Click(s_alphaPos + new Vector2(100, 8));
        ui.Click(overlap);
        ui.Frame();
        Test.Bool(!coverHovered);
        Test.Bool(windows[1].Hovered);
        Test.Bool(windows[1].Focused);
    });

    private static void BuildTwoWindows(DockProbe[] windows)
    {
        BuildWindow(ref windows[0], "Alpha", s_alphaPos, null);
        BuildWindow(ref windows[1], "Beta", s_betaPos, null);
    }

    private static void BuildWindow(ref DockProbe probe, string name, Vector2 pos, System.Action? close)
    {
        Gui.SetNextWindowPos(pos, GuiCond.FirstUseEver);
        Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
        var open = true;
        probe.Visible = close is null ? Gui.Begin(name) : Gui.Begin(name, ref open);
        (probe.Docked, probe.DockId, probe.Pos, probe.Size) = (Gui.IsWindowDocked(), Gui.GetWindowDockID(), Gui.GetWindowPos(), Gui.GetWindowSize());
        (probe.Hovered, probe.Focused) = (Gui.IsWindowHovered(), Gui.IsWindowFocused());
        if (probe.Visible)
            Gui.Text(name);
        Gui.End();
        if (!open)
            close!();
    }

    private static Vector2 TabCenter(int index, string first, string second)
    {
        var style = Gui.GetStyle();
        var firstWidth = Gui.CalcTextSize(first, true).X + (style.FramePadding.X * 2) + (first.Contains("###", System.StringComparison.Ordinal) ? Gui.GetFontSize() + style.ItemInnerSpacing.X : 0);
        var secondWidth = Gui.CalcTextSize(second, true).X + (style.FramePadding.X * 2) + (second.Contains("###", System.StringComparison.Ordinal) ? Gui.GetFontSize() + style.ItemInnerSpacing.X : 0);
        var tabX = s_alphaPos.X + style.FramePadding.X + (index == 0 ? firstWidth * 0.5f : firstWidth + style.ItemInnerSpacing.X + (secondWidth * 0.25f));
        return new Vector2(float.Floor(tabX), s_alphaPos.Y + (Gui.GetFrameHeight() * 0.5f));
    }

    private struct DockProbe
    {
        public bool Visible;
        public bool Docked;
        public bool Hovered;
        public bool Focused;
        public uint DockId;
        public Vector2 Pos;
        public Vector2 Size;
    }
}
