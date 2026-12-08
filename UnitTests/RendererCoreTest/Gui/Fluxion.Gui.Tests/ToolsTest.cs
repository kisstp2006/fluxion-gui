// SPDX-License-Identifier: BSD-2-Clause
using System.Text.Json;

namespace Fluxion.Gui.Tests;

internal static class ToolsTest
{
    private const int WarmUpFrames = 10;
    private const int MeasuredFrames = 30;
    private const int QueryFrames = 10;
    private static readonly Vector2 s_toolPos = new(440, 300);

    internal static void Metrics() => UITestContext.Run(static ui =>
    {
        var open = true;
        var tools = ui.Context.DebugTools;
        (tools.OpenAllNodes, tools.ShowIdStackTool, tools.ShowStyleEditor, tools.ShowWindowRects, tools.ShowWindowBeginOrder) = (true, true, true, true, true);
        ui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.Button("OK");
            if (Gui.BeginTable("Table", 2))
            {
                Gui.TableNextColumn();
                Gui.Text("cell");
                Gui.EndTable();
            }

            if (Gui.BeginTabBar("Tabs"))
            {
                if (Gui.BeginTabItem("First"))
                    Gui.EndTabItem();
                Gui.EndTabBar();
            }

            Gui.End();
            if (open)
                Gui.ShowMetricsWindow(ref open);
        };
        ui.IO.AddMousePosEvent(10, 10);
        ui.Frames(WarmUpFrames);
        var metrics = FindWindow(ui, "Fluxion GUI Metrics/Debugger");
        Test.Bool(metrics is not null && metrics.WasActive);
        Test.Bool(FindWindow(ui, "ID Stack Tool") is { WasActive: true } && FindWindow(ui, "Style Editor") is { WasActive: true });
        Test.Bool(ui.Context.ForegroundDrawList.VtxBuffer.Count > 0);
        Test.Bool(metrics!.ContentSize.Y > UITestContext.Height);
        var before = GC.GetAllocatedBytesForCurrentThread();
        ui.Frames(MeasuredFrames);
        Test.Int(GC.GetAllocatedBytesForCurrentThread() - before, 0);
        tools.OpenAllNodes = false;
        open = false;
        ui.Frames(2);
        Test.Bool(!metrics.WasActive);
    });

    internal static void IdStackTool() => UITestContext.Run(static ui =>
    {
        var open = true;
        var button = default(GuiRect);
        uint buttonId = 0;
        var clipboard = string.Empty;
        ui.IO.SetClipboardTextFn = copied => clipboard = copied;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.PushID("Group");
            Gui.PushID(3);
            Gui.Button("OK");
            (button, buttonId) = (WidgetTest.LastItem(), Gui.GetItemID());
            Gui.PopID();
            Gui.PopID();
            Gui.End();
            if (!open)
                return;
            Gui.SetNextWindowPos(s_toolPos);
            Gui.ShowIDStackToolWindow(ref open);
        };
        ui.Frames(2);
        ui.MoveMouse(button.Center);
        ui.Frames(QueryFrames);
        var tools = ui.Context.DebugTools;
        var levels = tools.Levels;
        Test.Int(levels.Count, 4);
        Test.Bool(levels[0].Source == GuiIdSource.Window && levels[1].Source == GuiIdSource.String && levels[2].Source == GuiIdSource.Integer);
        Test.Bool(levels[3].Source == GuiIdSource.String && levels[3].Id == buttonId && levels[2].IntValue == 3);
        Test.String(new string(tools.Path.AsSpan()), "Widgets/Group/3/OK");
        ui.Key(GuiKey.C, true);
        Test.String(clipboard, "Widgets/Group/3/OK");
        open = false;
        ui.Frames(2);
        Test.Int(ui.Context.DebugHookIdInfo, 0);
    });

    internal static void StyleJson() => UITestContext.Run(static _ =>
    {
        var style = new GuiStyle
        {
            WindowPadding = new Vector2(11, 7),
            FrameRounding = 5,
            AntiAliasedFill = false,
            ColorButtonPosition = GuiDir.Left,
            HoverFlagsForTooltipMouse = GuiHoveredFlags.Stationary | GuiHoveredFlags.DelayNormal,
            TreeLinesFlags = GuiTreeNodeFlags.DrawLinesFull,
            FontScaleDpi = 1.25f,
        };
        style.Colors[(int)GuiCol.Button] = GuiColor.FromBytes(10, 20, 30, 40);
        var json = style.ToJson();
        Test.Bool(json.Contains("\"WindowPadding\": [", StringComparison.Ordinal) && json.Contains("\"Button\": \"#0A141E28\"", StringComparison.Ordinal));
        Test.Bool(json.Contains("\"ColorButtonPosition\": \"Left\"", StringComparison.Ordinal) && json.Contains("\"TreeLinesFlags\": \"Full\"", StringComparison.Ordinal));
        var loaded = new GuiStyle();
        GuiStyleColors.SetLight(loaded);
        loaded.LoadJson(json);
        Test.String(loaded.ToJson(), json);
        Test.Bool(loaded.HoverFlagsForTooltipMouse == (GuiHoveredFlags.Stationary | GuiHoveredFlags.DelayNormal) && loaded.FontScaleDpi == 1.25f);
        loaded.LoadJson("""{ "Style": { "FrameRounding": 9, "ItemSpacing": 6 }, "Colors": { "Text": "#FF000080", "Border": [0, 0.5, 1, 1] } }""");
        Test.Float(loaded.FrameRounding, 9, 0);
        Test.Bool(loaded.ItemSpacing == new Vector2(6) && loaded.WindowPadding == new Vector2(11, 7));
        Test.Bool(loaded.Colors[(int)GuiCol.Text] == GuiColor.FromBytes(255, 0, 0, 128) && loaded.Colors[(int)GuiCol.Border] == new Vector4(0, 0.5f, 1, 1));
        var before = loaded.ToJson();
        Test.Bool(Throws("""{ "Style": { "FrameRounding": 2, "Alpha": "opaque" } }""", loaded));
        Test.Bool(Throws("""{ "Style": { "HoverFlagsForTooltipNav": ["Sometimes"] } }""", loaded));
        Test.Bool(Throws("""{ "Colors": { "Text": "red" } }""", loaded));
        Test.Bool(Throws("{", loaded));
        Test.String(loaded.ToJson(), before);
        var path = Path.Combine(Path.GetTempPath(), $"FluxionGuiTheme{Environment.ProcessId}.json");
        style.SaveJsonFile(path);
        var fromFile = new GuiStyle();
        fromFile.LoadJsonFile(path);
        File.Delete(path);
        Test.String(fromFile.ToJson(), json);
    });

    internal static void StyleEditor() => UITestContext.Run(static ui =>
    {
        ui.IO.ConfigFlags |= GuiConfigFlags.NavEnableKeyboard;
        var tools = ui.Context.DebugTools;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.ShowStyleSelector("Colors");
            Gui.ShowStyleEditor();
            Gui.End();
        };
        ui.Frames(3);
        ui.Key(GuiKey.DownArrow);
        ui.Key(GuiKey.UpArrow);
        ui.Key(GuiKey.Space);
        ui.Frame();
        ui.Key(GuiKey.DownArrow);
        ui.Key(GuiKey.Space);
        ui.Frame();
        var light = new GuiStyle();
        GuiStyleColors.SetLight(light);
        Test.Int(tools.StyleColorsIndex, 1);
        Test.Bool(Gui.GetStyle().Colors.AsSpan().SequenceEqual(light.Colors));
        Test.Bool(tools.ReferenceStyle is not null);
        foreach (var tab in new[] { "Colors", "Fonts", "Sizes" })
        {
            SelectTab(ui, tab);
            tools.ColorFilter = tab == "Colors" ? "Button" : string.Empty;
            ui.Frames(2);
        }

        var style = Gui.GetStyle();
        style.FrameRounding = 7;
        tools.ReferenceStyle!.CopyFrom(style);
        style.FrameRounding = 1;
        style.CopyFrom(tools.ReferenceStyle);
        Test.Float(style.FrameRounding, 7, 0);
    });

    internal static void DpiScale() => UITestContext.Run(static ui =>
    {
        var text = default(GuiRect);
        var fontSize = 0f;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.Text("Hello, world");
            (text, fontSize) = (WidgetTest.LastItem(), Gui.GetFontSize());
            Gui.End();
        };
        ui.Frames(2);
        var atlas = ui.Context.FontAtlas;
        var style = Gui.GetStyle();
        var (width, size, version, texels) = (text.Width, fontSize, atlas.Version, atlas.TexWidth * atlas.TexHeight);
        var glyph = atlas.Fonts[0].FindGlyph('H');
        Gui.SetDpiScale(2);
        ui.Frames(2);
        Test.Float(style.WindowPadding.X, 16, 0);
        Test.Float(style.FontScaleDpi, 2, 0);
        Test.Float(atlas.RasterizerDensity, 2, 0);
        Test.Bool(atlas.Version > version && atlas.TexWidth * atlas.TexHeight > texels);
        Test.Float(fontSize, size * 2, 0.001);
        Test.Float(text.Width, width * 2, 1);
        var sharp = atlas.Fonts[0].FindGlyph('H');
        Test.Float(sharp.AdvanceX, glyph.AdvanceX, 0.1);
        Test.Float(sharp.X1 - sharp.X0, glyph.X1 - glyph.X0, 1);
        Test.Float((sharp.U1 - sharp.U0) * atlas.TexWidth, (sharp.X1 - sharp.X0) * 2, 0.01);
        Gui.SetDpiScale(1);
        ui.Frames(2);
        Test.Float(style.WindowPadding.X, 8, 0);
        Test.Float(fontSize, size, 0.001);
        ui.IO.ConfigDpiScaleFromDisplay = true;
        ui.IO.DisplayContentScale = 1.5f;
        ui.Frame();
        Test.Float(style.FontScaleDpi, 1.5, 0);
        Test.Float(style.WindowPadding.X, 12, 0);
        Test.Float(fontSize, size * 1.5, 0.001);
        Test.Float(atlas.RasterizerDensity, 1.5, 0);
        ui.IO.ConfigDpiScaleFromDisplay = false;
        style.FontScaleDpi = 1.25f;
        ui.Frame();
        Test.Float(atlas.RasterizerDensity, 1.25, 0);
        var threw = false;
        try
        {
            Gui.SetDpiScale(0);
        }
        catch (ArgumentOutOfRangeException)
        {
            threw = true;
        }

        Test.Bool(threw);
    });

    private static bool Throws(string json, GuiStyle style)
    {
        try
        {
            style.LoadJson(json);
            return false;
        }
        catch (JsonException)
        {
            return true;
        }
    }

    private static GuiWindow? FindWindow(UITestContext ui, string name)
    {
        foreach (var window in ui.Context.Windows)
        {
            if (window.Name == name)
                return window;
        }

        return null;
    }

    private static void SelectTab(UITestContext ui, string label)
    {
        foreach (var (_, tabBar) in ui.Context.TabBars)
        {
            foreach (ref readonly var tab in tabBar.Tabs.AsSpan())
            {
                if (tab.Label == label)
                    tabBar.NextSelectedTabId = tab.Id;
            }
        }
    }
}
