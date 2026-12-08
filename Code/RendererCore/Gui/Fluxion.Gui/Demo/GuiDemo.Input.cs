// SPDX-License-Identifier: BSD-2-Clause
using System.Globalization;

namespace Fluxion.Gui;

public static partial class GuiDemo
{
    private const int SelectionItemCount = 1000;
    private const float SelectionListLines = 8;
    private const GuiKey SaveChord = GuiKey.ModCtrl | GuiKey.S;
    private const GuiKey GlobalChord = GuiKey.ModCtrl | GuiKey.ModShift | GuiKey.G;
    private const GuiKey BoldChord = GuiKey.ModCtrl | GuiKey.B;

    private static readonly string[] s_selectionLabels = CreateSelectionLabels();
    private static readonly GuiSelectionBasicStorage s_selection = new();
    private static int s_multiSelectFlags = (int)(GuiMultiSelectFlags.ClearOnEscape | GuiMultiSelectFlags.ClearOnClickVoid | GuiMultiSelectFlags.BoxSelect1d);
    private static int s_navPresses;
    private static bool s_navCheck;
    private static float s_navSlider = 0.5f;
    private static int s_saves;
    private static int s_globalPresses;
    private static int s_boldPresses;
    private static bool s_tabStop = true;

    private static void ShowNavigation()
    {
        var io = Gui.GetIO();
        var configFlags = (int)io.ConfigFlags;
        var changed = Gui.CheckboxFlags("Keyboard navigation", ref configFlags, (int)GuiConfigFlags.NavEnableKeyboard);
        Gui.SameLine();
        changed |= Gui.CheckboxFlags("Gamepad navigation", ref configFlags, (int)GuiConfigFlags.NavEnableGamepad);
        if (changed)
            io.ConfigFlags = (GuiConfigFlags)configFlags;
        Gui.TextWrapped("Arrows move, Space presses, Enter types into a field, Escape goes back, Tab and Shift+Tab go through the fields, "
            + "Ctrl+Tab switches windows and Alt reaches the menu bar.");
        Gui.Text($"Navigation active: {io.NavActive}, cursor visible: {io.NavVisible}, an item focused: {Gui.IsAnyItemFocused()}");
        if (Gui.Button("Press"))
            ++s_navPresses;
        Gui.SameLine();
        Gui.Text($"{s_navPresses} presses");
        Gui.Checkbox("Check", ref s_navCheck);
        Gui.SliderFloat("Slider", ref s_navSlider, 0, 1);
        Gui.Checkbox("Tab stops at the next button", ref s_tabStop);
        Gui.PushTabStop(s_tabStop);
        Gui.Button("Skipped by Tab when unchecked");
        Gui.PopTabStop();
    }

    private static void ShowShortcuts()
    {
        if (Gui.Shortcut(SaveChord))
            ++s_saves;
        if (Gui.Shortcut(GlobalChord, GuiInputFlags.RouteGlobal))
            ++s_globalPresses;
        Gui.Text($"{Gui.GetKeyChordName(SaveChord)} while this window has the focus: {s_saves}");
        Gui.Text($"{Gui.GetKeyChordName(GlobalChord)} in any window: {s_globalPresses}");
        Gui.SetNextItemShortcut(BoldChord, GuiInputFlags.Tooltip);
        if (Gui.Button("Bold"))
            ++s_boldPresses;
        Gui.SameLine();
        Gui.Text($"pressed {s_boldPresses} times, also with {Gui.GetKeyChordName(BoldChord)}");
    }

    private static void ShowMultiSelect()
    {
        Gui.CheckboxFlags("Clear on Escape", ref s_multiSelectFlags, (int)GuiMultiSelectFlags.ClearOnEscape);
        Gui.SameLine();
        Gui.CheckboxFlags("Clear on click in the void", ref s_multiSelectFlags, (int)GuiMultiSelectFlags.ClearOnClickVoid);
        Gui.CheckboxFlags("Box-select", ref s_multiSelectFlags, (int)GuiMultiSelectFlags.BoxSelect1d);
        Gui.SameLine();
        Gui.CheckboxFlags("Single selection", ref s_multiSelectFlags, (int)GuiMultiSelectFlags.SingleSelect);
        Gui.Text($"{s_selection.Size} of {SelectionItemCount} selected; Ctrl+click, Shift+click, Shift+arrows and Ctrl+A");
        var height = Gui.GetTextLineHeightWithSpacing() * SelectionListLines;
        if (Gui.BeginChild("##SelectionList", new Vector2(0, height), true))
        {
            var io = Gui.BeginMultiSelect((GuiMultiSelectFlags)s_multiSelectFlags, s_selection.Size, SelectionItemCount);
            s_selection.ApplyRequests(io);
            var clipper = default(GuiListClipper);
            clipper.Begin(SelectionItemCount);
            if (io.RangeSrcItem != Gui.SelectionUserDataInvalid)
                clipper.IncludeItemByIndex((int)io.RangeSrcItem);
            while (clipper.Step())
            {
                for (var index = clipper.DisplayStart; index < clipper.DisplayEnd; ++index)
                {
                    Gui.SetNextItemSelectionUserData(index);
                    Gui.Selectable(s_selectionLabels[index], s_selection.Contains((uint)index));
                }
            }

            s_selection.ApplyRequests(Gui.EndMultiSelect());
        }

        Gui.EndChild();
    }

    private static string[] CreateSelectionLabels()
    {
        var labels = new string[SelectionItemCount];
        for (var index = 0; index < labels.Length; ++index)
            labels[index] = "Object " + index.ToString(CultureInfo.InvariantCulture);
        return labels;
    }
}
