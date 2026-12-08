// SPDX-License-Identifier: BSD-2-Clause
// The demo window in a window of its own, drawn with Direct3D 11:
//
//     dotnet run --project Tools/Demo/Fluxion.Gui.Demo [-- --frames 120]
//
// which with --frames closes itself after that many frames, for a quick look that it runs;
// or, without a window, a few frames drawn into a texture and saved, for looking at what the renderer draws:
//
//     dotnet run --project Tools/Demo/Fluxion.Gui.Demo -- --capture demo.png [--size 1280x800] [--sections tables,plots] [--software]
using Fluxion.Gui;
using Fluxion.Gui.Demo;
using Fluxion.Platform;
using Fluxion.Rhi;

const string Title = "Fluxion GUI Demo";
const uint DefaultWidth = 1280;
const uint DefaultHeight = 800;
const int CaptureFrames = 4;
const float CaptureFrameTime = 1f / 60;
const int BytesPerPixel = 4;
var clearColor = new Color4(0.12f, 0.13f, 0.15f, 1);

var capturePath = OptionValue(args, "--capture");
var (width, height) = OptionValue(args, "--size") is { } size && size.Split('x') is [var widthText, var heightText]
    ? (uint.Parse(widthText), uint.Parse(heightText))
    : (DefaultWidth, DefaultHeight);
if (OptionValue(args, "--sections") is { } sections)
    GuiDemo.SectionFilter = sections;
var software = args.Contains("--software");
var frameLimit = OptionValue(args, "--frames") is { } frames ? int.Parse(frames) : int.MaxValue;

using var device = Device.Open(new DeviceDesc { Backend = Fluxion.Rhi.Backend.D3D11, Software = software || capturePath is not null });
using var gui = Gui.CreateContext();
gui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable | GuiConfigFlags.NavEnableKeyboard | GuiConfigFlags.NavEnableGamepad;
using var renderer = new GuiRhiRenderer(device);
renderer.UpdateFontTexture(gui.FontAtlas);
var demoOpen = true;

if (capturePath is not null)
{
    Capture(capturePath);
    return;
}

gui.IO.IniFilename = "FluxionGuiDemo.ini";
using var platform = Context.Create();
var window = platform.CreateWindow(new WindowOptions { Title = Title, Width = width, Height = height });
var (framebufferWidth, framebufferHeight) = window.FramebufferSize;
var surface = device.CreateSurface(new SurfaceDesc
{
    NativeWindow = (nint)window.NativeHandle,
    Width = framebufferWidth,
    Height = framebufferHeight,
    PresentMode = PresentMode.Enabled,
});
using (var backend = new GuiPlatformBackend(platform, window, gui))
{
    while (!window.ShouldClose)
    {
        platform.Pump();
        while (platform.Poll(out var platformEvent))
        {
            if (platformEvent.Kind == EventKind.Close && platformEvent.Window == window.Id)
                window.ShouldClose = true;
            else if (platformEvent.Kind == EventKind.FramebufferResize && platformEvent.Window == window.Id)
                device.Resize(surface, platformEvent.Size.Width, platformEvent.Size.Height);
            backend.ProcessEvent(platformEvent);
        }

        if (window.IsIconified)
        {
            platform.PumpWait(-1);
            continue;
        }

        backend.NewFrame();
        Frame();
        renderer.Render(Gui.GetDrawData(), new GuiRhiTarget(Surface: surface, Clear: clearColor));
        device.Present(surface);
        if (--frameLimit <= 0)
            window.ShouldClose = true;
    }
}

device.Destroy(surface);

void Frame()
{
    Gui.NewFrame();
    Gui.DockSpaceOverViewport(GuiDockNodeFlags.PassthruCentralNode);
    GuiDemo.ShowDemoWindow(ref demoOpen);
    if (!demoOpen)
        window.ShouldClose = true;
    Gui.Render();
}

void Capture(string path)
{
    GuiDemo.ExpandAllSections = GuiDemo.SectionFilter.Length == 0;
    gui.IO.DisplaySize = new Vector2(width, height);
    gui.IO.DeltaTime = CaptureFrameTime;
    var target = device.CreateTexture(new TextureDesc { Width = width, Height = height, Format = Format.Rgba8Unorm, Usage = Usage.Sampled | Usage.RenderTarget });
    for (var frame = 0; frame < CaptureFrames; ++frame)
    {
        Gui.NewFrame();
        GuiDemo.ShowDemoWindow(ref demoOpen);
        Gui.Render();
        renderer.Render(Gui.GetDrawData(), new GuiRhiTarget(Texture: target, Clear: clearColor));
    }

    var pixels = new byte[width * height * BytesPerPixel];
    device.ReadTexture(target, pixels);
    device.Destroy(target);
    PngWriter.Write(path, pixels, (int)width, (int)height);
    Console.WriteLine($"{path}: {width}x{height}, {renderer.Stats.DrawCalls} draw calls, {renderer.Stats.Vertices} vertices");
}

static string? OptionValue(string[] arguments, string name)
{
    var index = Array.IndexOf(arguments, name);
    return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
}
