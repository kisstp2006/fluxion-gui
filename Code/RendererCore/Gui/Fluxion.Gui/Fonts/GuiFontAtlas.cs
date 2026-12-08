// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Packs the glyphs of one or more fonts into one texture with a white pixel for solid shapes. Add fonts, call <see cref="Build"/>, upload
/// <see cref="TexPixelsRGBA32"/> as a texture and set <see cref="TextureId"/>; a renderer does both. Several UIs may share an atlas.
/// </summary>
public sealed class GuiFontAtlas : IDisposable
{
    /// <summary>The size of the default font, in pixels from the ascent to the descent.</summary>
    public const float DefaultFontSize = 16;

    private const string DefaultFontResource = "Fluxion.Gui.LatoLatin-Regular.ttf";
    private const string DefaultFontName = "Lato";

    private const int MinTextureWidth = 256;
    private const int MaxTextureWidth = 4096;
    private const float PackingSlack = 1.1f;
    private const int Padding = 1;
    private const int WhiteSize = 2;
    private const int BytesPerPixel = 4;
    private const float MinRasterizerDensity = 0.25f;

    private readonly GuiList<GuiFont> _fonts = new();
    private readonly GuiList<char> _characters = new();
    private readonly GuiList<PackedGlyph> _packed = new();
    private readonly bool[] _taken = new bool[char.MaxValue + 1];
    private byte[] _coverage = [];
    private float _rasterizerDensity = 1;

    /// <summary>The fonts, the first is the default font of contexts.</summary>
    public ReadOnlySpan<GuiFont> Fonts => _fonts.AsSpan();

    /// <summary>The texture, white with the coverage in alpha; empty before <see cref="Build"/>.</summary>
    public byte[] TexPixelsRGBA32 { get; private set; } = [];

    /// <summary>The width of the texture.</summary>
    public int TexWidth { get; private set; }

    /// <summary>The height of the texture.</summary>
    public int TexHeight { get; private set; }

    /// <summary>The texture coordinate of the center of the white pixels.</summary>
    public Vector2 TexUvWhitePixel { get; private set; }

    /// <summary>The texture that the renderer created for the atlas.</summary>
    public GuiTextureId TextureId { get; set; }

    /// <summary>True when the texture should be sampled without filtering, as a pixel font is.</summary>
    public bool PreferPointFiltering { get; set; }

    /// <summary>True after <see cref="Build"/> until fonts change.</summary>
    public bool IsBuilt { get; private set; }

    /// <summary>True when text used characters that a font has but the atlas does not yet; the next <see cref="Gui.NewFrame"/> builds the atlas again.</summary>
    public bool HasRequestedGlyphs { get; internal set; }

    /// <summary>Counts the builds, so that renderers know when to upload the texture again.</summary>
    public int Version { get; private set; }

    /// <summary>
    /// How many texture pixels the glyphs get per pixel of their font size: 2 rasterizes a 16 pixel font at 32 pixels, so text drawn twice as big
    /// stays sharp; the sizes of the glyphs stay those of the font. Changing it builds the atlas again. <see cref="Gui.NewFrame"/> sets it to the
    /// <see cref="GuiStyle.FontScaleDpi"/> of its context.
    /// </summary>
    public float RasterizerDensity
    {
        get => _rasterizerDensity;
        set
        {
            var density = float.Max(value, MinRasterizerDensity);
            if (density == _rasterizerDensity)
                return;
            _rasterizerDensity = density;
            IsBuilt = false;
        }
    }

    /// <summary>
    /// Adds a font from a source at a size in pixels; 0 uses the native size of the source, or with <see cref="GuiFontConfig.MergeMode"/> the size
    /// of the font it merges into. A merged source returns the font it went into.
    /// </summary>
    public GuiFont AddFont(GuiFontSource source, float sizePixels = 0, GuiFontConfig? config = null)
    {
        config ??= new GuiFontConfig();
        IsBuilt = false;
        if (config.MergeMode && !_fonts.IsEmpty)
        {
            var target = _fonts.Last();
            target.AddSource(source, config, source.GetRasterizedSize(sizePixels > 0 ? sizePixels : target.FontSize));
            return target;
        }

        var size = source.GetRasterizedSize(sizePixels > 0 ? sizePixels : source.NativeSize);
        var font = new GuiFont(this, source, size);
        font.AddSource(source, config, size);
        _fonts.Add(font);
        return font;
    }

