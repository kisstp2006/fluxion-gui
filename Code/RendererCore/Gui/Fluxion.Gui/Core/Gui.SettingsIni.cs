// SPDX-License-Identifier: BSD-2-Clause
using System.Text;
using System.Globalization;

namespace Fluxion.Gui;

public static partial class Gui
{
    private const string WindowSection = "Window";
    private const string TableSection = "Table";
    private const string DockingSection = "Docking";
    private const string HexPrefixText = "0x";
    private const string IdFormat = "X8";
    private const string WeightFormat = "F4";
    private const char AscendingMark = '^';
    private const char DescendingMark = 'v';

    private static void WriteIniSettings(GuiContext context, StringBuilder text)
    {
        GatherSettings(context);
        foreach (var entry in context.SettingsWindows)
        {
            var settings = entry.Value;
            text.Append($"[{WindowSection}][{settings.Name}]\n");
            if (settings.HasWindowData)
                text.Append($"Pos={(int)settings.Pos.X},{(int)settings.Pos.Y}\nSize={(int)settings.Size.X},{(int)settings.Size.Y}\nCollapsed={(settings.Collapsed ? 1 : 0)}\n");
            if (settings.DockId != 0)
                text.Append($"DockId={HexPrefixText}{settings.DockId.ToString(IdFormat, CultureInfo.InvariantCulture)},{settings.DockOrder}\n");
            text.Append("\n");
        }

        foreach (var entry in context.SettingsTables)
        {
            var settings = entry.Value;
            text.Append($"[{TableSection}][{HexPrefixText}{settings.Id.ToString(IdFormat, CultureInfo.InvariantCulture)},{settings.ColumnCount}]\n");
            for (var column = 0; column < settings.ColumnCount; ++column)
            {
                text.Append($"Column {column} Width={settings.WidthRequest[column]:F0} Weight={settings.StretchWeight[column].ToString(WeightFormat, CultureInfo.InvariantCulture)}");
                text.Append($" Visible={(settings.Enabled[column] ? 1 : 0)} Order={settings.DisplayOrder[column]}");
                if (settings.SortOrder[column] >= 0)
                    text.Append($" Sort={settings.SortOrder[column]}{(settings.SortDirection[column] == GuiSortDirection.Descending ? DescendingMark : AscendingMark)}");
                text.Append("\n");
            }

            text.Append("\n");
        }

        WriteDockSettings(context, text);
    }

    private static void ParseIniSettings(GuiContext context, ReadOnlySpan<char> data)
    {
        var section = ReadOnlySpan<char>.Empty;
        GuiWindowSettings? window = null;
        GuiTableSettings? table = null;
        var dockingCleared = false;
        foreach (var rawLine in data.EnumerateLines())
        {
            var line = rawLine.Trim();
            if (line.IsEmpty || line[0] == ';')
                continue;
            if (line[0] == '[' && line[^1] == ']')
            {
                var split = line.IndexOf("][", StringComparison.Ordinal);
                if (split < 0)
                    continue;
                section = line[1..split];
                var name = line[(split + 2)..^1];
                (window, table) = (null, null);
                if (section.SequenceEqual(WindowSection))
                {
                    window = GetOrCreateWindowSettings(context, name);
                }
                else if (section.SequenceEqual(TableSection))
                {
                    table = CreateTableSettings(context, name);
                }
                else if (section.SequenceEqual(DockingSection) && !dockingCleared)
                {
                    ClearAllDockNodes(context);
                    dockingCleared = true;
                }

                continue;
            }

            if (window is not null)
                ParseWindowLine(window, line);
            else if (table is not null)
                ParseTableLine(table, line);
            else if (section.SequenceEqual(DockingSection))
                ParseDockLine(context, line);
        }
    }

    private static GuiWindowSettings GetOrCreateWindowSettings(GuiContext context, ReadOnlySpan<char> name)
    {
        var id = HashLabel(name, 0);
        if (context.SettingsWindows.TryGetValue(id, out var settings))
            return settings;
        settings = new GuiWindowSettings(new string(name), id);
        context.SettingsWindows[id] = settings;
        return settings;
    }

