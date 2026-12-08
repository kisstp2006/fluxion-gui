// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>
    /// Draws the following text with the font at <paramref name="size"/> pixels, times <see cref="GuiStyle.FontScaleDpi"/>, until <see cref="PopFont"/>;
    /// null keeps the current font and a size of 0 or less uses the size of the font. The glyphs are scaled from the size the atlas rasterized, so
    /// add a font at each size that should be sharp.
    /// </summary>
    public static void PushFont(GuiFont? font, float size = 0)
    {
        var context = Context;
        font ??= context.Font ?? context.FontAtlas.Fonts[0];
        context.FontStack.Add((context.Font!, context.FontBaseSize));
        SetCurrentFont(context, font, size > 0 ? size * context.Style.FontScaleDpi : DefaultFontSize(context, font));
    }

    /// <summary>
    /// Scales the UI for a display with <paramref name="scale"/> times the usual pixel density, 1.5 at 144 dpi on Windows: multiplies the sizes of
    /// the style with the change since the last scale, sets <see cref="GuiStyle.FontScaleDpi"/> and rasterizes the fonts at that density, so text
    /// stays sharp. Sizes are rounded to whole pixels, so going back and forth can move a size by a pixel. With
    /// <see cref="GuiIO.ConfigDpiScaleFromDisplay"/> <see cref="NewFrame"/> calls it when <see cref="GuiIO.DisplayContentScale"/> changes.
    /// </summary>
    public static void SetDpiScale(float scale) => SetDpiScale(Context, scale);

    internal static void SetDpiScale(GuiContext context, float scale)
    {
        if (scale <= 0)
            throw new ArgumentOutOfRangeException(nameof(scale), scale, "The scale of a display is above 0.");
        var style = context.Style;
        if (scale != style.FontScaleDpi)
            style.ScaleAllSizes(scale / style.FontScaleDpi);
        style.FontScaleDpi = scale;
        context.FontAtlas.RasterizerDensity = scale;
    }

    private static float DefaultFontSize(GuiContext context, GuiFont font) => font.FontSize * font.Scale * context.IO.FontGlobalScale * context.Style.FontScaleDpi;

    /// <summary>Goes back to the font before the last <see cref="PushFont"/>.</summary>
    public static void PopFont()
    {
        var context = Context;
        if (context.FontStack.IsEmpty)
        {
            context.IO.Warn("Gui.PopFont() without Gui.PushFont().");
            return;
        }

        var (font, size) = context.FontStack.Last();
        context.FontStack.RemoveLast();
        SetCurrentFont(context, font, size);
    }

    /// <summary>Scales the text of the current window, on top of the font size; 1 is the normal size.</summary>
    public static void SetWindowFontScale(float scale)
    {
        var context = Context;
        CurrentWindow.FontWindowScale = scale;
        UpdateFontSize(context);
    }

    /// <summary>The size in pixels of the current font before the scale of the window.</summary>
    public static float GetFontBaseSize() => Context.FontBaseSize;

    private static void SetCurrentFont(GuiContext context, GuiFont font, float baseSize)
    {
        context.Font = font;
        context.FontBaseSize = baseSize;
        context.DrawListSharedData.Font = font;
        UpdateFontSize(context);
    }

    private static void UpdateFontSize(GuiContext context)
    {
        context.FontSize = context.FontBaseSize * (context.CurrentWindow?.FontWindowScale ?? 1);
        context.DrawListSharedData.FontSize = context.FontSize;
    }
}