    /// <summary>Adds the font built into the library, Lato Regular.</summary>
    public GuiFont AddFontDefault(float sizePixels = DefaultFontSize, GuiFontConfig? config = null)
    {
        using var stream = typeof(GuiFontAtlas).Assembly.GetManifestResourceStream(DefaultFontResource)
            ?? throw new InvalidOperationException($"the default font {DefaultFontResource} is not in the library");
        var data = new byte[stream.Length];
        stream.ReadExactly(data);
        return AddFontFromMemory(data, DefaultFontName, sizePixels, config);
    }

    /// <summary>Adds a TrueType font from its file's bytes; throws when they are not a font this reader takes.</summary>
    public GuiFont AddFontFromMemory(byte[] data, string name, float sizePixels = DefaultFontSize, GuiFontConfig? config = null)
    {
        if (!TrueTypeFont.TryLoad(data, out var font))
            throw new ArgumentException($"{name} is not a TrueType font this reader takes", nameof(data));
        return AddFont(new GuiTrueTypeFontSource(font, name), sizePixels, config);
    }

    /// <summary>Adds a TrueType font from a file.</summary>
    public GuiFont AddFontFromFile(string path, float sizePixels = DefaultFontSize, GuiFontConfig? config = null)
        => AddFontFromMemory(File.ReadAllBytes(path), Path.GetFileNameWithoutExtension(path), sizePixels, config);

    /// <summary>Removes all fonts and the texture.</summary>
    public void Clear()
    {
        foreach (var font in _fonts)
            font.Dispose();
        _fonts.Clear();
        TexPixelsRGBA32 = [];
        (TexWidth, TexHeight, IsBuilt, HasRequestedGlyphs) = (0, 0, false, false);
    }

    /// <summary>Removes all fonts and releases the memory of the atlas.</summary>
    public void Dispose()
    {
        Clear();
        _fonts.Dispose();
        _characters.Dispose();
        _packed.Dispose();
    }

