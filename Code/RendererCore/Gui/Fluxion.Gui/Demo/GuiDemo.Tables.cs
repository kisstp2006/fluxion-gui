// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class GuiDemo
{
    private const int TableColumns = 3;
    private const int ScrollTableColumns = 4;
    private const int ScrollTableRows = 40;
    private const float ScrollTableHeightInLines = 8;
    private const float ScrollColumnWidth = 90;
    private const GuiTableFlags PlanetTableFlags = GuiTableFlags.Borders | GuiTableFlags.RowBg | GuiTableFlags.Resizable | GuiTableFlags.Reorderable
        | GuiTableFlags.Hideable | GuiTableFlags.Sortable | GuiTableFlags.SortMulti;
    private const GuiTableFlags ScrollTableFlags = GuiTableFlags.Borders | GuiTableFlags.RowBg | GuiTableFlags.ScrollX | GuiTableFlags.ScrollY | GuiTableFlags.Resizable;

    private static readonly string[] s_tableNames = ["Earth", "Mars", "Venus", "Jupiter", "Saturn", "Mercury"];
    private static readonly string[] s_tableKinds = ["Rocky", "Rocky", "Rocky", "Gas giant", "Gas giant", "Rocky"];
    private static readonly int[] s_tableMoons = [1, 2, 0, 95, 146, 0];
    private static readonly int[] s_planetOrder = [0, 1, 2, 3, 4, 5];
    private static readonly Comparison<int> s_comparePlanets = ComparePlanets;
    private static GuiTableSortSpecs? s_planetSort;

    private static void ShowTables()
    {
        Gui.TextDisabled("Drag borders to resize, headers to move, click to sort; right click for the columns.");
        ShowPlanetTable();
        Gui.Spacing();
        Gui.TextDisabled("Scrolls in both directions with a frozen header row and first column.");
        ShowScrollTable();
        Gui.Spacing();
        ShowTreeTable();
    }

    private static void ShowPlanetTable()
    {
        if (!Gui.BeginTable("planets", TableColumns, PlanetTableFlags))
            return;
        Gui.TableSetupColumn("Name", GuiTableColumnFlags.DefaultSort, 0, 0);
        Gui.TableSetupColumn("Kind", GuiTableColumnFlags.None, 0, 1);
        Gui.TableSetupColumn("Moons", GuiTableColumnFlags.WidthFixed | GuiTableColumnFlags.PreferSortDescending, 0, 2);
        if (Gui.TableGetSortSpecs() is { SpecsDirty: true } specs)
        {
            s_planetSort = specs;
            Array.Sort(s_planetOrder, s_comparePlanets);
            specs.SpecsDirty = false;
        }

        Gui.TableHeadersRow();
        foreach (var row in s_planetOrder)
        {
            Gui.TableNextRow();
            if (Gui.TableNextColumn())
                Gui.TextUnformatted(s_tableNames[row]);
            if (Gui.TableNextColumn())
                Gui.TextUnformatted(s_tableKinds[row]);
            if (Gui.TableNextColumn())
                Gui.Text($"{s_tableMoons[row]}");
        }

        Gui.EndTable();
    }

    private static int ComparePlanets(int first, int second)
    {
        if (s_planetSort is null)
            return first.CompareTo(second);
        foreach (var spec in s_planetSort.Specs)
        {
            var result = spec.ColumnUserID switch
            {
                0 => string.CompareOrdinal(s_tableNames[first], s_tableNames[second]),
                1 => string.CompareOrdinal(s_tableKinds[first], s_tableKinds[second]),
                _ => s_tableMoons[first].CompareTo(s_tableMoons[second]),
            };
            if (result != 0)
                return spec.SortDirection == GuiSortDirection.Descending ? -result : result;
        }

        return first.CompareTo(second);
    }

    private static void ShowScrollTable()
    {
        if (!Gui.BeginTable("scrolling", ScrollTableColumns, ScrollTableFlags, new Vector2(0, Gui.GetTextLineHeightWithSpacing() * ScrollTableHeightInLines)))
            return;
        Gui.TableSetupScrollFreeze(1, 1);
        Gui.TableSetupColumn("Row", GuiTableColumnFlags.WidthFixed);
        for (var column = 1; column < ScrollTableColumns; ++column)
            Gui.TableSetupColumn(column == 1 ? "Alpha" : column == 2 ? "Beta" : "Gamma", GuiTableColumnFlags.WidthFixed, ScrollColumnWidth);
        Gui.TableHeadersRow();
        for (var row = 0; row < ScrollTableRows; ++row)
        {
            Gui.TableNextRow();
            for (var column = 0; column < ScrollTableColumns; ++column)
            {
                Gui.TableNextColumn();
                if (column == 0)
                    Gui.Text($"Row {row}");
                else
                    Gui.Text($"Cell {row},{column}");
            }
        }

        Gui.EndTable();
    }

    private static void ShowTreeTable()
    {
        if (!Gui.BeginTable("tree", 2, GuiTableFlags.BordersInnerV | GuiTableFlags.RowBg | GuiTableFlags.Resizable))
            return;
        Gui.TableSetupColumn("Name");
        Gui.TableSetupColumn("Size", GuiTableColumnFlags.WidthFixed);
        Gui.TableHeadersRow();
        Gui.TableNextRow();
        Gui.TableNextColumn();
        var open = Gui.TreeNodeEx("Assets", GuiTreeNodeFlags.DefaultOpen | GuiTreeNodeFlags.SpanFullWidth);
        Gui.TableNextColumn();
        Gui.TextDisabled("--");
        if (open)
        {
            for (var index = 0; index < TreeChildren; ++index)
            {
                Gui.TableNextRow();
                Gui.TableNextColumn();
                Gui.Text($"Texture {index}.dds");
                Gui.TableNextColumn();
                Gui.Text($"{(index + 1) * TreeChildren} MB");
            }

            Gui.TreePop();
        }

        Gui.EndTable();
    }
}
