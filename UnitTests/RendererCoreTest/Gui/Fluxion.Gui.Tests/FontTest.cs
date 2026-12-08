// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class FontTest
{
    private const char FirstIcon = '';
    private const char LastIcon = '';
    private const float BigSize = 32;

    internal static void PushPop() => UITestContext.Run(static ui =>
    {
        var atlas = ui.Context.FontAtlas;
        if (atlas.Fonts.IsEmpty)
            atlas.AddFontDefault();
        var big = atlas.AddFontDefault(BigSize);
        var (normal, pushed, sized, popped, scaled, other) = (0f, 0f, 0f, 0f, 0f, 0f);
        var (normalWidth, pushedWidth) = (0f, 0f);
        GuiFont? pushedFont = null;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            normal = Gui.GetFontSize();
            normalWidth = Gui.CalcTextSize("Hello").X;
            Gui.PushFont(big);
            (pushed, pushedWidth, pushedFont) = (Gui.GetFontSize(), Gui.CalcTextSize("Hello").X, Gui.GetFont());
            Gui.PushFont(null, 24);
            sized = Gui.GetFontSize();
            Gui.PopFont();
            Gui.PopFont();
            popped = Gui.GetFontSize();
            Gui.SetWindowFontScale(2);
            scaled = Gui.GetFontSize();
            Gui.SetWindowFontScale(1);
            Gui.End();
            Gui.Begin("Other");
            other = Gui.GetFontSize();
            Gui.End();
        };
        ui.Frames(2);
        Test.Float(normal, GuiFontAtlas.DefaultFontSize, 0.01);
        Test.Float(pushed, BigSize, 0.01);
        Test.Bool(pushedFont == big && pushedWidth > normalWidth * 1.5f);
        Test.Float(sized, 24, 0.01);
        Test.Float(popped, normal, 0.01);
        Test.Float(scaled, normal * 2, 0.01);
        Test.Float(other, normal, 0.01);
    });

    internal static void MergeAndOnDemand()
    {
        using var atlas = new GuiFontAtlas();
        var main = atlas.AddFontDefault();
        var merged = atlas.AddFont(new BoxFontSource(), 0, new GuiFontConfig { MergeMode = true, GlyphMinAdvanceX = 20, GlyphOffset = new Vector2(0, 1) });
        var demand = atlas.AddFont(new BoxFontSource(), 0, new GuiFontConfig { GlyphsOnDemand = true });
        atlas.Build();
        Test.Bool(merged == main && atlas.Fonts.Length == 2);
        Test.Bool(main.HasGlyph('A') && main.HasGlyph(FirstIcon) && !main.HasGlyph((char)(FirstIcon + 1)));
        ref readonly var icon = ref main.FindGlyph(FirstIcon);
        Test.Float(icon.AdvanceX, 20, 0.01);
        Test.Bool(icon.Visible && icon.X0 > 0);
        Test.Bool(!demand.HasGlyph(FirstIcon) && !atlas.HasRequestedGlyphs);

        var version = atlas.Version;
        demand.CalcTextSizeA(demand.FontSize, float.MaxValue, 0, "", out _);
        main.CalcTextSizeA(main.FontSize, float.MaxValue, 0, "一", out _);
        Test.Bool(atlas.HasRequestedGlyphs && !demand.HasGlyph(''));
        atlas.Build();
        Test.Bool(atlas.Version == version + 1 && !atlas.HasRequestedGlyphs);
        Test.Bool(demand.HasGlyph('') && demand.HasGlyph('') && main.HasGlyph('') && !main.HasGlyph('一'));
        main.FindGlyph('一');
        Test.Bool(!atlas.HasRequestedGlyphs);
    }

    internal static void AtlasWidth()
    {
        using var atlas = new GuiFontAtlas();
        atlas.AddFontDefault();
        atlas.Build();
        Test.Int(atlas.TexWidth, 256);
        atlas.AddFontDefault(96);
        atlas.Build();
        Test.Bool(atlas.TexWidth > 256 && atlas.TexHeight <= atlas.TexWidth * 2, $"{atlas.TexWidth} x {atlas.TexHeight}");
    }

    /// <summary>Square glyphs for the private use characters from <see cref="FirstIcon"/> to <see cref="LastIcon"/>; only the first is listed.</summary>
    private sealed class BoxFontSource : GuiFontSource
    {
        private const float AscentRatio = 0.8f;
        private const int Side = 10;

        public override string Name => "Boxes";

        public override float NativeSize => GuiFontAtlas.DefaultFontSize;

        public override void GetCharacters(GuiList<char> characters) => characters.Add(FirstIcon);

        public override float GetAscent(float size) => size * AscentRatio;

        public override bool TryGetGlyph(char character, float size, out GuiFontSourceGlyph glyph)
        {
            glyph = default;
            if (character is < FirstIcon or > LastIcon)
                return false;
            glyph = new GuiFontSourceGlyph(Side, Side, 1, GetAscent(size) - Side, Side + 2);
            return true;
        }

        public override void RasterizeGlyph(char character, float size, Span<byte> coverage, int stride)
        {
            for (var row = 0; row < Side; ++row)
                coverage.Slice(row * stride, Side).Fill(byte.MaxValue);
        }
    }
}
