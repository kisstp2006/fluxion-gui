// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// The glyphs of a <see cref="TrueTypeFont"/> for a <see cref="GuiFontAtlas"/>, rasterized with anti-aliasing. The size of a font is the height of
/// its lines from the ascent to the descent, in pixels. The atlas gets the characters of <see cref="CharacterRanges"/> that the font has; by default
/// the printable ASCII and Latin-1 characters and Latin Extended-A, which covers the accented letters of most European languages.
/// </summary>
public sealed class GuiTrueTypeFontSource : GuiFontSource
{
    private const char FirstPrintable = ' ';
    private const char LastAscii = '~';
    private const char FirstLatin1 = ' ';
    private const char LastLatinExtendedA = 'ſ';
    private const int BitmapMargin = 1;

    private readonly TrueTypeFont _font;
    private readonly TrueTypeRasterizer _rasterizer = new();

    /// <summary>Uses the font; a font serves one source, because its outline functions keep scratch arrays.</summary>
    public GuiTrueTypeFontSource(TrueTypeFont font, string name)
    {
        _font = font;
        Name = name;
    }

    /// <inheritdoc/>
    public override string Name { get; }

    /// <inheritdoc/>
    public override float NativeSize => GuiFontAtlas.DefaultFontSize;

    /// <summary>The inclusive ranges of characters that the atlas gets; set them before the atlas is built.</summary>
    public (char First, char Last)[] CharacterRanges { get; set; } = [(FirstPrintable, LastAscii), (FirstLatin1, LastLatinExtendedA)];

    /// <inheritdoc/>
    public override void GetCharacters(GuiList<char> characters)
    {
        foreach (var (first, last) in CharacterRanges)
        {
            for (var character = first; character <= last && character >= first; ++character)
            {
                if (_font.FindGlyphIndex(character) != 0 || character == FirstPrintable)
                    characters.Add(character);
            }
        }

        if (characters.IndexOf(FallbackCharacter) < 0)
            characters.Add(FallbackCharacter);
    }

    /// <inheritdoc/>
    public override bool HasCharacter(char character) => _font.FindGlyphIndex(character) != 0 || character == FirstPrintable;

    /// <inheritdoc/>
    public override float GetAscent(float size) => _font.Ascent * _font.GetScaleForPixelHeight(size);

    /// <inheritdoc/>
    public override bool TryGetGlyph(char character, float size, out GuiFontSourceGlyph glyph)
    {
        glyph = default;
        var index = _font.FindGlyphIndex(character);
        if (index == 0 && character != FirstPrintable && character != FallbackCharacter)
            return false;
        var scale = _font.GetScaleForPixelHeight(size);
        _font.GetHorizontalMetrics(index, out var advance, out _);
        if (!GetBitmapBox(index, scale, out var left, out var top, out var right, out var bottom))
        {
            glyph = new GuiFontSourceGlyph(0, 0, 0, 0, advance * scale);
            return true;
        }

        glyph = new GuiFontSourceGlyph(right - left, bottom - top, left, GetAscent(size) + top, advance * scale);
        return true;
    }

    /// <inheritdoc/>
    public override void RasterizeGlyph(char character, float size, Span<byte> coverage, int stride)
    {
        var index = _font.FindGlyphIndex(character);
        var scale = _font.GetScaleForPixelHeight(size);
        if (!GetBitmapBox(index, scale, out var left, out var top, out var right, out var bottom))
            return;
        var lines = _font.GetGlyphLines(index, TrueTypeTransform.MakeBitmap(scale, left / scale, -top / scale));
        _rasterizer.Begin(right - left, bottom - top);
        _rasterizer.AddLines(lines);
        _rasterizer.Resolve(coverage, stride);
    }

    private bool GetBitmapBox(int glyph, float scale, out int left, out int top, out int right, out int bottom)
    {
        (left, top, right, bottom) = (0, 0, 0, 0);
        if (!_font.GetGlyphBox(glyph, out var minX, out var minY, out var maxX, out var maxY))
            return false;
        left = (int)float.Floor(minX * scale) - BitmapMargin;
        top = (int)float.Floor(-maxY * scale) - BitmapMargin;
        right = (int)float.Ceiling(maxX * scale) + BitmapMargin;
        bottom = (int)float.Ceiling(-minY * scale) + BitmapMargin;
        return true;
    }
}
