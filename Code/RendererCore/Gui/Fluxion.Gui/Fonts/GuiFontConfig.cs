// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>How <see cref="GuiFontAtlas.AddFont(GuiFontSource, float, GuiFontConfig?)"/> adds a font, for example an icon font merged into the last one.</summary>
public sealed class GuiFontConfig
{
    /// <summary>Adds the glyphs to the font added last instead of making a new font; characters that font already has stay its own.</summary>
    public bool MergeMode;

    /// <summary>Moves every glyph of the source by this many pixels.</summary>
    public Vector2 GlyphOffset;

    /// <summary>Makes narrower glyphs at least this wide, centered, as icons in a column want.</summary>
    public float GlyphMinAdvanceX;

    /// <summary>Makes wider glyphs at most this wide.</summary>
    public float GlyphMaxAdvanceX = float.MaxValue;

    /// <summary>Glyphs only come in when text first uses them, after the next <see cref="Gui.NewFrame"/>; for big fonts such as CJK.</summary>
    public bool GlyphsOnDemand;
}
