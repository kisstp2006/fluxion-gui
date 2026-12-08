// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const string MetricsTitle = "Fluxion GUI Metrics/Debugger";
    private const string StyleEditorTitle = "Style Editor";
    private const float MetricsWidth = 460;
    private const float MetricsHeight = 520;
    private const float MetricsMillisecondsPerSecond = 1000;
    private const int MetricsIndicesPerTriangle = 3;
    private const uint MetricsHighlightColor = 0xFF00FFFF;
    private const uint MetricsClipRectColor = 0xFFFF00FF;
    private const uint MetricsBeginOrderBackground = 0xC8000000;
    private const uint MetricsBeginOrderText = 0xFFFFFFFF;
    private const float MetricsRectComboWidth = 140;

    private static readonly string[] s_windowRectNames = ["Outer", "Outer clipped", "Inner", "Inner clip", "Work", "Clip"];

    /// <summary>
    /// Shows the inside of the context: windows with their draw lists and child windows, draw commands with their triangles, popups, tab bars,
    /// tables, dock nodes, fonts, settings, the key routing table and the hovered, active and navigation state. Hovering a window, a draw command
    /// or a dock node outlines it. Its tools open the ID stack tool, the style editor and outlines of every window.
    /// </summary>
    public static void ShowMetricsWindow(ref bool open)
    {
        var context = Context;
        var tools = context.DebugTools;
        SetNextWindowSize(new Vector2(MetricsWidth, MetricsHeight), GuiCond.FirstUseEver);
        if (!Begin(MetricsTitle, ref open))
        {
            End();
            return;
        }

        var io = context.IO;
        Text($"Fluxion GUI, platform: {io.BackendPlatformName ?? "none"}, renderer: {io.BackendRendererName ?? "none"}");
        Text($"{MetricsMillisecondsPerSecond / io.Framerate:F3} ms per frame ({io.Framerate:F1} fps)");
        Text($"{io.MetricsRenderVertices} vertices, {io.MetricsRenderIndices} indices ({io.MetricsRenderIndices / MetricsIndicesPerTriangle} triangles)");
        Text($"{io.MetricsRenderWindows} visible windows of {context.Windows.Count}, {context.OpenPopupStack.Count} open popups");
        Separator();
        MetricsTools(tools);
        MetricsWindows(context);
        MetricsDrawLists(context);
        MetricsPopups(context);
        MetricsTabBars(context);
        MetricsTables(context);
        MetricsDocking(context);
        MetricsFonts(context);
        MetricsSettings(context, tools);
        MetricsKeyRouting(context);
        MetricsInternalState(context);
        End();
        MetricsOverlays(context, tools);
        if (tools.ShowIdStackTool)
            ShowIDStackToolWindow(ref tools.ShowIdStackTool);
        if (!tools.ShowStyleEditor)
            return;
        if (Begin(StyleEditorTitle, ref tools.ShowStyleEditor))
            ShowStyleEditor();
        End();
    }

    /// <summary>The text of an interpolated string, formatted into the scratch buffer of the context; good until the next one.</summary>
    internal static ReadOnlySpan<char> Format(ref GuiTextHandler text) => text.Text;

    private static bool MetricsTreeNode(uint key, ReadOnlySpan<char> label, GuiTreeNodeFlags flags = GuiTreeNodeFlags.None)
    {
        if (Context.DebugTools.OpenAllNodes)
            SetNextItemOpen(true);
        return TreeNodeBehavior(CurrentWindow.GetID((int)key), flags, label);
    }

    private static bool MetricsTreeNode(string key, ReadOnlySpan<char> label, GuiTreeNodeFlags flags = GuiTreeNodeFlags.None)
    {
        if (Context.DebugTools.OpenAllNodes)
            SetNextItemOpen(true);
        return TreeNodeBehavior(CurrentWindow.GetID(key), flags, label);
    }

    private static void MetricsTools(GuiDebugTools tools)
    {
        if (!MetricsTreeNode("Tools", "Tools"))
            return;
        Checkbox("ID stack tool", ref tools.ShowIdStackTool);
        Checkbox("Style editor", ref tools.ShowStyleEditor);
        Checkbox("Outline windows:", ref tools.ShowWindowRects);
        SameLine();
        SetNextItemWidth(MetricsRectComboWidth);
        Combo("##WindowRect", ref tools.WindowRectType, s_windowRectNames);
        Checkbox("Show the order windows began in", ref tools.ShowWindowBeginOrder);
        TreePop();
    }

    private static void MetricsWindows(GuiContext context)
    {
        if (!MetricsTreeNode("Windows", Format($"Windows ({context.Windows.Count})")))
            return;
        foreach (var window in context.Windows)
        {
            if (window.ParentWindow is null)
                MetricsNodeWindow(context, window);
        }

        TreePop();
    }

    private static void MetricsDrawLists(GuiContext context)
    {
        if (!MetricsTreeNode("DrawLists", "Draw lists of the windows"))
            return;
        foreach (var window in context.Windows)
        {
            if (window.WasActive || window.Active)
                MetricsNodeDrawList(context, window, window.DrawList);
        }

        MetricsNodeDrawList(context, null, context.ForegroundDrawList);
        TreePop();
    }

    private static void MetricsPopups(GuiContext context)
    {
        if (!MetricsTreeNode("Popups", Format($"Open popups ({context.OpenPopupStack.Count})")))
            return;
        foreach (ref readonly var popup in context.OpenPopupStack.AsSpan())
        {
            BulletText($"0x{popup.PopupId:X8} '{popup.Window?.Name ?? "not begun"}', opened from '{popup.SourceWindow?.Name ?? "none"}' in frame {popup.OpenFrameCount}, parent id 0x{popup.OpenParentId:X8}");
        }

        TreePop();
    }

    private static void MetricsTabBars(GuiContext context)
    {
        if (!MetricsTreeNode("TabBars", Format($"Tab bars ({context.TabBars.Count})")))
            return;
        foreach (var (id, tabBar) in context.TabBars)
        {
            var active = tabBar.CurrFrameVisible >= context.FrameCount - 1;
            var open = MetricsTreeNode(id, Format($"Tab bar 0x{id:X8}: {tabBar.Tabs.Count} tabs{(active ? string.Empty : ", hidden")}"));
            if (IsItemHovered() && active)
                context.ForegroundDrawList.AddRect(tabBar.BarRect.Min, tabBar.BarRect.Max, MetricsHighlightColor);
            if (!open)
                continue;
            foreach (ref readonly var tab in tabBar.Tabs.AsSpan())
                BulletText($"{(tab.Id == tabBar.SelectedTabId ? "selected" : "tab")} 0x{tab.Id:X8} '{tab.Label}', offset {tab.Offset:F0}, width {tab.Width:F0}");
            TreePop();
        }

        TreePop();
    }

    private static void MetricsTables(GuiContext context)
    {
        if (!MetricsTreeNode("Tables", Format($"Tables ({context.TableStates.Count})")))
            return;
        foreach (var (id, state) in context.TableStates)
        {
            if (!MetricsTreeNode(id, Format($"Table 0x{id:X8}: {state.ColumnCount} columns, last active in frame {state.LastFrameActive}")))
                continue;
            for (var column = 0; column < state.ColumnCount; ++column)
            {
                BulletText($"Column {column}: shown as {state.DisplayOrder[column]}, enabled {state.Enabled[column]}, width {state.WidthRequest[column]:F1}, weight {state.StretchWeight[column]:F2}, sort order {state.SortOrder[column]}");
            }

            TreePop();
        }

        TreePop();
    }

    private static void MetricsDocking(GuiContext context)
    {
        if (!MetricsTreeNode("Docking", Format($"Dock nodes ({context.DockNodeList.Count})")))
            return;
        foreach (var node in context.DockNodeList)
        {
            if (node.Parent is null)
                MetricsNodeDockNode(context, node);
        }

        TreePop();
    }

    private static void MetricsFonts(GuiContext context)
    {
        var atlas = context.FontAtlas;
        if (!MetricsTreeNode("Fonts", Format($"Fonts ({atlas.Fonts.Length})")))
            return;
        Text($"Atlas {atlas.TexWidth} x {atlas.TexHeight} pixels, built {atlas.Version} times, rasterizer density {atlas.RasterizerDensity:F2}");
        ShowFontSelector("Default font");
        for (var index = 0; index < atlas.Fonts.Length; ++index)
        {
            var font = atlas.Fonts[index];
            if (!MetricsTreeNode((uint)index, Format($"Font '{font.Source.Name}', {font.FontSize:F1} pixels, {font.GlyphCount} glyphs")))
                continue;
            Text($"Ascent {font.Ascent:F1}, descent {font.Descent:F1}, scale {font.Scale:F2}");
            PushFont(font);
            TextUnformatted("The quick brown fox jumps over the lazy dog.");
            PopFont();
            TreePop();
        }

        if (atlas.TextureId.IsValid && MetricsTreeNode("Texture", "Texture"))
        {
            var width = float.Min(atlas.TexWidth, GetContentRegionAvail().X);
            Image(atlas.TextureId, new Vector2(width, width * atlas.TexHeight / atlas.TexWidth));
            TreePop();
        }

        TreePop();
    }

    private static void MetricsSettings(GuiContext context, GuiDebugTools tools)
    {
        if (!MetricsTreeNode("Settings", "Settings"))
            return;
        Text($"{context.SettingsWindows.Count} windows and {context.SettingsTables.Count} tables, saved to '{context.IO.IniFilename ?? "nowhere"}'");
        if (Button("Save to memory"))
            tools.SettingsText = SaveIniSettingsToMemory();
        if (tools.SettingsText is { } text)
            TextUnformatted(text);
        if (MetricsTreeNode("SettingsWindows", "Windows"))
        {
            foreach (var (_, settings) in context.SettingsWindows)
            {
                BulletText($"'{settings.Name}': position ({settings.Pos.X:F0}, {settings.Pos.Y:F0}), size ({settings.Size.X:F0}, {settings.Size.Y:F0}), collapsed {settings.Collapsed}, dock 0x{settings.DockId:X8}");
            }

            TreePop();
        }

        TreePop();
    }

    private static void MetricsKeyRouting(GuiContext context)
    {
        if (!MetricsTreeNode("KeyRouting", Format($"Key routing ({context.KeyRoutingIndex.Count})")))
            return;
        foreach (var (chord, index) in context.KeyRoutingIndex)
        {
            ref readonly var routing = ref context.KeyRoutingTable[index];
            BulletText($"{GetKeyChordName(chord)}: owner 0x{routing.Current:X8}, next 0x{routing.Next:X8} with score {routing.NextScore}");
        }

        TreePop();
    }

    private static void MetricsInternalState(GuiContext context)
    {
        if (!MetricsTreeNode("InternalState", "Internal state"))
            return;
        var io = context.IO;
        Text($"Hovered window '{context.HoveredWindow?.Name ?? "none"}', hovered id 0x{context.HoveredIdPreviousFrame:X8}");
        Text($"Active id 0x{context.ActiveId:X8} in '{context.ActiveIdWindow?.Name ?? "none"}', last frame 0x{context.ActiveIdPreviousFrame:X8}, last active 0x{context.LastActiveId:X8}");
        Text($"Active id uses the keyboard {context.ActiveIdUsingKeyboard}, input source {(int)context.ActiveIdSource}, moving window '{context.MovingWindow?.Name ?? "none"}'");
        Text($"Navigation window '{context.NavWindow?.Name ?? "none"}', id 0x{context.NavId:X8}, layer {(int)context.NavLayer}, focus scope 0x{context.NavFocusScopeId:X8}");
        Text($"Navigation active {io.NavActive}, visible {io.NavVisible}, cursor shown {context.NavCursorVisible}, input source {(int)context.NavInputSource}");
        Text($"Navigation activates 0x{context.NavActivateId:X8}, held 0x{context.NavActivateDownId:X8}, pressed 0x{context.NavActivatePressedId:X8}");
        Text($"Window switching target '{context.NavWindowingTarget?.Name ?? "none"}'");
        Text($"Drag and drop active {context.DragDropActive}, payload '{context.DragDropPayload.DataType}', target 0x{context.DragDropTargetId:X8}");
        Text($"Wants the mouse {io.WantCaptureMouse}, the keyboard {io.WantCaptureKeyboard}, text input {io.WantTextInput}");
        Text($"Mouse at ({io.MousePos.X:F0}, {io.MousePos.Y:F0}), frame {context.FrameCount}, time {context.Time:F2} s");
        TreePop();
    }

    private static void MetricsOverlays(GuiContext context, GuiDebugTools tools)
    {
        if (!tools.ShowWindowRects && !tools.ShowWindowBeginOrder)
            return;
        var drawList = context.ForegroundDrawList;
        Span<char> number = stackalloc char[MaxIntCharacters];
        foreach (var window in context.Windows)
        {
            if (!window.WasActive)
                continue;
            if (tools.ShowWindowRects)
            {
                var rect = GetMetricsWindowRect(window, tools.WindowRectType);
                drawList.AddRect(rect.Min, rect.Max, MetricsClipRectColor);
            }

            if (!tools.ShowWindowBeginOrder || (window.Flags & GuiWindowFlags.ChildWindow) != 0)
                continue;
            window.BeginOrderWithinFrame.TryFormat(number, out var written, default, System.Globalization.CultureInfo.InvariantCulture);
            var size = new Vector2(context.FontSize * written, context.FontSize);
            drawList.AddRectFilled(window.Pos, window.Pos + size, MetricsBeginOrderBackground);
            drawList.AddText(window.Pos, MetricsBeginOrderText, number[..written]);
        }
    }

    private static GuiRect GetMetricsWindowRect(GuiWindow window, int type) => (GuiWindowRectType)type switch
    {
        GuiWindowRectType.OuterClipped => window.OuterRectClipped,
        GuiWindowRectType.Inner => window.InnerRect,
        GuiWindowRectType.InnerClip => window.InnerClipRect,
        GuiWindowRectType.Work => window.WorkRect,
        GuiWindowRectType.Clip => window.ClipRect,
        _ => new GuiRect(window.Pos, window.Pos + window.Size),
    };
}
