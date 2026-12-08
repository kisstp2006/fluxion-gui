// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>A font of a <see cref="GuiFontAtlas"/> at one size: its glyphs, its metrics and the text layout and rendering.</summary>
public sealed partial class GuiFont : IDisposable
{
    private const int TabSpaces = 4;
    private const int MaxDirectCharacter = 256;

    private readonly GuiList<GuiFontGlyph> _glyphs = new();
    private readonly short[] _directLookup = new short[MaxDirectCharacter];
    private readonly GuiMap<char, int> _otherLookup = new();
    private readonly GuiList<(GuiFontSource Source, GuiFontConfig Config, float Size)> _sources = new();
    private readonly GuiList<char> _requestedCharacters = new();
    private readonly GuiMap<char, bool> _checkedCharacters = new();
    private int _fallbackIndex = -1;

    internal GuiFont(GuiFontAtlas atlas, GuiFontSource source, float size)
    {
        ContainerAtlas = atlas;
        Source = source;
        FontSize = size;
        Ascent = source.GetAscent(size);
        Descent = size - Ascent;
    }

    /// <summary>The atlas that holds the glyphs.</summary>
    public GuiFontAtlas ContainerAtlas { get; }

    /// <summary>Where the glyphs come from.</summary>
    public GuiFontSource Source { get; }

    /// <summary>The height of a line in pixels at the size the glyphs were rasterized.</summary>
    public float FontSize { get; }

    /// <summary>The distance from the top of a line to the base line.</summary>
    public float Ascent { get; }

    /// <summary>The distance from the base line to the bottom of a line.</summary>
    public float Descent { get; }

    /// <summary>An extra scale, multiplied with the sizes the text is drawn at.</summary>
    public float Scale { get; set; } = 1;

    /// <summary>The number of glyphs.</summary>
    public int GlyphCount => _glyphs.Count;

    /// <summary>
    /// The glyph of the character, or the fallback glyph. A character that a source of the font has but the atlas does not is requested, and the
    /// next <see cref="Gui.NewFrame"/> builds the atlas with it.
    /// </summary>
    public ref readonly GuiFontGlyph FindGlyph(char character)
    {
        var index = FindGlyphIndex(character);
        if (index >= 0)
            return ref _glyphs[index];
        RequestGlyph(character);
        return ref _glyphs[_fallbackIndex];
    }

    /// <summary>True when the atlas has a glyph for the character in this font.</summary>
    public bool HasGlyph(char character) => FindGlyphIndex(character) >= 0;

    internal GuiList<(GuiFontSource Source, GuiFontConfig Config, float Size)> Sources => _sources;

    internal ReadOnlySpan<char> RequestedCharacters => _requestedCharacters.AsSpan();

    internal void AddSource(GuiFontSource source, GuiFontConfig config, float size) => _sources.Add((source, config, size));

    private void RequestGlyph(char character)
    {
        if (character < ' ' || _checkedCharacters.Contains(character))
            return;
        var available = false;
        foreach (var (source, _, _) in _sources)
            available |= source.HasCharacter(character);
        _checkedCharacters.Insert(character, available);
        if (!available)
            return;
        _requestedCharacters.Add(character);
        ContainerAtlas.HasRequestedGlyphs = true;
    }

    /// <summary>The distance to the next character at the size of the font.</summary>
    public float GetCharAdvance(char character) => character == '\t' ? FindGlyph(' ').AdvanceX * TabSpaces : FindGlyph(character).AdvanceX;