    private static GuiTableSettings? CreateTableSettings(GuiContext context, ReadOnlySpan<char> name)
    {
        var comma = name.IndexOf(',');
        if (comma < 0 || !TryParseHex(name[..comma], out var id) || !int.TryParse(name[(comma + 1)..], CultureInfo.InvariantCulture, out var count))
            return null;
        count = int.Clamp(count, 0, GuiTable.MaxColumns);
        var settings = new GuiTableSettings(id, count);
        for (var column = 0; column < count; ++column)
            (settings.WidthRequest[column], settings.StretchWeight[column], settings.DisplayOrder[column], settings.Enabled[column], settings.SortOrder[column]) = (-1, -1, column, true, -1);
        context.SettingsTables[id] = settings;
        return settings;
    }

    private static void ParseWindowLine(GuiWindowSettings window, ReadOnlySpan<char> line)
    {
        var equals = line.IndexOf('=');
        if (equals < 0)
            return;
        var key = line[..equals];
        var value = line[(equals + 1)..];
        if (key.SequenceEqual("Pos") && TryParseVec2(value, out var pos))
            (window.Pos, window.HasWindowData) = (pos, true);
        else if (key.SequenceEqual("Size") && TryParseVec2(value, out var size))
            (window.Size, window.HasWindowData) = (size, true);
        else if (key.SequenceEqual("Collapsed"))
            window.Collapsed = value.SequenceEqual("1");
        else if (key.SequenceEqual("DockId"))
            ParseDockId(window, value);
    }

    private static void ParseDockId(GuiWindowSettings window, ReadOnlySpan<char> value)
    {
        var comma = value.IndexOf(',');
        var idText = comma < 0 ? value : value[..comma];
        if (!TryParseHex(idText, out var id))
            return;
        window.DockId = id;
        window.DockOrder = comma >= 0 && int.TryParse(value[(comma + 1)..], CultureInfo.InvariantCulture, out var order) ? order : -1;
    }

    private static void ParseTableLine(GuiTableSettings table, ReadOnlySpan<char> line)
    {
        var tokens = line.Split(' ');
        var column = -1;
        var index = 0;
        foreach (var range in tokens)
        {
            var token = line[range];
            if (index++ == 1 && int.TryParse(token, CultureInfo.InvariantCulture, out var parsed))
                column = parsed;
            var equals = token.IndexOf('=');
            if (column < 0 || column >= table.ColumnCount || equals < 0)
                continue;
            var key = token[..equals];
            var value = token[(equals + 1)..];
            if (key.SequenceEqual("Width") && float.TryParse(value, CultureInfo.InvariantCulture, out var width))
                table.WidthRequest[column] = width;
            else if (key.SequenceEqual("Weight") && float.TryParse(value, CultureInfo.InvariantCulture, out var weight))
                table.StretchWeight[column] = weight;
            else if (key.SequenceEqual("Visible"))
                table.Enabled[column] = value.SequenceEqual("1");
            else if (key.SequenceEqual("Order") && int.TryParse(value, CultureInfo.InvariantCulture, out var order))
                table.DisplayOrder[column] = int.Clamp(order, 0, table.ColumnCount - 1);
            else if (key.SequenceEqual("Sort") && value.Length > 1 && int.TryParse(value[..^1], CultureInfo.InvariantCulture, out var sortOrder))
                (table.SortOrder[column], table.SortDirection[column]) = (sortOrder, value[^1] == DescendingMark ? GuiSortDirection.Descending : GuiSortDirection.Ascending);
        }
    }

    private static bool TryParseVec2(ReadOnlySpan<char> value, out Vector2 result)
    {
        result = Vector2.Zero;
        var comma = value.IndexOf(',');
        if (comma < 0 || !float.TryParse(value[..comma], CultureInfo.InvariantCulture, out var parsedX) || !float.TryParse(value[(comma + 1)..], CultureInfo.InvariantCulture, out var parsedY))
            return false;
        result = new Vector2(parsedX, parsedY);
        return true;
    }

    private static bool TryParseHex(ReadOnlySpan<char> value, out uint result)
    {
        if (value.StartsWith(HexPrefixText, StringComparison.OrdinalIgnoreCase))
            value = value[HexPrefixText.Length..];
        return uint.TryParse(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out result);
    }

    private static void AppendHex(StringBuilder text, uint value) => text.Append($"{HexPrefixText}{value.ToString(IdFormat, CultureInfo.InvariantCulture)}");
}
