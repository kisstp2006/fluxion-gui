// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class DrawListTest
{
    private static readonly GuiDrawListSharedData s_shared = new() { ClipRectFullscreen = new Vector4(0, 0, 800, 600), InitialFlags = GuiDrawListFlags.None };
    internal static void Primitives()
    {
        s_shared.SetCircleTessellationMaxError(0.3f);
        using var list = new GuiDrawList(s_shared);
        list.AddRectFilled(new Vector2(10, 10), new Vector2(20, 30), GuiColor.White);
        Test.Int(list.VtxBuffer.Count, 4);
        Test.Int(list.IdxBuffer.Count, 6);
        Test.Bool(list.VtxBuffer[2].Pos == new Vector2(20, 30));
        list.AddRectFilled(new Vector2(0), new Vector2(10), GuiColor.Transparent);
        Test.Int(list.VtxBuffer.Count, 4);
        list.AddLine(new Vector2(0), new Vector2(10, 0), GuiColor.White);
        Test.Int(list.VtxBuffer.Count, 8);
        list.AddTriangleFilled(new Vector2(0), new Vector2(10, 0), new Vector2(0, 10), GuiColor.White);
        Test.Int(list.IdxBuffer.Count, 6 + 6 + 3);
        var vertices = list.VtxBuffer.Count;
        list.AddCircleFilled(new Vector2(50), 10, GuiColor.White, 12);
        Test.Int(list.VtxBuffer.Count - vertices, 12);
        list.Flags = GuiDrawListFlags.AntiAliasedFill | GuiDrawListFlags.AntiAliasedLines;
        vertices = list.VtxBuffer.Count;
        list.AddRectFilled(new Vector2(0), new Vector2(10), GuiColor.White, 3);
        Test.Bool(list.VtxBuffer.Count - vertices > 8);
        Test.Int((list.VtxBuffer.Count - vertices) % 2, 0);
        vertices = list.VtxBuffer.Count;
        list.AddPolyline([new Vector2(0), new Vector2(10, 0), new Vector2(10)], GuiColor.White, GuiDrawFlags.None, 1);
        Test.Int(list.VtxBuffer.Count - vertices, 9);
        list.AddPolyline([new Vector2(0), new Vector2(10, 0), new Vector2(10)], GuiColor.White, GuiDrawFlags.Closed, 4);
        Test.Int(list.CmdBuffer.Count, 1);
        var indices = list.IdxBuffer.AsSpan();
        foreach (var index in indices)
            Test.Bool(index < list.VtxBuffer.Count);
        Test.Int((long)list.CmdBuffer[0].ElemCount, list.IdxBuffer.Count);
    }

    internal static void ClipRects()
    {
        using var list = new GuiDrawList(s_shared);
        list.AddRectFilled(new Vector2(0), new Vector2(10), GuiColor.White);
        list.PushClipRect(new Vector2(5), new Vector2(100));
        list.AddRectFilled(new Vector2(0), new Vector2(10), GuiColor.White);
        list.PushClipRect(new Vector2(0), new Vector2(50), true);
        Test.Bool(list.GetClipRectMin() == new Vector2(5) && list.GetClipRectMax() == new Vector2(50));
        list.AddRectFilled(new Vector2(0), new Vector2(10), GuiColor.White);
        list.PopClipRect();
        list.PopClipRect();
        list.AddRectFilled(new Vector2(0), new Vector2(10), GuiColor.White);
        list.PushTextureId(new GuiTextureId(5));
        list.PopTextureId();
        list.FinishFrame();
        Test.Int(list.CmdBuffer.Count, 4);
        Test.Bool(list.CmdBuffer[1].ClipRect == new Vector4(5, 5, 100, 100));
        Test.Bool(list.CmdBuffer[2].ClipRect == new Vector4(5, 5, 50, 50));
        Test.Bool(list.CmdBuffer[3].ClipRect == s_shared.ClipRectFullscreen);
        Test.Int(list.CmdBuffer[2].IdxOffset, 12);
        list.ResetForNewFrame();
        list.PushClipRect(new Vector2(1), new Vector2(2));
        list.PopClipRect();
        list.AddRectFilled(new Vector2(0), new Vector2(10), GuiColor.White);
        list.FinishFrame();
        Test.Int(list.CmdBuffer.Count, 1);
        list.AddImage(new GuiTextureId(7), new Vector2(0), new Vector2(10));
        Test.Bool(list.CmdBuffer[list.CmdBuffer.Count - 2].TextureId == new GuiTextureId(7) && !list.CmdBuffer.Last().TextureId.IsValid);
    }

    internal static void Text()
    {
        using var atlas = new GuiFontAtlas();
        var font = atlas.AddFontDefault();
        atlas.Build();
        Test.Bool(atlas.IsBuilt && atlas.TexWidth > 0 && atlas.TexPixelsRGBA32.Length == atlas.TexWidth * atlas.TexHeight * 4);
        Test.Int(atlas.TexPixelsRGBA32[3], 255);
        var white = atlas.TexUvWhitePixel;
        Test.Bool(white.X > 0 && white.X < 0.1f);
        var shared = new GuiDrawListSharedData { Font = font, FontSize = font.FontSize, ClipRectFullscreen = new Vector4(0, 0, 800, 600) };
        using var list = new GuiDrawList(shared);
        list.AddText(new Vector2(10.6f, 20.2f), GuiColor.White, "Hi there");
        Test.Int(list.VtxBuffer.Count, 7 * 4);
        var glyph = font.FindGlyph('H');
        Test.Bool(list.VtxBuffer[0].Pos == new Vector2(10 + glyph.X0, 20 + glyph.Y0));
        Test.Bool(glyph.Visible && glyph.U1 > glyph.U0 && glyph.AdvanceX > 0);
        Test.Bool(font.FindGlyph('一').Codepoint == font.FindGlyph((char)127).Codepoint);
        var vertices = list.VtxBuffer.Count;
        list.AddText(font, font.FontSize, new Vector2(0, 700), GuiColor.White, "clipped");
        Test.Int(list.VtxBuffer.Count, vertices);
        list.AddText(font, font.FontSize, new Vector2(0), GuiColor.White, "abc", 0, new Vector4(0, 0, 12, 100));
        Test.Int(list.VtxBuffer.Count - vertices, 2 * 4);
        Test.Float(list.VtxBuffer[list.VtxBuffer.Count - 3].Pos.X, 12, 0);
        var doubled = new Vector2((font.FindGlyph('a').AdvanceX + font.FindGlyph('b').AdvanceX) * 2, font.FontSize * 2);
        Test.Bool(font.CalcTextSizeA(font.FontSize * 2, float.MaxValue, 0, "ab", out var measured) == doubled && measured == 2);
    }

    internal static void DrawData() => UITestContext.Run(static ui =>
    {
        ui.Build = () =>
        {
            Gui.GetBackgroundDrawList().AddRectFilled(new Vector2(0), new Vector2(10), GuiColor.White);
            Gui.GetForegroundDrawList().AddRectFilled(new Vector2(0), new Vector2(10), GuiColor.White);
            WidgetTest.BeginTestWindow("Data");
            Gui.Text("Text");
            Gui.End();
        };
        ui.Frames(2);
        var data = Gui.GetDrawData();
        Test.Bool(data.Valid);
        Test.Int(data.CmdListsCount, 3);
        Test.String(data.CmdLists[0].OwnerName, "##Background");
        Test.String(data.CmdLists[1].OwnerName, "Data");
        Test.String(data.CmdLists[2].OwnerName, "##Foreground");
        var vertices = 0;
        foreach (var list in data.CmdLists)
            vertices += list.VtxBuffer.Count;
        Test.Int(data.TotalVtxCount, vertices);
        Test.Bool(data.DisplaySize == new Vector2(UITestContext.Width, UITestContext.Height));
        var window = data.CmdLists[1];
        Test.Bool(window.CmdBuffer[0].TextureId == ui.Context.FontAtlas.TextureId);
        foreach (var command in window.CmdBuffer)
            Test.Bool(command.ClipRect.X >= 100 && command.ClipRect.Z <= 420);
    });
}
