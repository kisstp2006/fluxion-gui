// SPDX-License-Identifier: BSD-2-Clause
// The renderer over Fluxion RHI: on a device that draws nothing, then on Direct3D 11's software rasterizer where there is one, read back to
// the pixel.
using Fluxion.Rhi;

namespace Fluxion.Gui.Tests;

internal static class RenderTest
{
    private const uint Side = 64;
    private const int BytesPerPixel = 4;
    private const int Lit = 240;
    private const int Dark = 16;
    private const int Half = 128;
    private static readonly Color4 s_black = new(0, 0, 0, 1);

    internal static void Shader()
    {
        var module = GuiRhiRenderer.Compile(Fluxion.Rhi.Backend.D3D11);
        string[] names = ["place", "texel", "tint"];
        for (var index = 0; index < names.Length; ++index)
            Test.Bool(module.Attributes[index].Name == names[index] && module.Attributes[index].Location == index);
        var frame = module.Blocks.Single(block => block.Name == "Frame");
        Test.Int(frame.Size, sizeof(float) * 4);
        Test.Int(module.Textures.Length, 1);
    }

    internal static void NothingDrawn()
    {
        using var device = Device.Open(Fluxion.Rhi.Backend.None);
        using var renderer = new GuiRhiRenderer(device);
        using var ui = new UITestContext();
        ui.Frame();
        var target = TargetOf(device);
        renderer.Render(Gui.GetDrawData(), new GuiRhiTarget(target));
        Test.Int(renderer.Stats.DrawCalls, 0);
        Test.Bool(!renderer.FontTexture.IsNone && ui.Context.FontAtlas.TextureId == GuiRhiRenderer.TextureId(renderer.FontTexture));
        var empty = new GuiDrawData();
        renderer.Render(empty, new GuiRhiTarget(target, Clear: s_black));
        Test.Int(renderer.Stats.DrawCalls, 0);
        device.Destroy(target);
    }

    internal static void FontUpload()
    {
        using var device = Device.Open(Fluxion.Rhi.Backend.None);
        using var renderer = new GuiRhiRenderer(device);
        using var atlas = new GuiFontAtlas();
        atlas.AddFontDefault();
        renderer.UpdateFontTexture(atlas);
        var first = renderer.FontTexture;
        renderer.UpdateFontTexture(atlas);
        Test.Bool(renderer.FontTexture == first);
        atlas.Build();
        renderer.UpdateFontTexture(atlas);
        Test.Bool(renderer.FontTexture == first);
        atlas.AddFontDefault(GuiFontAtlas.DefaultFontSize * 3);
        renderer.UpdateFontTexture(atlas);
        Test.Bool(renderer.FontTexture != first && atlas.TextureId == GuiRhiRenderer.TextureId(renderer.FontTexture));
        Test.Int(device.InfoOf(renderer.FontTexture).Height, atlas.TexHeight);
    }

    internal static void Pictures()
    {
        Device device;
        try
        {
            device = Device.Open(new DeviceDesc { Backend = Fluxion.Rhi.Backend.D3D11, Software = true });
        }
        catch (RhiException)
        {
            Test.Duration("no Direct3D 11: the pictures are not drawn");
            return;
        }

        using (device)
        {
            using var renderer = new GuiRhiRenderer(device);
            var target = TargetOf(device);
            var pixels = new byte[Side * Side * BytesPerPixel];
            var image = device.CreateTexture(new TextureDesc { Width = 1, Height = 1, Format = Format.Rgba8Unorm, Usage = Usage.Sampled }, [0, byte.MaxValue, 0, byte.MaxValue]);
            using var ui = new UITestContext();
            ui.IO.DisplaySize = new Vector2(Side);

            Draw(draw =>
            {
                draw.AddRectFilled(new Vector2(8, 8), new Vector2(24, 24), GuiColor.Pack(byte.MaxValue, 0, 0));
                draw.PushClipRect(new Vector2(40, 0), new Vector2(Side, Side));
                draw.AddRectFilled(new Vector2(32, 32), new Vector2(56, 56), GuiColor.Pack(0, 0, byte.MaxValue));
                draw.PopClipRect();
            });
            Test.Bool(Red(10, 10) > Lit && Red(23, 23) > Lit && Red(25, 10) < Dark && Red(10, 25) < Dark);
            Test.Bool(Blue(45, 45) > Lit && Blue(36, 45) < Dark && Blue(55, 55) > Lit && Blue(57, 45) < Dark);

            Draw(draw => draw.AddImage(GuiRhiRenderer.TextureId(image), new Vector2(0, 0), new Vector2(16, 16)));
            Test.Bool(Green(8, 8) > Lit && Red(8, 8) < Dark && Green(20, 8) < Dark);
            Test.Int(renderer.Stats.DrawCalls, 1);

            Draw(draw => draw.AddText(new Vector2(4, 4), GuiColor.White, "|||"));
            var lit = 0;
            for (var row = 0; row < Side; ++row)
            {
                for (var column = 0; column < Side; ++column)
                    lit += Red(column, row) > Half ? 1 : 0;
            }

            Test.Bool(lit > 10 && lit < 200, $"{lit} pixels of text");

            ui.IO.DisplayFramebufferScale = new Vector2(2);
            ui.IO.DisplaySize = new Vector2(Side / 2);
            Draw(draw =>
            {
                draw.PushClipRect(new Vector2(0, 0), new Vector2(8, 8));
                draw.AddRectFilled(new Vector2(0, 0), new Vector2(16, 16), GuiColor.Pack(byte.MaxValue, 0, 0));
                draw.PopClipRect();
            });
            Test.Bool(Red(15, 15) > Lit && Red(17, 15) < Dark && Red(15, 17) < Dark);
            device.Destroy(image);
            device.Destroy(target);

            void Draw(Action<GuiDrawList> build)
            {
                Gui.NewFrame();
                var list = Gui.GetForegroundDrawList();
                list.PushClipRectFullScreen();
                build(list);
                list.PopClipRect();
                Gui.Render();
                renderer.Render(Gui.GetDrawData(), new GuiRhiTarget(target, Clear: s_black));
                device.ReadTexture(target, pixels);
            }

            int Red(int column, int row) => pixels[(((row * (int)Side) + column) * BytesPerPixel) + 0];
            int Green(int column, int row) => pixels[(((row * (int)Side) + column) * BytesPerPixel) + 1];
            int Blue(int column, int row) => pixels[(((row * (int)Side) + column) * BytesPerPixel) + 2];
        }
    }

    private static Texture TargetOf(Device device)
        => device.CreateTexture(new TextureDesc { Width = Side, Height = Side, Format = Format.Rgba8Unorm, Usage = Usage.Sampled | Usage.RenderTarget });
}
