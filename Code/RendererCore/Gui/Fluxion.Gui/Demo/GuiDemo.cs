// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// A window that shows every widget of the immediate mode UI, like the demo window of Dear ImGui, with its own content: widgets, layout,
/// trees, popups, menus and tables. The state of the widgets lives in this class, so the window can be shown from any context.
/// </summary>
public static partial class GuiDemo
{
    private const float WindowX = 20;
    private const float WindowY = 30;
    private const float WindowWidth = 430;
    private const float WindowHeight = 560;
    private const float MillisecondsPerSecond = 1000;
    private const int IndicesPerTriangle = 3;

    private static bool s_showMetrics;

    /// <summary>Opens every section of the demo window, for example for screenshots and tests.</summary>
    public static bool ExpandAllSections { get; set; }

    /// <summary>Opens the sections whose titles contain one of these comma separated words, ignoring case, for example "tables,plots", and closes the others.</summary>
    public static string SectionFilter { get; set; } = string.Empty;
    private static bool s_showAbout;
    private static bool s_lightStyle;

    /// <summary>Shows the demo window; its close button sets <paramref name="open"/> to false.</summary>
    public static void ShowDemoWindow(ref bool open)
    {
        Gui.SetNextWindowPos(new Vector2(WindowX, WindowY), GuiCond.FirstUseEver);
        Gui.SetNextWindowSize(new Vector2(WindowWidth, WindowHeight), GuiCond.FirstUseEver);
        if (!Gui.Begin("Fluxion GUI Demo", ref open, GuiWindowFlags.MenuBar))
        {
            Gui.End();
            return;
        }

        ShowMenuBar();
        var io = Gui.GetIO();
        Gui.Text("An immediate mode UI for Fluxion.");
        Gui.TextDisabled($"{MillisecondsPerSecond / io.Framerate:F2} ms per frame, {io.Framerate:F0} fps, {io.MetricsRenderVertices} vertices");
        Gui.Spacing();
        if (Section("Basic widgets", GuiTreeNodeFlags.DefaultOpen))
            ShowBasicWidgets();
        if (Section("Sliders, drags and inputs"))
            ShowValueWidgets();
        if (Section("Text input"))
            ShowTextInput();
        if (Section("Layout"))
            ShowLayout();
        if (Section("Trees"))
            ShowTrees();
        if (Section("Popups and tooltips"))
            ShowPopups();
        if (Section("Tabs"))
            ShowTabs();
        if (Section("Drag and drop"))
            ShowDragAndDrop();
        if (Section("Fonts"))
            ShowFonts();
        if (Section("Custom drawing"))
            ShowCustomDrawing();
        if (Section("Tables"))
            ShowTables();
        if (Section("Plots"))
            ShowPlots();
        if (Section("Vector4 pickers"))
            ShowColorPickers();
        if (Section("Docking"))
            ShowDocking();
        if (Section("Keyboard and gamepad navigation"))
            ShowNavigation();
        if (Section("Shortcuts"))
            ShowShortcuts();
        if (Section("Multi-select"))
            ShowMultiSelect();
        Gui.End();
        ShowDockSpaceWindow();
        if (s_showMetrics)
            ShowMetricsWindow(ref s_showMetrics);
        if (s_showAbout)
            ShowAboutWindow(ref s_showAbout);
    }

    private static bool Section(string label, GuiTreeNodeFlags flags = GuiTreeNodeFlags.None)
    {
        if (ExpandAllSections || SectionFilter.Length > 0)
            Gui.SetNextItemOpen(ExpandAllSections || MatchesSectionFilter(label));
        return Gui.CollapsingHeader(label, flags);
    }

    private static bool MatchesSectionFilter(string label)
    {
        foreach (var range in SectionFilter.AsSpan().Split(','))
        {
            var word = SectionFilter.AsSpan()[range].Trim();
            if (!word.IsEmpty && label.AsSpan().Contains(word, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>A small window with the numbers of the last frame.</summary>
    public static void ShowMetricsWindow(ref bool open)
    {
        if (!Gui.Begin("Metrics", ref open, GuiWindowFlags.AlwaysAutoResize))
        {
            Gui.End();
            return;
        }

        var io = Gui.GetIO();
        Gui.Text($"{io.Framerate:F1} fps");
        Gui.Text($"{io.MetricsRenderVertices} vertices, {io.MetricsRenderIndices / IndicesPerTriangle} triangles");
        Gui.Text($"{io.MetricsRenderWindows} visible windows");
        Gui.Text($"Mouse at {io.MousePos.X:F0}, {io.MousePos.Y:F0}");
        Gui.Text($"Wants mouse: {io.WantCaptureMouse}, keyboard: {io.WantCaptureKeyboard}");
        Gui.End();
    }

    private static void ShowAboutWindow(ref bool open)
    {
        if (!Gui.Begin("About", ref open, GuiWindowFlags.AlwaysAutoResize | GuiWindowFlags.NoCollapse))
        {
            Gui.End();
            return;
        }

        Gui.Text("Fluxion immediate mode UI");
        Gui.Separator();
        Gui.Text("Windows, layout and widgets are declared");
        Gui.Text("every frame by calling functions.");
        Gui.End();
    }

    private static void ShowMenuBar()
    {
        if (!Gui.BeginMenuBar())
            return;
        if (Gui.BeginMenu("Menu"))
        {
            Gui.MenuItem("New", "Ctrl+N");
            Gui.MenuItem("Open", "Ctrl+O");
            if (Gui.BeginMenu("Open recent"))
            {
                Gui.MenuItem("galaxy.hxScene");
                Gui.MenuItem("level.hxScene");
                Gui.EndMenu();
            }

            Gui.MenuItem("Save", "Ctrl+S", false, false);
            Gui.Separator();
            Gui.MenuItem("Metrics", null, ref s_showMetrics);
            Gui.EndMenu();
        }

        if (Gui.BeginMenu("Style"))
        {
            if (Gui.MenuItem("Dark", null, !s_lightStyle))
            {
                s_lightStyle = false;
                GuiStyleColors.SetDark(Gui.GetStyle());
            }

            if (Gui.MenuItem("Light", null, s_lightStyle))
            {
                s_lightStyle = true;
                GuiStyleColors.SetLight(Gui.GetStyle());
            }

            Gui.EndMenu();
        }

        if (Gui.BeginMenu("Help"))
        {
            Gui.MenuItem("About", null, ref s_showAbout);
            Gui.EndMenu();
        }

        Gui.EndMenuBar();
    }
}