    /// <summary>Rasterizes all fonts into the texture; adds the default font when there is none.</summary>
    public void Build()
    {
        if (_fonts.IsEmpty)
            AddFontDefault();
        HasRequestedGlyphs = false;
        _packed.Clear();
        var area = (WhiteSize + Padding) * (WhiteSize + Padding);
        foreach (var font in _fonts)
            area += CollectGlyphs(font);
        var side = (uint)(float.Sqrt(area) * PackingSlack);
        TexWidth = (int)uint.Clamp(System.Numerics.BitOperations.RoundUpToPowerOf2(side), MinTextureWidth, MaxTextureWidth);
        TexHeight = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)Place());
        TexPixelsRGBA32 = new byte[TexWidth * TexHeight * BytesPerPixel];
        for (var index = 0; index < TexPixelsRGBA32.Length; index += BytesPerPixel)
            TexPixelsRGBA32.AsSpan(index, BytesPerPixel - 1).Fill(byte.MaxValue);
        for (var row = 0; row < WhiteSize; ++row)
        {
            for (var column = 0; column < WhiteSize; ++column)
                SetAlpha(column, row, byte.MaxValue);
        }

        TexUvWhitePixel = new Vector2((float)WhiteSize / 2 / TexWidth, (float)WhiteSize / 2 / TexHeight);
        foreach (var font in _fonts)
            font.BeginBuild();
        foreach (ref readonly var packed in _packed.AsSpan())
            WriteGlyph(packed);
        foreach (var font in _fonts)
            font.EndBuild();
        IsBuilt = true;
        ++Version;
    }

    /// <summary>Lists the glyphs of the font's sources and of the characters text asked for, each character from the first source that has it; returns their area.</summary>
    private int CollectGlyphs(GuiFont font)
    {
        var first = _packed.Count;
        var area = 0;
        var sources = font.Sources;
        for (var index = 0; index < sources.Count; ++index)
        {
            var config = sources[index].Config;
            _characters.Clear();
            if (config.GlyphsOnDemand)
            {
                _characters.Add(' ');
                _characters.Add(sources[index].Source.FallbackCharacter);
            }
            else
            {
                sources[index].Source.GetCharacters(_characters);
            }

            foreach (var character in _characters)
                area += Take(font, index, character);
        }

        foreach (var character in font.RequestedCharacters)
        {
            for (var index = 0; index < sources.Count; ++index)
            {
                if (!_taken[character] && sources[index].Source.HasCharacter(character))
                    area += Take(font, index, character);
            }
        }

        foreach (ref readonly var packed in _packed.AsSpan()[first..])
            _taken[packed.Character] = false;
        return area;
    }

    private int Take(GuiFont font, int sourceIndex, char character)
    {
        if (_taken[character])
            return 0;
        var (source, _, size) = font.Sources[sourceIndex];
        if (!source.TryGetGlyph(character, RasterSize(source, size), out var glyph))
            return 0;
        _taken[character] = true;
        _packed.Add(new PackedGlyph(font, sourceIndex, character, glyph));
        return (glyph.Width + Padding) * (glyph.Height + Padding);
    }

    /// <summary>Places the glyphs in rows across the texture; returns the height they need.</summary>
    private int Place()
    {
        var (cursorX, cursorY, rowHeight) = (WhiteSize + Padding, 0, WhiteSize);
        foreach (ref var packed in _packed.AsSpan())
        {
            var glyph = packed.Glyph;
            if (cursorX + glyph.Width + Padding > TexWidth)
                (cursorX, cursorY, rowHeight) = (0, cursorY + rowHeight + Padding, 0);
            (packed.X, packed.Y) = (cursorX, cursorY);
            cursorX += glyph.Width + Padding;
            rowHeight = int.Max(rowHeight, glyph.Height);
        }

        return cursorY + rowHeight + Padding;
    }

    private void WriteGlyph(in PackedGlyph packed)
    {
        var font = packed.Font;
        var (source, config, size) = font.Sources[packed.Source];
        var rasterSize = RasterSize(source, size);
        var toFontPixels = size / rasterSize;
        var glyph = packed.Glyph;
        var visible = glyph.Width > 0 && glyph.Height > 0;
        if (visible)
        {
            if (_coverage.Length < glyph.Width * glyph.Height)
                _coverage = new byte[glyph.Width * glyph.Height];
            source.RasterizeGlyph(packed.Character, rasterSize, _coverage, glyph.Width);
            for (var row = 0; row < glyph.Height; ++row)
            {
                for (var column = 0; column < glyph.Width; ++column)
                    SetAlpha(packed.X + column, packed.Y + row, _coverage[(row * glyph.Width) + column]);
            }
        }

        var glyphAdvance = glyph.AdvanceX * toFontPixels;
        var advance = float.Max(float.Min(glyphAdvance, config.GlyphMaxAdvanceX), config.GlyphMinAdvanceX);
        var left = (glyph.OffsetX * toFontPixels) + config.GlyphOffset.X + ((advance - glyphAdvance) * GuiDrawList.Half);
        var top = (glyph.OffsetY * toFontPixels) - source.GetAscent(size) + font.Ascent + config.GlyphOffset.Y;
        font.AddGlyph(new GuiFontGlyph
        {
            Codepoint = packed.Character,
            Visible = visible,
            AdvanceX = advance,
            X0 = left,
            Y0 = top,
            X1 = left + (glyph.Width * toFontPixels),
            Y1 = top + (glyph.Height * toFontPixels),
            U0 = (float)packed.X / TexWidth,
            V0 = (float)packed.Y / TexHeight,
            U1 = (float)(packed.X + glyph.Width) / TexWidth,
            V1 = (float)(packed.Y + glyph.Height) / TexHeight,
        });
    }

    /// <summary>The size the source rasterizes a font size at, with the density; a bitmap font answers with the size it has.</summary>
    private float RasterSize(GuiFontSource source, float size) => source.GetRasterizedSize(size * _rasterizerDensity);

    private void SetAlpha(int column, int row, byte alpha) => TexPixelsRGBA32[(((row * TexWidth) + column) * BytesPerPixel) + BytesPerPixel - 1] = alpha;

    /// <summary>A glyph on its way into the texture: whose it is, its metrics and its place.</summary>
    private record struct PackedGlyph(GuiFont Font, int Source, char Character, GuiFontSourceGlyph Glyph)
    {
        public int X;
        public int Y;
    }
}
