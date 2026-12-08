// SPDX-License-Identifier: BSD-2-Clause
using System.Text.Json;

namespace Fluxion.Gui;

public static partial class Gui
{
    private const float StyleEditorItemWidthFraction = 0.5f;
    private const float StyleEditorMaxRounding = 12;
    private const float StyleEditorMinDpiScale = 0.5f;
    private const float StyleEditorMaxDpiScale = 4;
    private const float StyleEditorFontScaleSpeed = 0.005f;
    private const float StyleEditorMinFontScale = 0.3f;
    private const float StyleEditorMaxFontScale = 2;
    private const string StyleEditorPixelFormat = "%.0f";
    private const string StyleEditorFractionFormat = "%.2f";
    private const int StyleColorsDark = 0;

    private static readonly string[] s_styleColorNames = ["Dark", "Light"];

    /// <summary>
    /// Edits the style of the current context: every size and switch, the colors with a filter, the fonts and the scale for the display, and saves or
    /// loads it as a JSON theme. <paramref name="reference"/> is the style to compare with, save to and revert to; without one the editor keeps a
    /// copy of the style it first saw. Call it inside a window.
    /// </summary>
    public static void ShowStyleEditor(GuiStyle? reference = null)
    {
        var context = Context;
        var tools = context.DebugTools;
        var style = context.Style;
        if (tools.ReferenceStyle is null)
        {
            tools.ReferenceStyle = new GuiStyle();
            tools.ReferenceStyle.CopyFrom(style);
        }

        reference ??= tools.ReferenceStyle;
        PushItemWidth(GetWindowWidth() * StyleEditorItemWidthFraction);
        if (ShowStyleSelector("Colors##Selector"))
            reference.CopyFrom(style);
        ShowFontSelector("Font##Selector");
        if (SliderFloat("FrameRounding", ref style.FrameRounding, 0, StyleEditorMaxRounding, StyleEditorPixelFormat))
            style.GrabRounding = style.FrameRounding;
        StyleEditorBorderSwitch("WindowBorder", ref style.WindowBorderSize);
        SameLine();
        StyleEditorBorderSwitch("FrameBorder", ref style.FrameBorderSize);
        SameLine();
        StyleEditorBorderSwitch("PopupBorder", ref style.PopupBorderSize);
        if (Button("Save as reference"))
            reference.CopyFrom(style);
        SameLine();
        if (Button("Revert to reference"))
            style.CopyFrom(reference);
        StyleEditorTheme(tools, style);
        Separator();
        if (BeginTabBar("##StyleEditor"))
        {
            if (BeginTabItem("Sizes"))
            {
                var editor = new StyleEditorVisitor();
                style.Visit(ref editor);
                EndTabItem();
            }

            if (BeginTabItem("Colors"))
            {
                StyleEditorColors(tools, style, reference);
                EndTabItem();
            }

            if (BeginTabItem("Fonts"))
            {
                StyleEditorFonts(context, tools);
                EndTabItem();
            }

            EndTabBar();
        }

        PopItemWidth();
    }

    /// <summary>A combo box that sets the dark or the light colors; true when it changed them.</summary>
    public static bool ShowStyleSelector(string label)
    {
        var tools = Context.DebugTools;
        if (!Combo(label, ref tools.StyleColorsIndex, s_styleColorNames))
            return false;
        if (tools.StyleColorsIndex == StyleColorsDark)
            GuiStyleColors.SetDark(Context.Style);
        else
            GuiStyleColors.SetLight(Context.Style);
        return true;
    }

    /// <summary>A combo box of the fonts of the atlas that sets <see cref="GuiIO.FontDefault"/>, used from the next frame.</summary>
    public static void ShowFontSelector(string label)
    {
        var context = Context;
        var fonts = context.FontAtlas.Fonts;
        if (fonts.IsEmpty)
            return;
        var current = context.IO.FontDefault ?? fonts[0];
        if (!BeginCombo(label, Format($"{current.Source.Name}, {current.FontSize:F0} pixels")))
            return;
        for (var index = 0; index < fonts.Length; ++index)
        {
            var font = fonts[index];
            PushID(index);
            if (Selectable(Format($"{font.Source.Name}, {font.FontSize:F0} pixels"), font == current))
                context.IO.FontDefault = font;
            PopID();
        }

        EndCombo();
    }

    private static void StyleEditorBorderSwitch(string label, ref float borderSize)
    {
        var border = borderSize > 0;
        if (Checkbox(label, ref border))
            borderSize = border ? 1 : 0;
    }

