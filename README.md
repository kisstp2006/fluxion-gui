# Fluxion GUI

An immediate mode UI with an API like Dear ImGui's, for the Fluxion editor, the engine's debug windows and tools built into games. Part of [Fluxion](https://github.com/kisstp2006/fluxion-engine), in C# for .NET 10 with no native code under it: windows, layout and widgets are declared every frame by calling functions, and come out as vertex, index and command lists that any renderer draws. It needs no JIT: it is tested compiled ahead of time with NativeAOT, with no trimming or AOT warnings, and a frame of the demo window allocates nothing.

```csharp
using System.Numerics;
using Fluxion.Gui;

var context = Gui.CreateContext();           // with Lato built in as its font
var io = Gui.GetIO();

while (running)
{
    io.DisplaySize = new Vector2(width, height);
    io.DeltaTime = delta;
    io.AddMousePosEvent(mouseX, mouseY);     // and the buttons, wheel, keys and characters of the frame

    Gui.NewFrame();
    if (Gui.Begin("Scene", ref sceneOpen))
    {
        Gui.Text($"{world.Count} entities");             // formatted into the context, no string made
        if (Gui.Button("Save"))
            Save();
        Gui.SameLine();
        Gui.Checkbox("VSync", ref vsync);
        Gui.DragFloat3("Position", ref position);        // a Vector3
        Gui.SliderFloat("Volume##music", ref volume, 0, 1);
        Gui.ColorEdit4("Tint", ref tint);                // a Vector4, sRGB from 0 to 1
    }
    Gui.End();
    Gui.Render();
    renderer.Render(Gui.GetDrawData(), new GuiRhiTarget(Surface: surface, Clear: background));
}
```

## Backends

- **`Fluxion.Gui.Rhi`** draws the draw data over [Fluxion RHI](https://github.com/kisstp2006/fluxion-rhi): one vertex and one index buffer a frame, a scissor and a texture per command, the font atlas uploaded when it changes, all of it recorded into one command list and submitted in one call. `GuiRhiRenderer.TextureId(texture)` names a texture of the application for `Gui.Image`.
- **`Fluxion.Gui.Platform`** feeds a context from a window of [Fluxion Platform](https://github.com/kisstp2006/fluxion-platform): keys, characters, the mouse and the gamepad into `GuiIO`, and the cursor the UI asks for, the clipboard and where text is typed for the input method out to the window.

```csharp
using var platform = Context.Create();
var window = platform.CreateWindow(new WindowOptions { Title = "Tools" });
using var device = Device.Open(Backend.D3D11);
var surface = device.CreateSurface(new SurfaceDesc { NativeWindow = (nint)window.NativeHandle, Width = width, Height = height });
using var context = Gui.CreateContext();
using var backend = new GuiPlatformBackend(platform, window);
using var renderer = new GuiRhiRenderer(device);
// each frame: platform.Pump(), backend.ProcessEvent(e) for each event, backend.NewFrame(), then the UI as above
```

`Tools/Demo/Fluxion.Gui.Demo` is all of it together, and the demo window in a window of its own: `zig build demo`.

## What there is

- **Windows:** moved, resized at their edges and corners, collapsed, scrolled and fitted to what they hold, with title and menu bars; child windows, popups, modals, context menus and tooltips.
- **Layout:** a cursor that items move along, `SameLine`, groups, indents, item widths, wrapped text and separators.
- **Widgets:** text, buttons, check boxes, radio buttons, combo boxes, list boxes, selectables, trees and collapsing headers, `Drag`, `Slider` and `Input` for numbers and vectors, text input with undo and callbacks, color edits and pickers, plots, progress bars, images, menus and the main menu bar.
- **Tables:** resized, reordered and hidden columns, sorting, frozen rows and columns, scrolling, row backgrounds and borders; and `GuiListClipper`, which runs only the rows that show.
- **Docking:** windows docked into each other's tabs and splits, a dock space over the display, and `DockBuilder` for laying them out from code.
- **Settings:** where windows were, the dock layout and the tables' columns, saved to an ini file or to memory and read back.
- **Drawing:** draw lists of anti-aliased lines, rectangles (rounded and filled), circles, triangles, Bézier curves, text and images, with clip rectangles and textures; one per window, and one behind and one in front of everything.
- **Fonts:** a TrueType reader and an anti-aliased rasterizer in C#, packing fonts into one atlas with a white pixel for solid shapes.
- **Customization:** every size and color in `GuiStyle`, pushed and popped for a part of a frame, dark and light schemes; and the functions the widgets are built from (`ItemSize`, `ItemAdd`, `ButtonBehavior`, `GetID`, the draw lists) are public, so a widget of your own is a few lines.
- **The demo window:** every widget, layout, tables, plots and the dock space, in `GuiDemo.ShowDemoWindow`.

Colors are a `Vector4` of red, green, blue and alpha from 0 to 1 in sRGB, as Dear ImGui's are, packed into four bytes for the vertices. Labels follow Dear ImGui's rules: what follows `##` is only part of the id, and what follows `###` is the id.

## What is coming

Tab bars, drag and drop, keyboard and gamepad navigation, several fonts, the tools window (metrics, the id stack, a style editor) and windows that leave the main one for their own.

## Tests and bench

```sh
zig build test          # on .NET 10
zig build test-aot      # compiled ahead of time with NativeAOT
zig build bench         # frames of the UI, ahead of time [-- --out gui.json]
```

Zig fetches Fluxion RHI, Fluxion Shader and Fluxion Platform, builds their shared libraries and hands them to dotnet. The tests drive contexts with a fixed time step and the mouse and keyboard input they make up, and check where things are and what they do: ids and layout, every widget, windows, popups and menus, tables and the list clipper, text input, settings, docking and the draw lists. The platform backend is fed made up events; the renderer draws on a device that draws nothing and on Direct3D 11's software rasterizer, read back to the pixel. The demo window is run for hundreds of frames, which must allocate nothing.

## License

BSD-2-Clause, see [LICENSE](LICENSE). The design follows Dear ImGui's, and its MIT license is in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) with the font's.
