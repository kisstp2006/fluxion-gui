// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Provides the glyphs of a font to a <see cref="GuiFontAtlas"/>: the characters it has, their metrics and their coverage bitmaps at a size.
/// <see cref="GuiTrueTypeFontSource"/> is one, which reads TrueType fonts; a bitmap font can be another.
/// </summary>
public abstract class GuiFontSource
{
    /// <summary>A name for debugging.</summary>
    public abstract string Name { get; }

    /// <summary>The size in pixels the font is drawn at best; atlases use it when no size is given.</summary>
    public abstract float NativeSize { get; }

    /// <summary>The character that is drawn for characters the font does not have.</summary>
    public virtual char FallbackCharacter => '?';

    /// <summary>The size in pixels that the source really rasterizes when <paramref name="requestedSize"/> is asked for; pixel fonts round it.</summary>
    public virtual float GetRasterizedSize(float requestedSize) => requestedSize;

    /// <summary>Appends the characters of the font to <paramref name="characters"/>.</summary>
    public abstract void GetCharacters(GuiList<char> characters);

    /// <summary>The distance from the top of a line to the base line at the size.</summary>
    public abstract float GetAscent(float size);

    /// <summary>True when the font has the character.</summary>
    public virtual bool HasCharacter(char character) => TryGetGlyph(character, NativeSize, out _);

    /// <summary>The metrics of a glyph at the size; false when the font does not have the character.</summary>
    public abstract bool TryGetGlyph(char character, float size, out GuiFontSourceGlyph glyph);

    /// <summary>Writes the coverage of the glyph, 0 to 255, into <paramref name="coverage"/>, which has the size of the glyph and <paramref name="stride"/> bytes per row.</summary>
    public abstract void RasterizeGlyph(char character, float size, Span<byte> coverage, int stride);
}
