// SPDX-License-Identifier: BSD-2-Clause
// Runs the UI's tests without a renderer: frames with a fixed time step and input made up by the tests. Arguments are filters: a test runs
// when its "group/name" holds one of them, or every test when there are none.
using System.Diagnostics;

namespace Fluxion.Gui.Tests;

internal static class Program
{
    private static readonly (string Group, string Name, Action Run)[] Tests =
    [
        ("Widgets", "ColorPicker", ColorPickerTest.ColorPicker),
        ("Widgets", "ColorPickerWheel", ColorPickerTest.ColorPickerWheel),
        ("Widgets", "ColorEditPopup", ColorPickerTest.ColorEditPopup),
        ("Docking", "Tabs", DockingTest.Tabs),
        ("Docking", "TabOrderAndClose", DockingTest.TabOrderAndClose),
        ("Docking", "SplitAndSeparator", DockingTest.SplitAndSeparator),
        ("Docking", "DockSpace", DockingTest.DockSpace),
        ("Docking", "Builder", DockingTest.Builder),
        ("Docking", "FocusAndZOrder", DockingTest.FocusAndZOrder),
        ("DrawList", "Primitives", DrawListTest.Primitives),
        ("DrawList", "ClipRects", DrawListTest.ClipRects),
        ("DrawList", "Text", DrawListTest.Text),
        ("DrawList", "DrawData", DrawListTest.DrawData),
        ("DrawList", "Extras", DrawListTest.Extras),
        ("DrawList", "Channels", DrawListTest.Channels),
        ("Widgets", "SeparatorTextAndLinks", WidgetExtraTest.SeparatorTextAndLinks),
        ("Widgets", "ItemTooltip", WidgetExtraTest.ItemTooltip),
        ("Widgets", "AllowOverlap", WidgetExtraTest.AllowOverlap),
        ("Widgets", "TreeLines", WidgetExtraTest.TreeLines),
        ("Core", "IdStack", IdAndLayoutTest.IdStack),
        ("Core", "Layout", IdAndLayoutTest.Layout),
        ("Core", "TextLayout", IdAndLayoutTest.TextLayout),
        ("Core", "Format", IdAndLayoutTest.Format),
        ("Settings", "RoundTrip", IniSettingsTest.RoundTrip),
        ("Settings", "Disk", IniSettingsTest.Disk),
        ("Widgets", "PlotLines", PlotTest.PlotLines),
        ("Widgets", "PlotHistogram", PlotTest.PlotHistogram),
        ("Widgets", "PlotGetterAndOffset", PlotTest.PlotGetterAndOffset),
        ("Popups", "Popup", PopupMenuTest.Popup),
        ("Popups", "Modal", PopupMenuTest.Modal),
        ("Popups", "ContextMenu", PopupMenuTest.ContextMenu),
        ("Popups", "Menus", PopupMenuTest.Menus),
        ("Popups", "Tooltip", PopupMenuTest.Tooltip),
        ("Widgets", "SafeArea", SafeAreaTest.SafeArea),
        ("Tables", "Resize", TableFeatureTest.Resize),
        ("Tables", "Sort", TableFeatureTest.Sort),
        ("Tables", "ReorderAndHide", TableFeatureTest.ReorderAndHide),
        ("Tables", "ScrollFreeze", TableFeatureTest.ScrollFreeze),
        ("Tables", "TreeIndent", TableFeatureTest.TreeIndent),
        ("Tables", "NoAllocations", TableFeatureTest.NoAllocations),
        ("Widgets", "InputText", TextInputTest.InputText),
        ("Widgets", "InputTextClipboard", TextInputTest.InputTextClipboard),
        ("Widgets", "InputTextFlags", TextInputTest.InputTextFlags),
        ("Widgets", "InputScalar", TextInputTest.InputScalar),
        ("Widgets", "InputTextUndoRedo", TextInputTest.UndoRedo),
        ("Widgets", "InputTextPreedit", TextInputTest.Preedit),
        ("Widgets", "Button", WidgetTest.Button),
        ("Widgets", "Checkbox", WidgetTest.Checkbox),
        ("Widgets", "Slider", WidgetTest.Slider),
        ("Widgets", "Drag", WidgetTest.Drag),
        ("Widgets", "Combo", WidgetTest.Combo),
        ("Widgets", "TreeNode", WidgetTest.TreeNode),
        ("Core", "WindowMove", WindowTest.WindowMove),
        ("Core", "WindowNoMove", WindowTest.WindowNoMove),
        ("Core", "WindowResize", WindowTest.WindowResize),
        ("Core", "WindowCollapse", WindowTest.WindowCollapse),
        ("Core", "WindowFocusOrder", WindowTest.WindowFocusOrder),
        ("Core", "WindowScroll", WindowTest.WindowScroll),
        ("Core", "ChildWindow", WindowTest.ChildWindow),
        ("Core", "Table", DemoTest.Table),
        ("Core", "DemoNoAllocations", DemoTest.DemoNoAllocations),
        ("Core", "DemoAllSectionsNoAllocations", DemoTest.DemoAllSectionsNoAllocations),
        ("Widgets", "ClipperWindow", ClipperTest.Window),
        ("Widgets", "ClipperTable", ClipperTest.Table),
        ("Render", "Shader", RenderTest.Shader),
        ("Render", "NothingDrawn", RenderTest.NothingDrawn),
        ("Render", "FontUpload", RenderTest.FontUpload),
        ("Render", "Pictures", RenderTest.Pictures),
        ("Platform", "Events", PlatformTest.Events),
        ("Platform", "KeyMap", PlatformTest.KeyMap),
        ("TabBar", "Select", TabBarTest.Select),
        ("TabBar", "Close", TabBarTest.Close),
        ("TabBar", "Reorder", TabBarTest.Reorder),
        ("TabBar", "Fitting", TabBarTest.Fitting),
        ("DragDrop", "Deliver", DragDropTest.Deliver),
        ("DragDrop", "HoldToOpen", DragDropTest.HoldToOpen),
        ("Navigation", "Arrows", NavTest.Arrows),
        ("Navigation", "Tabbing", NavTest.Tabbing),
        ("Navigation", "Tweak", NavTest.Tweak),
        ("Navigation", "Menus", NavTest.Menus),
        ("Navigation", "ComboAndChild", NavTest.ComboAndChild),
        ("Navigation", "TreeAndPages", NavTest.TreeAndPages),
        ("Navigation", "Windowing", NavTest.Windowing),
        ("Navigation", "FocusApiAndGamepad", NavTest.FocusApiAndGamepad),
        ("Shortcut", "Routing", ShortcutTest.Routing),
        ("Shortcut", "TextField", ShortcutTest.TextField),
        ("Shortcut", "ItemShortcut", ShortcutTest.ItemShortcut),
        ("Shortcut", "RepeatAndNames", ShortcutTest.RepeatAndNames),
        ("MultiSelect", "Mouse", MultiSelectTest.Mouse),
        ("MultiSelect", "Keyboard", MultiSelectTest.Keyboard),
        ("MultiSelect", "BoxSelect", MultiSelectTest.BoxSelect),
        ("MultiSelect", "ClipperAndRange", MultiSelectTest.ClipperAndRange),
        ("MultiSelect", "TreeAndExternal", MultiSelectTest.TreeAndExternal),
        ("Tools", "Metrics", ToolsTest.Metrics),
        ("Tools", "IdStackTool", ToolsTest.IdStackTool),
        ("Tools", "StyleJson", ToolsTest.StyleJson),
        ("Tools", "StyleEditor", ToolsTest.StyleEditor),
        ("Tools", "DpiScale", ToolsTest.DpiScale),
        ("Fonts", "PushPop", FontTest.PushPop),
        ("Fonts", "MergeAndOnDemand", FontTest.MergeAndOnDemand),
        ("Fonts", "AtlasWidth", FontTest.AtlasWidth),
        ("Widgets", "ScalarTypes", ScalarTest.Types),
        ("Widgets", "TypeIntoDragAndSlider", ScalarTest.TypeIntoDragAndSlider),
        ("Widgets", "RangesAndVertical", ScalarTest.RangesAndVertical),
    ];

    private static int Main(string[] filters)
    {
        var ran = 0;
        var failedTests = 0;
        var clock = Stopwatch.StartNew();
        foreach (var (group, name, run) in Tests)
        {
            var fullName = $"{group}/{name}";
            if (filters.Length != 0 && !filters.Any(filter => fullName.Contains(filter, StringComparison.OrdinalIgnoreCase)))
                continue;
            ran++;
            var failuresBefore = Test.Failures;
            try
            {
                run();
            }
            catch (Exception exception)
            {
                Test.Fail($"{fullName} threw {exception}");
            }
            if (Test.Failures != failuresBefore)
            {
                failedTests++;
                Console.WriteLine($"FAIL {fullName}");
            }
        }
        Console.WriteLine($"{ran - failedTests} of {ran} tests passed, {Test.Checks} checks, {Test.Failures} failed, in {clock.Elapsed.TotalSeconds:F2} s");
        return failedTests == 0 && ran != 0 ? 0 : 1;
    }
}