    private static void StyleEditorTheme(GuiDebugTools tools, GuiStyle style)
    {
        SeparatorText("JSON theme");
        InputText("File", ref tools.ThemePath);
        if (Button("Save"))
            tools.ThemeStatus = TryThemeFile(style, tools.ThemePath, save: true);
        SameLine();
        if (Button("Load"))
            tools.ThemeStatus = TryThemeFile(style, tools.ThemePath, save: false);
        SameLine();
        if (Button("Copy to the clipboard"))
            SetClipboardText(style.ToJson());
        if (tools.ThemeStatus is { } status)
            TextWrapped(status);
    }

    private static string TryThemeFile(GuiStyle style, string path, bool save)
    {
        try
        {
            if (save)
                style.SaveJsonFile(path);
            else
                style.LoadJsonFile(path);
            return save ? $"Saved {Path.GetFullPath(path)}." : $"Loaded {Path.GetFullPath(path)}.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            return exception.Message;
        }
    }

    private static void StyleEditorColors(GuiDebugTools tools, GuiStyle style, GuiStyle reference)
    {
        InputTextWithHint("##Filter", "Filter colors", ref tools.ColorFilter);
        if (!BeginChild("##Colors", default, true))
        {
            EndChild();
            return;
        }

        var names = GuiStyle.ColorNames;
        var colors = style.Colors;
        for (var index = 0; index < colors.Length; ++index)
        {
            var name = names[index];
            if (tools.ColorFilter.Length > 0 && !name.Contains(tools.ColorFilter, StringComparison.OrdinalIgnoreCase))
                continue;
            PushID(index);
            ColorEdit4("##Color", ref colors[index]);
            if (colors[index] != reference.Colors[index])
            {
                SameLine();
                if (Button("Save"))
                    reference.Colors[index] = colors[index];
                SameLine();
                if (Button("Revert"))
                    colors[index] = reference.Colors[index];
            }

            SameLine(0, style.ItemInnerSpacing.X);
            TextUnformatted(name);
            PopID();
        }

        EndChild();
    }

    private static void StyleEditorFonts(GuiContext context, GuiDebugTools tools)
    {
        var atlas = context.FontAtlas;
        var io = context.IO;
        Text($"Atlas {atlas.TexWidth} x {atlas.TexHeight} pixels, rasterizer density {atlas.RasterizerDensity:F2}");
        DragFloat("Global font scale", ref io.FontGlobalScale, StyleEditorFontScaleSpeed, StyleEditorMinFontScale, StyleEditorMaxFontScale, StyleEditorFractionFormat);
        if (tools.DpiScale <= 0)
            tools.DpiScale = context.Style.FontScaleDpi;
        SliderFloat("Display scale", ref tools.DpiScale, StyleEditorMinDpiScale, StyleEditorMaxDpiScale, StyleEditorFractionFormat);
        SameLine();
        if (Button("Apply"))
            SetDpiScale(context, tools.DpiScale);
        Checkbox("Follow the display's scale", ref io.ConfigDpiScaleFromDisplay);
        Text($"The display asks for {io.DisplayContentScale:F2}, the style is at {context.Style.FontScaleDpi:F2}");
        foreach (var font in atlas.Fonts)
            BulletText($"'{font.Source.Name}', {font.FontSize:F1} pixels, {font.GlyphCount} glyphs");
    }

    /// <summary>Draws a slider, a checkbox or a combo box for each value of the style, under a title for each group.</summary>
    private readonly struct StyleEditorVisitor : IGuiStyleVisitor
    {
        public void Section(string title) => SeparatorText(title);

        public void Float(string name, ref float value, float min, float max, string format) => SliderFloat(name, ref value, min, max, format);

        public void Vector(string name, ref Vector2 value, float min, float max, string format) => SliderFloat2(name, ref value, min, max, format);

        public void Bool(string name, ref bool value) => Checkbox(name, ref value);

        public void Enum(string name, ref int value, string[] labels, int[] values, bool isFlags)
        {
            if (isFlags)
            {
                if (!TreeNode(name))
                    return;
                for (var index = 0; index < labels.Length; ++index)
                    CheckboxFlags(labels[index], ref value, values[index]);
                TreePop();
                return;
            }

            var selected = Array.IndexOf(values, value);
            if (!BeginCombo(name, selected >= 0 ? labels[selected] : "?"))
                return;
            for (var index = 0; index < labels.Length; ++index)
            {
                if (Selectable(labels[index], index == selected))
                    value = values[index];
            }

            EndCombo();
        }
    }
}
