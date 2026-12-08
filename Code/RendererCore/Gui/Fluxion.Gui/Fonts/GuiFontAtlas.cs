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

    private const int TextureWidth = 256;
    private const int Padding = 1;
    private const int WhiteSize = 2;
    private const int BytesPerPixel = 4;

    private readonly GuiList<GuiFont> _fonts = new();
    private readonly GuiList<char> _characters = new();
    private byte[] _coverage = [];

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

    /// <summary>Counts the builds, so that renderers know when to upload the texture again.</summary>
    public int Version { get; private set; }

    /// <summary>Adds a font from a source at a size in pixels; 0 uses the native size of the source.</summary>
    public GuiFont AddFont(GuiFontSource source, float sizePixels = 0)
    {
        var size = source.GetRasterizedSize(sizePixels > 0 ? sizePixels : source.NativeSize);
        var font = new GuiFont(this, source, size);
        _fonts.Add(font);
        IsBuilt = false;
        return font;
    }

    /// <summary>Adds the font built into the library, Lato Regular.</summary>
    public GuiFont AddFontDefault(float sizePixels = DefaultFontSize)
    {
        using var stream = typeof(GuiFontAtlas).Assembly.GetManifestResourceStream(DefaultFontResource)
            ?? throw new InvalidOperationException($"the default font {DefaultFontResource} is not in the library");
        var data = new byte[stream.Length];
        stream.ReadExactly(data);
        return AddFontFromMemory(data, DefaultFontName, sizePixels);
    }

    /// <summary>Adds a TrueType font from its file's bytes; throws when they are not a font this reader takes.</summary>
    public GuiFont AddFontFromMemory(byte[] data, string name, float sizePixels = DefaultFontSize)
    {
        if (!TrueTypeFont.TryLoad(data, out var font))
            throw new ArgumentException($"{name} is not a TrueType font this reader takes", nameof(data));
        return AddFont(new GuiTrueTypeFontSource(font, name), sizePixels);
    }

    /// <summary>Adds a TrueType font from a file.</summary>
    public GuiFont AddFontFromFile(string path, float sizePixels = DefaultFontSize)
        => AddFontFromMemory(File.ReadAllBytes(path), Path.GetFileNameWithoutExtension(path), sizePixels);

    /// <summary>Removes all fonts and the texture.</summary>
    public void Clear()
    {
        foreach (var font in _fonts)
            font.Dispose();
        _fonts.Clear();
        TexPixelsRGBA32 = [];
        (TexWidth, TexHeight, IsBuilt) = (0, 0, false);
    }

    /// <summary>Removes all fonts and releases the memory of the atlas.</summary>
    public void Dispose()
    {
        Clear();
        _fonts.Dispose();
        _characters.Dispose();
    }

    /// <summary>Rasterizes all fonts into the texture; adds the default font when there is none.</summary>
    public void Build()
    {
        if (_fonts.IsEmpty)
            AddFontDefault();
        var height = Pack(false);
        TexWidth = TextureWidth;
        TexHeight = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)height);
        TexPixelsRGBA32 = new byte[TexWidth * TexHeight * BytesPerPixel];
        for (var index = 0; index < TexPixelsRGBA32.Length; index += BytesPerPixel)
            TexPixelsRGBA32.AsSpan(index, BytesPerPixel - 1).Fill(byte.MaxValue);
        for (var row = 0; row < WhiteSize; ++row)
        {
            for (var column = 0; column < WhiteSize; ++column)
                SetAlpha(column, row, byte.MaxValue);
        }

        TexUvWhitePixel = new Vector2((float)WhiteSize / 2 / TexWidth, (float)WhiteSize / 2 / TexHeight);
        Pack(true);
        IsBuilt = true;
        ++Version;
    }

    private int Pack(bool write)
    {
        var (cursorX, cursorY, rowHeight) = (WhiteSize + Padding, 0, WhiteSize);
        foreach (var font in _fonts)
        {
            _characters.Clear();
            font.Source.GetCharacters(_characters);
            if (write)
                font.BeginBuild();
            foreach (var character in _characters)
            {
                if (!font.Source.TryGetGlyph(character, font.FontSize, out var glyph))
                    continue;
                if (cursorX + glyph.Width + Padding > TextureWidth)
                    (cursorX, cursorY, rowHeight) = (0, cursorY + rowHeight + Padding, 0);
                if (write)
                    WriteGlyph(font, character, glyph, cursorX, cursorY);
                cursorX += glyph.Width + Padding;
                rowHeight = int.Max(rowHeight, glyph.Height);
            }

            if (write)
                font.EndBuild();
        }

        return cursorY + rowHeight + Padding;
    }

    private void WriteGlyph(GuiFont font, char character, in GuiFontSourceGlyph glyph, int left, int top)
    {
        var visible = glyph.Width > 0 && glyph.Height > 0;
        if (visible)
        {
            if (_coverage.Length < glyph.Width * glyph.Height)
                _coverage = new byte[glyph.Width * glyph.Height];
            font.Source.RasterizeGlyph(character, font.FontSize, _coverage, glyph.Width);
            for (var row = 0; row < glyph.Height; ++row)
            {
                for (var column = 0; column < glyph.Width; ++column)
                    SetAlpha(left + column, top + row, _coverage[(row * glyph.Width) + column]);
            }
        }

        font.AddGlyph(new GuiFontGlyph
        {
            Codepoint = character,
            Visible = visible,
            AdvanceX = glyph.AdvanceX,
            X0 = glyph.OffsetX,
            Y0 = glyph.OffsetY,
            X1 = glyph.OffsetX + glyph.Width,
            Y1 = glyph.OffsetY + glyph.Height,
            U0 = (float)left / TexWidth,
            V0 = (float)top / TexHeight,
            U1 = (float)(left + glyph.Width) / TexWidth,
            V1 = (float)(top + glyph.Height) / TexHeight,
        });
    }

    private void SetAlpha(int column, int row, byte alpha) => TexPixelsRGBA32[(((row * TexWidth) + column) * BytesPerPixel) + BytesPerPixel - 1] = alpha;
}
