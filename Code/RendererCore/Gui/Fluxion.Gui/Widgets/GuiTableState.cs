// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What a table keeps between frames: the widths the user chose, the order and visibility of the columns, the sorting and the content widths.</summary>
internal sealed class GuiTableState
{
    public readonly float[] WidthRequest = new float[GuiTable.MaxColumns];
    public readonly float[] StretchWeight = new float[GuiTable.MaxColumns];
    public readonly float[] ContentWidth = new float[GuiTable.MaxColumns];
    public readonly int[] DisplayOrder = new int[GuiTable.MaxColumns];
    public readonly bool[] Enabled = new bool[GuiTable.MaxColumns];
    public readonly int[] SortOrder = new int[GuiTable.MaxColumns];
    public readonly GuiSortDirection[] SortDirection = new GuiSortDirection[GuiTable.MaxColumns];

    public GuiTableState(uint id) => Id = id;

    public uint Id { get; }

    public GuiTableSortSpecs SortSpecs { get; } = new();

    public int ColumnCount = -1;
    public bool NeedsDefaults = true;
    public bool SortSpecsChanged = true;
    public float LastHeight;
    public int LastFrameActive = -1;
    public bool SaveSettings = true;

    public void Reset(int columnCount)
    {
        ColumnCount = columnCount;
        NeedsDefaults = true;
        SortSpecsChanged = true;
        Array.Fill(WidthRequest, -1);
        Array.Fill(StretchWeight, -1);
        Array.Clear(ContentWidth);
        Array.Fill(Enabled, true);
        Array.Fill(SortOrder, -1);
        Array.Clear(SortDirection);
        for (var index = 0; index < DisplayOrder.Length; ++index)
            DisplayOrder[index] = index;
    }

    public int GetDisplayIndex(int column)
    {
        for (var index = 0; index < ColumnCount; ++index)
        {
            if (DisplayOrder[index] == column)
                return index;
        }

        return column;
    }

    public int SortedColumnCount()
    {
        var count = 0;
        for (var index = 0; index < ColumnCount; ++index)
            count += SortOrder[index] >= 0 ? 1 : 0;
        return count;
    }
}
