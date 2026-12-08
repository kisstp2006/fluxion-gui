// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class GuiDemo
{
    private const string DockSpaceWindowName = "Dock space";
    private const string DockToolsName = "Dock: Tools";
    private const string DockSceneName = "Dock: Scene";
    private const string DockLogName = "Dock: Log";
    private const float DockSpaceWidth = 520;
    private const float DockSpaceHeight = 360;
    private const float DockSpaceX = 470;
    private const float DockSpaceY = 60;
    private const float DockToolsRatio = 0.3f;
    private const float DockLogRatio = 0.35f;
    private const int DockLogLines = 12;

    private static bool s_showDockSpace;
    private static bool s_resetDockLayout;
    private static float s_dockSlider = DockToolsRatio;

    /// <summary>Shows the window with a dock space and the windows docked into it.</summary>
    public static bool ShowDockSpaceDemo
    {
        get => s_showDockSpace;
        set => s_showDockSpace = value;
    }

    private static void ShowDocking()
    {
        var io = Gui.GetIO();
        var enabled = (io.ConfigFlags & GuiConfigFlags.DockingEnable) != 0;
        if (Gui.Checkbox("Docking enabled", ref enabled))
            io.ConfigFlags = enabled ? io.ConfigFlags | GuiConfigFlags.DockingEnable : io.ConfigFlags & ~GuiConfigFlags.DockingEnable;
        Gui.TextWrapped("Drag a window by its title onto another window or a dock space and drop it on one of the squares: the middle one adds a tab, "
            + "the outer ones split the area. Drag a tab away to undock it, drag the separators to resize the parts.");
        Gui.Checkbox("Show a window with a dock space", ref s_showDockSpace);
        if (Gui.Button("Reset dock layout"))
            (s_resetDockLayout, s_showDockSpace) = (true, true);
    }

    private static void ShowDockSpaceWindow()
    {
        if (!s_showDockSpace)
            return;
        Gui.SetNextWindowPos(new Vector2(DockSpaceX, DockSpaceY), GuiCond.FirstUseEver);
        Gui.SetNextWindowSize(new Vector2(DockSpaceWidth, DockSpaceHeight), GuiCond.FirstUseEver);
        var visible = Gui.Begin(DockSpaceWindowName, ref s_showDockSpace, GuiWindowFlags.NoScrollbar);
        var id = Gui.GetID("DemoDockSpace");
        if (s_resetDockLayout || !Gui.DockBuilderNodeExists(id))
        {
            s_resetDockLayout = false;
            Gui.DockBuilderAddNode(id, GuiDockNodeFlags.DockSpace);
            Gui.DockBuilderSplitNode(id, GuiDir.Left, DockToolsRatio, out var tools, out var rest);
            Gui.DockBuilderSplitNode(rest, GuiDir.Down, DockLogRatio, out var log, out var scene);
            Gui.DockBuilderDockWindow(DockToolsName, tools);
            Gui.DockBuilderDockWindow(DockSceneName, scene);
            Gui.DockBuilderDockWindow(DockLogName, log);
            Gui.DockBuilderFinish(id);
        }

        Gui.DockSpace(id, Vector2.Zero, visible ? GuiDockNodeFlags.None : GuiDockNodeFlags.KeepAliveOnly);
        Gui.End();
        if (Gui.Begin(DockToolsName))
        {
            Gui.Button("Select");
            Gui.Button("Move");
            Gui.SliderFloat("##strength", ref s_dockSlider, 0, 1);
        }

        Gui.End();
        if (Gui.Begin(DockSceneName))
            Gui.TextWrapped("A docked window keeps its own scrolling, menus and items; it only gets its place from the dock node.");
        Gui.End();
        if (Gui.Begin(DockLogName))
        {
            for (var index = 0; index < DockLogLines; ++index)
                Gui.Text($"[{index:D2}] Log line of the docked window");
        }

        Gui.End();
    }
}