    /// <summary>
    /// The size of the text at <paramref name="size"/>. Lines break at new lines and, when <paramref name="wrapWidth"/> is above 0, before words
    /// that do not fit; the layout stops at <paramref name="maxWidth"/> and returns the number of characters it measured.
    /// </summary>
    public Vector2 CalcTextSizeA(float size, float maxWidth, float wrapWidth, ReadOnlySpan<char> text, out int measured)
    {
        var scale = size / FontSize;
        var lineHeight = size;
        var (lineWidth, width, height) = (0.0f, 0.0f, 0.0f);
        var index = 0;
        var wrapEnd = wrapWidth > 0 ? CalcWordWrapPosition(scale, text, wrapWidth) : text.Length;
        while (index < text.Length)
        {
            if (index >= wrapEnd && wrapWidth > 0)
            {
                width = float.Max(width, lineWidth);
                height += lineHeight;
                lineWidth = 0;
                index = SkipBlanks(text, index);
                wrapEnd = index + CalcWordWrapPosition(scale, text[index..], wrapWidth);
                continue;
            }

            var character = text[index];
            if (character == '\n')
            {
                width = float.Max(width, lineWidth);
                height += lineHeight;
                lineWidth = 0;
                ++index;
                if (wrapWidth > 0)
                    wrapEnd = index + CalcWordWrapPosition(scale, text[index..], wrapWidth);
                continue;
            }

            if (character == '\r')
            {
                ++index;
                continue;
            }

            var advance = GetCharAdvance(character) * scale;
            if (lineWidth + advance > maxWidth)
                break;
            lineWidth += advance;
            ++index;
        }

        measured = index;
        width = float.Max(width, lineWidth);
        if (lineWidth > 0 || height == 0)
            height += lineHeight;
        return new Vector2(width, height);
    }

    /// <summary>The number of characters of the first line of the text that fit into <paramref name="wrapWidth"/> at the scale, breaking after whole words.</summary>
    public int CalcWordWrapPosition(float scale, ReadOnlySpan<char> text, float wrapWidth)
    {
        var (lineWidth, wordEnd, wordWidth, inWord) = (0.0f, 0, 0.0f, false);
        for (var index = 0; index < text.Length; ++index)
        {
            var character = text[index];
            if (character == '\n')
                return index;
            var advance = GetCharAdvance(character) * scale;
            var blank = character == ' ' || character == '\t';
            if (blank)
            {
                if (inWord)
                {
                    lineWidth += wordWidth;
                    wordWidth = 0;
                    wordEnd = index;
                    inWord = false;
                }

                lineWidth += advance;
                continue;
            }

            if (lineWidth + wordWidth + advance > wrapWidth)
                return wordEnd > 0 ? wordEnd : int.Max(index, 1);
            wordWidth += advance;
            inWord = true;
        }

        return text.Length;
    }

    /// <summary>Releases the glyphs; the atlas disposes its fonts.</summary>
    public void Dispose()
    {
        _glyphs.Dispose();
        _otherLookup.Dispose();
        _sources.Dispose();
        _requestedCharacters.Dispose();
        _checkedCharacters.Dispose();
    }

    internal void BeginBuild()
    {
        _glyphs.Clear();
        _otherLookup.Clear();
        Array.Fill(_directLookup, (short)-1);
        _fallbackIndex = -1;
    }

    internal void AddGlyph(in GuiFontGlyph glyph)
    {
        var index = _glyphs.Count;
        _glyphs.Add(glyph);
        if (glyph.Codepoint < MaxDirectCharacter)
            _directLookup[glyph.Codepoint] = (short)index;
        else
            _otherLookup[glyph.Codepoint] = index;
    }

    internal void EndBuild()
    {
        _fallbackIndex = FindGlyphIndex(Source.FallbackCharacter);
        if (_fallbackIndex < 0)
            _fallbackIndex = FindGlyphIndex(' ');
        if (_fallbackIndex < 0)
        {
            _glyphs.Add(new GuiFontGlyph { Codepoint = ' ', AdvanceX = FontSize * GuiDrawList.Half });
            _fallbackIndex = _glyphs.Count - 1;
        }
    }

    private int FindGlyphIndex(char character)
    {
        if (character < MaxDirectCharacter)
            return _directLookup[character];
        return _otherLookup.TryGetValue(character, out var index) ? index : -1;
    }

    private static int SkipBlanks(ReadOnlySpan<char> text, int index)
    {
        while (index < text.Length && (text[index] == ' ' || text[index] == '\t'))
            ++index;
        if (index < text.Length && text[index] == '\n')
            ++index;
        return index;
    }
}
