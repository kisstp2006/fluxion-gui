// SPDX-License-Identifier: BSD-2-Clause
// Times frames of the UI: the demo window, the demo with every section open and a dock space, and a dense editor-like panel of a thousand
// widgets beside a table of ten thousand rows that a clipper cuts; each built and ended, then turned into draw data, then drawn through the
// renderer on a device that draws nothing, which measures what the renderer does on the CPU. Prints the median and the mean of each, and with
// --out writes them as JSON.
//
//     zig build bench [-- --out gui.json]
using System.Diagnostics;
using System.Text;
using Fluxion.Gui;
using Fluxion.Rhi;

const int WarmupFrames = 200;
const int MeasuredFrames = 1000;
const float FrameTime = 1f / 60;
const float DisplayWidth = 1600;
const float DisplayHeight = 900;
const int PanelRows = 250;
const int TableRows = 10000;
const int TableColumns = 4;
const double MicrosecondsPerSecond = 1e6;

var outPath = Array.IndexOf(args, "--out") is var outIndex and >= 0 && outIndex + 1 < args.Length ? args[outIndex + 1] : null;
using var device = Device.Open(Fluxion.Rhi.Backend.None);
using var renderer = new GuiRhiRenderer(device);
var target = device.CreateTexture(new TextureDesc { Width = (uint)DisplayWidth, Height = (uint)DisplayHeight, Format = Format.Rgba8Unorm, Usage = Usage.Sampled | Usage.RenderTarget });
var results = new List<(string Name, double Median, double Mean, int Vertices)>();
var demoOpen = true;
var floats = new float[PanelRows];
var checks = new bool[PanelRows];

Measure("demo window", () => GuiDemo.ShowDemoWindow(ref demoOpen), draw: false);
Measure("demo window, drawn", () => GuiDemo.ShowDemoWindow(ref demoOpen), draw: true);
GuiDemo.ExpandAllSections = true;
Measure("demo, every section and a dock space", () =>
{
    Gui.DockSpaceOverViewport(GuiDockNodeFlags.PassthruCentralNode);
    GuiDemo.ShowDemoWindow(ref demoOpen);
}, draw: true);
GuiDemo.ExpandAllSections = false;
Measure("editor panel: 1000 widgets and a 10000-row table", EditorPanel, draw: true);
device.Destroy(target);

foreach (var (name, median, mean, vertices) in results)
    Console.WriteLine($"{name,-52} median {median,8:F1} us   mean {mean,8:F1} us   {vertices,6} vertices");
if (outPath is not null)
{
    var json = new StringBuilder("[\n");
    for (var index = 0; index < results.Count; ++index)
    {
        var (name, median, mean, vertices) = results[index];
        json.Append($"  {{\"name\": \"{name}\", \"median_us\": {median:F2}, \"mean_us\": {mean:F2}, \"vertices\": {vertices}}}");
        json.Append(index + 1 < results.Count ? ",\n" : "\n");
    }

    File.WriteAllText(outPath, json.Append("]\n").ToString());
}

void Measure(string name, Action build, bool draw)
{
    using var context = Gui.CreateContext();
    var io = context.IO;
    io.ConfigFlags |= GuiConfigFlags.DockingEnable;
    io.DisplaySize = new Vector2(DisplayWidth, DisplayHeight);
    io.DeltaTime = FrameTime;
    renderer.UpdateFontTexture(context.FontAtlas);
    var times = new double[MeasuredFrames];
    for (var frame = 0; frame < WarmupFrames + MeasuredFrames; ++frame)
    {
        var start = Stopwatch.GetTimestamp();
        Gui.NewFrame();
        build();
        Gui.Render();
        if (draw)
            renderer.Render(Gui.GetDrawData(), new GuiRhiTarget(target));
        var elapsed = Stopwatch.GetElapsedTime(start).TotalSeconds * MicrosecondsPerSecond;
        if (frame >= WarmupFrames)
            times[frame - WarmupFrames] = elapsed;
    }

    var mean = times.Average();
    Array.Sort(times);
    results.Add((name, times[MeasuredFrames / 2], mean, Gui.GetDrawData().TotalVtxCount));
    Gui.DestroyContext(context);
}

void EditorPanel()
{
    Gui.SetNextWindowPos(new Vector2(10, 10), GuiCond.FirstUseEver);
    Gui.SetNextWindowSize(new Vector2(700, 880), GuiCond.FirstUseEver);
    Gui.Begin("Inspector");
    for (var row = 0; row < PanelRows; ++row)
    {
        Gui.PushID(row);
        Gui.Text($"Component {row}");
        Gui.SameLine();
        Gui.Checkbox("Enabled", ref checks[row]);
        Gui.DragFloat("Value", ref floats[row], 0.1f);
        if (Gui.Button("Reset"))
            floats[row] = 0;
        Gui.PopID();
    }

    Gui.End();
    Gui.SetNextWindowPos(new Vector2(720, 10), GuiCond.FirstUseEver);
    Gui.SetNextWindowSize(new Vector2(860, 880), GuiCond.FirstUseEver);
    Gui.Begin("Entities");
    if (Gui.BeginTable("entities", TableColumns, GuiTableFlags.ScrollY | GuiTableFlags.RowBg | GuiTableFlags.Borders | GuiTableFlags.Resizable))
    {
        Gui.TableSetupScrollFreeze(0, 1);
        Gui.TableSetupColumn("Id");
        Gui.TableSetupColumn("Name");
        Gui.TableSetupColumn("Position");
        Gui.TableSetupColumn("Flags");
        Gui.TableHeadersRow();
        var clipper = new GuiListClipper();
        clipper.Begin(TableRows);
        while (clipper.Step())
        {
            for (var row = clipper.DisplayStart; row < clipper.DisplayEnd; ++row)
            {
                Gui.TableNextRow();
                Gui.TableNextColumn();
                Gui.Text($"{row}");
                Gui.TableNextColumn();
                Gui.Text($"Entity {row}");
                Gui.TableNextColumn();
                Gui.Text($"{row * 0.5f:F1}, {row * 0.25f:F2}, 0");
                Gui.TableNextColumn();
                Gui.Text($"{row & 0xFF:X2}");
            }
        }

        clipper.End();
        Gui.EndTable();
    }

    Gui.End();
}
