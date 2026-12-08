// SPDX-License-Identifier: BSD-2-Clause
using System.Text;

namespace Fluxion.Gui;

public static partial class Gui
{
    private static readonly UTF8Encoding UnmarkedUtf8 = new(encoderShouldEmitUTF8Identifier: false);

    private const GuiWindowFlags UnsavedWindowFlags = GuiWindowFlags.NoSavedSettings | GuiWindowFlags.ChildWindow | GuiWindowFlags.Popup | GuiWindowFlags.Tooltip;

    /// <summary>Reads window, table and dock settings from a file; windows that already exist take them over too. A file that is not there
    /// is no settings.</summary>
    public static void LoadIniSettingsFromDisk(string iniFilename)
    {
        if (File.Exists(iniFilename))
            LoadIniSettingsFromMemory(File.ReadAllText(iniFilename, Encoding.UTF8));
    }

    /// <summary>Reads window, table and dock settings from text in the format of <see cref="SaveIniSettingsToMemory"/>.</summary>
    public static void LoadIniSettingsFromMemory(ReadOnlySpan<char> iniData)
    {
        var context = Context;
        context.SettingsLoaded = true;
        ParseIniSettings(context, iniData);
        foreach (var window in context.Windows)
        {
            if (context.SettingsWindows.TryGetValue(window.ID, out var settings))
                ApplyWindowSettings(context, window, settings);
        }

        foreach (var entry in context.TableStates)
        {
            if (context.SettingsTables.TryGetValue(entry.Key, out var table) && table.ColumnCount == entry.Value.ColumnCount)
                table.CopyTo(entry.Value);
        }
    }

    /// <summary>Writes the window, table and dock settings to a file.</summary>
    public static void SaveIniSettingsToDisk(string iniFilename) => SaveIniSettingsToDisk(Context, iniFilename);

    /// <summary>The window positions, sizes and collapsed states, the table columns and the dock layout as text in the ini format.</summary>
    public static string SaveIniSettingsToMemory()
    {
        var context = Context;
        var text = new StringBuilder();
        WriteIniSettings(context, text);
        context.IO.WantSaveIniSettings = false;
        context.SettingsDirtyTimer = 0;
        return text.ToString();
    }

    /// <summary>Notes that the settings changed; they are written after <see cref="GuiIO.IniSavingRate"/> seconds.</summary>
    public static void MarkIniSettingsDirty()
    {
        var context = Context;
        if (context.SettingsDirtyTimer <= 0)
            context.SettingsDirtyTimer = context.IO.IniSavingRate;
    }

    internal static void MarkIniSettingsDirty(GuiWindow window)
    {
        if ((window.Flags & UnsavedWindowFlags) == 0 && !window.IsDockHost)
            MarkIniSettingsDirty();
    }

    internal static void SaveIniSettingsToDisk(GuiContext context, string iniFilename)
    {
        context.SettingsDirtyTimer = 0;
        var text = new StringBuilder();
        WriteIniSettings(context, text);
        File.WriteAllText(iniFilename, text.ToString(), UnmarkedUtf8);
        context.IO.WantSaveIniSettings = false;
    }

    private static void UpdateSettings(GuiContext context)
    {
        var io = context.IO;
        if (!context.SettingsLoaded)
        {
            context.SettingsLoaded = true;
            if (io.IniFilename is { } file)
                LoadIniSettingsFromDisk(file);
        }

        if (context.SettingsDirtyTimer <= 0)
            return;
        context.SettingsDirtyTimer -= io.DeltaTime;
        if (context.SettingsDirtyTimer > 0)
            return;
        if (io.IniFilename is { } target)
            SaveIniSettingsToDisk(context, target);
        else
            io.WantSaveIniSettings = true;
        context.SettingsDirtyTimer = 0;
    }

    private static void ApplyWindowSettings(GuiContext context, GuiWindow window, GuiWindowSettings settings)
    {
        if (window.DockNode is not null && window.DockNode.Id != settings.DockId)
            UndockWindow(context, window);
        (window.DockId, window.DockOrder) = (settings.DockId, settings.DockOrder);
        if (!settings.HasWindowData)
            return;
        window.Pos = new Vector2(float.Floor(settings.Pos.X), float.Floor(settings.Pos.Y));
        if (settings.Size.X > 0 && settings.Size.Y > 0)
        {
            (window.SizeFull, window.SizeUndocked, window.AutoFitFramesX, window.AutoFitFramesY) = (settings.Size, settings.Size, 0, 0);
            window.HiddenFrames = 0;
        }

        window.Collapsed = settings.Collapsed;
        window.SetWindowPosAllowFlags &= ~GuiCond.FirstUseEver;
        window.SetWindowSizeAllowFlags &= ~GuiCond.FirstUseEver;
        window.SetWindowCollapsedAllowFlags &= ~GuiCond.FirstUseEver;
    }

    private static void ApplyTableSettings(GuiContext context, GuiTableState state)
    {
        if (context.SettingsTables.TryGetValue(state.Id, out var settings) && settings.ColumnCount == state.ColumnCount)
            settings.CopyTo(state);
    }

    private static void GatherSettings(GuiContext context)
    {
        foreach (var window in context.Windows)
        {
            if ((window.Flags & UnsavedWindowFlags) != 0 || window.IsDockHost || window.LastFrameActive < 0)
                continue;
            if (!context.SettingsWindows.TryGetValue(window.ID, out var settings))
            {
                settings = new GuiWindowSettings(window.Name, window.ID);
                context.SettingsWindows[window.ID] = settings;
            }

            settings.HasWindowData = true;
            var docked = window.DockNode is not null;
            (settings.Pos, settings.Size, settings.Collapsed) = (window.Pos, docked ? window.SizeUndocked : window.SizeFull, window.Collapsed);
            settings.DockId = window.DockNode?.Id ?? 0;
            settings.DockOrder = docked ? IndexOfDockedWindow(window.DockNode!, window) : -1;
        }

        foreach (var entry in context.TableStates)
        {
            var state = entry.Value;
            if (!state.SaveSettings || state.ColumnCount <= 0)
                continue;
            if (!context.SettingsTables.TryGetValue(state.Id, out var settings) || settings.ColumnCount != state.ColumnCount)
            {
                settings = new GuiTableSettings(state.Id, state.ColumnCount);
                context.SettingsTables[state.Id] = settings;
            }

            settings.CopyFrom(state);
        }
    }
}
