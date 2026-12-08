// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const string IdStackToolTitle = "ID Stack Tool";
    private const float IdStackToolWidth = 420;
    private const float IdStackToolHeight = 260;
    private const int IdStackToolColumns = 3;
    private const int IdStackQueryFrames = 2;
    private const char IdPathSeparator = '/';
    private const int MaxIntCharacters = 11;
    private const string HexIdFormat = "X8";
    private const GuiKey CopyPathChord = GuiKey.ModCtrl | GuiKey.C;

    /// <summary>
    /// Shows the levels of the id of the item under the mouse, or of the active item: the window, each pushed string or integer and the label,
    /// with the id each makes. Finding what made a level takes a frame per level; the functions that make ids only compare one number meanwhile.
    /// </summary>
    public static void ShowIDStackToolWindow(ref bool open)
    {
        var context = Context;
        SetNextWindowSize(new Vector2(IdStackToolWidth, IdStackToolHeight), GuiCond.FirstUseEver);
        if (!Begin(IdStackToolTitle, ref open))
        {
            End();
            return;
        }

        var tools = context.DebugTools;
        tools.IdStackLastActiveFrame = context.FrameCount;
        var hoveredId = context.HoveredIdPreviousFrame;
        Text($"Hovered id 0x{hoveredId:X8}, active id 0x{context.ActiveId:X8}");
        BuildIdPath(tools);
        TextUnformatted("Path: ");
        SameLine(0, 0);
        TextUnformatted(tools.Path.AsSpan());
        Checkbox("Ctrl+C copies the path", ref tools.CopyPathOnCtrlC);
        if (tools.CopyPathOnCtrlC && !tools.Path.IsEmpty && Shortcut(CopyPathChord, GuiInputFlags.RouteGlobal | GuiInputFlags.RouteOverFocused))
            SetClipboardText(new string(tools.Path.AsSpan()));
        if (BeginTable("##Levels", IdStackToolColumns, GuiTableFlags.Borders | GuiTableFlags.RowBg))
        {
            TableSetupColumn("Seed", GuiTableColumnFlags.WidthFixed);
            TableSetupColumn("Id", GuiTableColumnFlags.WidthFixed);
            TableSetupColumn("Source");
            TableHeadersRow();
            var levels = tools.Levels;
            for (var index = 0; index < levels.Count; ++index)
            {
                ref var level = ref levels[index];
                TableNextColumn();
                Text($"0x{(index > 0 ? levels[index - 1].Id : 0):X8}");
                TableNextColumn();
                Text($"0x{level.Id:X8}");
                TableNextColumn();
                if (!level.QuerySuccess)
                    TextDisabled(level.QueryFrameCount > IdStackQueryFrames ? "not found" : "looking...");
                else if (level.Source == GuiIdSource.Integer)
                    Text($"int {level.IntValue}");
                else if (level.Source == GuiIdSource.Rectangle)
                    TextUnformatted("rectangle of an item without a label");
                else
                    Text($"\"{level.Text}\"");
            }

            EndTable();
        }

        End();
    }

    /// <summary>Starts the query of the next level of the ID stack tool, when the tool was shown in the last frame.</summary>
    private static void UpdateIdStackToolQueries(GuiContext context)
    {
        context.DebugHookIdInfo = 0;
        var tools = context.DebugTools;
        if (context.FrameCount != tools.IdStackLastActiveFrame + 1)
            return;
        var queryId = context.HoveredIdPreviousFrame != 0 ? context.HoveredIdPreviousFrame : context.ActiveId;
        if (tools.QueryId != queryId)
        {
            (tools.QueryId, tools.StackLevel) = (queryId, -1);
            tools.Levels.Clear();
        }

        if (queryId == 0)
            return;
        var levels = tools.Levels;
        if (tools.StackLevel >= 0 && tools.StackLevel < levels.Count
            && (levels[tools.StackLevel].QuerySuccess || levels[tools.StackLevel].QueryFrameCount > IdStackQueryFrames))
        {
            ++tools.StackLevel;
        }

        if (tools.StackLevel == -1)
        {
            context.DebugHookIdInfo = queryId;
        }
        else if (tools.StackLevel < levels.Count)
        {
            context.DebugHookIdInfo = levels[tools.StackLevel].Id;
            ++levels[tools.StackLevel].QueryFrameCount;
        }
    }

    /// <summary>
    /// Called by the functions that make ids when they make the one the ID stack tool asks about: the first time it takes the id stack of the
    /// window, which made the queried id, then each level reports what made it.
    /// </summary>
    internal static void DebugHookIdInfo(GuiContext context, GuiWindow window, uint id, GuiIdSource source, ReadOnlySpan<char> text, int value)
    {
        var tools = context.DebugTools;
        var levels = tools.Levels;
        if (tools.StackLevel == -1)
        {
            levels.Clear();
            foreach (var stackId in window.IDStack)
                levels.Add(new GuiIdStackLevel { Id = stackId });
            levels.Add(new GuiIdStackLevel { Id = id });
            if (levels[0].Id == window.ID)
                levels[0] = levels[0] with { QuerySuccess = true, Source = GuiIdSource.Window, Text = window.Name };
            tools.StackLevel = levels[0].QuerySuccess ? 1 : 0;
            return;
        }

        if (tools.StackLevel != window.IDStack.Count || tools.StackLevel >= levels.Count)
            return;
        ref var level = ref levels[tools.StackLevel];
        if (level.Id != id || level.QuerySuccess)
            return;
        (level.QuerySuccess, level.Source, level.IntValue) = (true, source, value);
        level.Text = source == GuiIdSource.String ? new string(text) : null;
    }

    private static void BuildIdPath(GuiDebugTools tools)
    {
        var path = tools.Path;
        path.Clear();
        Span<char> number = stackalloc char[MaxIntCharacters];
        foreach (ref readonly var level in tools.Levels.AsSpan())
        {
            if (!path.IsEmpty)
                path.Add(IdPathSeparator);
            if (level.QuerySuccess && level.Text is { } text)
            {
                path.AddRange(text);
            }
            else if (level.QuerySuccess && level.Source == GuiIdSource.Integer)
            {
                level.IntValue.TryFormat(number, out var written, default, System.Globalization.CultureInfo.InvariantCulture);
                path.AddRange(number[..written]);
            }
            else
            {
                path.AddRange("0x");
                level.Id.TryFormat(number, out var written, HexIdFormat, System.Globalization.CultureInfo.InvariantCulture);
                path.AddRange(number[..written]);
            }
        }
    }
}
