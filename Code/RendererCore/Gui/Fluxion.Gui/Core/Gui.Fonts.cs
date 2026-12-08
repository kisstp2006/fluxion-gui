// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>
    /// Draws the following text with the font at <paramref name="size"/> pixels until <see cref="PopFont"/>; null keeps the current font and a size of
    /// 0 or less uses the size of the font. The glyphs are scaled from the size the atlas rasterized, so add a font at each size that should be sharp.
    /// </summary>
    public static void PushFont(GuiFont? font, float size = 0)
    {
        var context = Context;
        font ??= context.Font ?? context.FontAtlas.Fonts[0];
        context.FontStack.Add((context.Font!, context.FontBaseSize));
        SetCurrentFont(context, font, size > 0 ? size : font.FontSize * font.Scale * context.IO.FontGlobalScale);
    }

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
