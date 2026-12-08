// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class IniSettingsTest
{
    private static readonly Vector2 s_size = new(220, 140);
    internal static void RoundTrip()
    {
        var first = new LayoutProbe();
        string ini;
        Vector2 freePos, freeSize;
        using (var ui = new UITestContext())
        {
            ui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable;
            ui.Build = () => BuildLayout(first);
            ui.Frames(2);
            var alphaCenter = new Vector2(40, 40) + (s_size * 0.5f);
            ui.Drag(new Vector2(460, 58), alphaCenter);
            ui.Drag(new Vector2(360, 308), alphaCenter + new Vector2(Gui.GetFontSize() * 2.5f, 0));
            ui.Drag(new Vector2(80, 380), new Vector2(300, 330));
            var gripCorner = first.Free.Pos + first.Free.Size - new Vector2(3);
            ui.Drag(gripCorner, gripCorner + new Vector2(40, 20));
            ui.DoubleClick(first.Collapsing.Pos + new Vector2(40, 8));
            var border = new Vector2(first.ColumnRight, first.TableTop + 4);
            ui.Drag(border, border + new Vector2(25, 0));
            ui.Frames(2);
            Test.Bool(first.Alpha.Docked && first.Beta.Docked && first.Docked.Docked && first.Collapsed && !first.Free.Docked);
            Test.Bool(first.Free.Pos == new Vector2(260, 250) && first.Free.Size == s_size + new Vector2(40, 20));
            Test.Bool(ui.IO.WantSaveIniSettings == false);
            ini = Gui.SaveIniSettingsToMemory();
            (freePos, freeSize) = (first.Free.Pos, first.Free.Size);
            ui.IO.IniSavingRate = 0.1f;
            ui.Drag(first.Free.Pos + new Vector2(40, 8), first.Free.Pos + new Vector2(60, 8));
            ui.Frames(10);
            Test.Bool(ui.IO.WantSaveIniSettings);
        }

        Test.Bool(ini.Contains("[Window][Alpha]", StringComparison.Ordinal) && ini.Contains("[Docking][Data]", StringComparison.Ordinal) && ini.Contains("[Table]", StringComparison.Ordinal));
        Test.Bool(!ini.Contains("##DockNode", StringComparison.Ordinal));
        var second = new LayoutProbe();
        using (var ui = new UITestContext())
        {
            ui.IO.ConfigFlags |= GuiConfigFlags.DockingEnable;
            Gui.LoadIniSettingsFromMemory(ini);
            ui.Build = () => BuildLayout(second);
            ui.Frames(3);
            Test.Bool(second.Alpha.Docked && second.Beta.Docked && second.Alpha.DockId == second.Beta.DockId);
            Test.Bool(second.Beta.Visible == first.Beta.Visible && second.Alpha.Visible == first.Alpha.Visible);
            Test.Bool(second.Alpha.Pos == first.Alpha.Pos && second.Alpha.Size == first.Alpha.Size);
            Test.Bool(second.Free.Pos == freePos && second.Free.Size == freeSize);
            Test.Bool(second.Collapsed);
            Test.Float(second.ColumnRight, first.ColumnRight, 0);
            Test.Bool(second.Docked.Pos == first.Docked.Pos && second.Docked.Size == first.Docked.Size);
            Test.String(Gui.SaveIniSettingsToMemory(), ini);
        }
    }

    internal static void Disk()
    {
        var folder = Path.Combine(Path.GetTempPath(), "FluxionGuiTestIni");
        var path = Path.Combine(folder, "Layout.ini");
        var file = path;
        Directory.CreateDirectory(folder);
        File.Delete(path);
        var pos = new Vector2(123, 77);
        using (var ui = new UITestContext())
        {
            ui.IO.IniFilename = file;
            ui.Build = () =>
            {
                Gui.SetNextWindowPos(new Vector2(10, 10), GuiCond.FirstUseEver);
                Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
                Gui.Begin("Saved");
                Gui.End();
            };
            ui.Frames(2);
            ui.Drag(new Vector2(40, 18), new Vector2(40, 18) + pos - new Vector2(10, 10));
        }

        Test.Bool(File.Exists(path));
        using (var ui = new UITestContext())
        {
            var loaded = Vector2.Zero;
            ui.IO.IniFilename = file;
            ui.Build = () =>
            {
                Gui.SetNextWindowPos(new Vector2(10, 10), GuiCond.FirstUseEver);
                Gui.Begin("Saved");
                loaded = Gui.GetWindowPos();
                Gui.End();
            };
            ui.Frames(2);
            Test.Bool(loaded == pos);
            ui.IO.IniFilename = null;
        }

        File.Delete(path);
    }

    private static void BuildLayout(LayoutProbe probe)
    {
        Probe(ref probe.Alpha, "Alpha", new Vector2(40, 40));
        Probe(ref probe.Beta, "Beta", new Vector2(400, 50));
        Probe(ref probe.Free, "Free", new Vector2(40, 300));
        Probe(ref probe.Docked, "Docked", new Vector2(300, 300));
        Gui.SetNextWindowPos(new Vector2(520, 300), GuiCond.FirstUseEver);
        Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
        Gui.Begin("Collapsing");
        (probe.Collapsing.Pos, probe.Collapsed) = (Gui.GetWindowPos(), Gui.IsWindowCollapsed());
        Gui.End();
        Gui.SetNextWindowPos(new Vector2(520, 470), GuiCond.FirstUseEver);
        Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
        if (Gui.Begin("Table"))
        {
            if (Gui.BeginTable("columns", 2, GuiTableFlags.Resizable | GuiTableFlags.Borders))
            {
                Gui.TableSetupColumn("Name", GuiTableColumnFlags.WidthFixed, 60);
                Gui.TableSetupColumn("Value");
                Gui.TableNextColumn();
                probe.TableTop = Gui.GetCursorScreenPos().Y;
                Gui.Text("a");
                Gui.TableNextColumn();
                probe.ColumnRight = Gui.GetCursorScreenPos().X - Gui.GetStyle().CellPadding.X;
                Gui.Text("b");
                Gui.EndTable();
            }
        }

        Gui.End();
    }

    private static void Probe(ref WindowProbe probe, string name, Vector2 pos)
    {
        Gui.SetNextWindowPos(pos, GuiCond.FirstUseEver);
        Gui.SetNextWindowSize(s_size, GuiCond.FirstUseEver);
        probe.Visible = Gui.Begin(name);
        (probe.Pos, probe.Size, probe.Docked, probe.DockId) = (Gui.GetWindowPos(), Gui.GetWindowSize(), Gui.IsWindowDocked(), Gui.GetWindowDockID());
        Gui.End();
    }

    private struct WindowProbe
    {
        public bool Visible;
        public bool Docked;
        public uint DockId;
        public Vector2 Pos;
        public Vector2 Size;
    }

    private sealed class LayoutProbe
    {
        public WindowProbe Alpha;
        public WindowProbe Beta;
        public WindowProbe Free;
        public WindowProbe Collapsing;
        public WindowProbe Docked;
        public bool Collapsed;
        public float TableTop;
        public float ColumnRight;
    }
}
