# Fluxion GUI

An immediate mode UI with an API like Dear ImGui's, for Fluxion's tools: the engine's debug windows, console and metrics, and tools built into games. The Fluxion editor is not built on it; it uses [Fluxion UI](https://github.com/kisstp2006/fluxion-ui). Part of [Fluxion](https://github.com/kisstp2006/fluxion-engine), in C# for .NET 10 with no native code under it: windows, layout and widgets are declared every frame by calling functions, and come out as vertex, index and command lists that any renderer draws. It needs no JIT: it is tested compiled ahead of time with NativeAOT, with no trimming or AOT warnings, and a frame of the demo window allocates nothing.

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

- **Windows:** moved, resized at their edges and corners, collapsed, scrolled and fitted to what they hold, with title and menu bars; child windows, popups, modals, context menus and tooltips that wait for the mouse to rest.
- **Layout:** a cursor that items move along, `SameLine`, groups, indents, item widths, wrapped text, separators with titles, and items that overlap with the one on top taking the mouse.
- **Widgets:** text and links, buttons, check boxes, radio buttons, combo boxes, list boxes, selectables, trees with lines to their children and collapsing headers, `Drag`, `Slider` and `Input` for every number type and vectors, vertical sliders and range drags, Ctrl+click to type into a drag or slider, text input with undo, redo, callbacks and the input method's composition, color edits and pickers, plots, progress bars, images, menus and the main menu bar.
- **Tab bars:** tabs that close, reorder, shrink or scroll when they do not fit, with a list of them, unsaved marks, leading and trailing tabs and tab buttons.
- **Drag and drop:** typed payloads from any item to any item, previews before delivery, and tree nodes and tabs that open when a payload is held over them.
- **Tables:** resized, reordered and hidden columns, sorting, frozen rows and columns, scrolling, row backgrounds and borders; and `GuiListClipper`, which runs only the rows that show.
- **Docking:** windows docked into each other's tabs and splits, a dock space over the display, and `DockBuilder` for laying them out from code.
- **Navigation:** the keyboard and the gamepad move between items by where they are, Space presses and Enter types, Tab and Shift+Tab go through the fields, Page Up, Page Down, Home and End scroll with the focus, Alt reaches the menu bar, Escape goes back out of popups, menus and child windows, and Ctrl+Tab or the gamepad's left face button switch windows; `SetItemDefaultFocus`, `SetKeyboardFocusHere` and `PushTabStop`.
- **Shortcuts:** `Shortcut(GuiKey.ModCtrl | GuiKey.S)` is routed to the focused window and its parents, to the active item or to any window, with repeat and exact modifiers; a text field keeps the chords it types and reads itself; `SetNextItemShortcut` activates an item with a chord and can show it in a tooltip; `GetKeyChordName` names a chord for menus.
- **Multi-select:** `BeginMultiSelect` and `EndMultiSelect` turn clicks with Ctrl and Shift, Shift with the arrows, Ctrl+A, Escape, a click in the void and box-select into requests on any selection, with `GuiSelectionBasicStorage` and `GuiSelectionExternalStorage` to apply them; selectables and tree nodes take part, also in a list clipper.
- **Settings:** where windows were, the dock layout and the tables' columns, saved to an ini file or to memory and read back.
- **Drawing:** draw lists of anti-aliased lines, rectangles (rounded and filled), circles, ellipses, triangles, convex and concave polygons, Bézier curves, text and images (rounded and four-cornered), with clip rectangles, textures, callbacks into the renderer and channels that draw layers in their order; one per window, and one behind and one in front of everything.
- **Fonts:** a TrueType reader and an anti-aliased rasterizer in C#, packing fonts into one atlas with a white pixel for solid shapes; `PushFont` with any size, icon fonts merged into a font, and glyphs added to the atlas when text first uses them.
- **Customization:** every size and color in `GuiStyle`, pushed and popped for a part of a frame, dark and light schemes, themes saved and loaded as JSON (`ToJson`, `LoadJson`, `SaveJsonFile`, `LoadJsonFile`, with only the values a theme holds taken); and the functions the widgets are built from (`ItemSize`, `ItemAdd`, `ButtonBehavior`, `GetID`, the draw lists) are public, so a widget of your own is a few lines.
- **Displays with more pixels:** `Gui.SetDpiScale(1.5f)` scales the style's sizes and the fonts and rasterizes the atlas at that density, so text stays sharp; the platform backend reports the scale Windows asks for in `GuiIO.DisplayContentScale`, and `ConfigDpiScaleFromDisplay` follows it.
- **Tools:** `ShowMetricsWindow` shows the inside of a context (windows, draw lists down to their triangles, popups, tab bars, tables, dock nodes, fonts, settings, key routing and the hovered, active and navigation state) and outlines what the mouse is on; `ShowIDStackToolWindow` shows what made each level of the id of the item under the mouse and copies its path; `ShowStyleEditor`, `ShowStyleSelector` and `ShowFontSelector` edit the style and its theme while the UI runs.
- **The demo window:** every widget, layout, tabs, drag and drop, fonts, custom drawing, tables, plots, the dock space, navigation, shortcuts, multi-select and the style editor, with the tools in its menu, in `GuiDemo.ShowDemoWindow`.

Colors are a `Vector4` of red, green, blue and alpha from 0 to 1 in sRGB, as Dear ImGui's are, packed into four bytes for the vertices. Labels follow Dear ImGui's rules: what follows `##` is only part of the id, and what follows `###` is the id.

## What is coming

Windows that leave the main one for their own.

## Tests and bench

```sh
zig build test          # on .NET 10
zig build test-aot      # compiled ahead of time with NativeAOT
zig build bench         # frames of the UI, ahead of time [-- --out gui.json]
```

Zig fetches Fluxion RHI, Fluxion Shader and Fluxion Platform, builds their shared libraries and hands them to dotnet. The tests drive contexts with a fixed time step and the mouse and keyboard input they make up, and check where things are and what they do: ids and layout, every widget, windows, popups and menus, tables and the list clipper, text input, settings, docking, keyboard and gamepad navigation, shortcuts, multi-select, the tools, JSON themes, scaling for the display and the draw lists. The platform backend is fed made up events; the renderer draws on a device that draws nothing and on Direct3D 11's software rasterizer, read back to the pixel. The demo window and the metrics window with every node open are run for frames that must allocate nothing.

## License

BSD-2-Clause, see [LICENSE](LICENSE). The design follows Dear ImGui's, and its MIT license is in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) with the font's.
