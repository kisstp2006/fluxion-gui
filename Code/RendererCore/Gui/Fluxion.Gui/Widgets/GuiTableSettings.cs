// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What the ini settings remember of a table: per column the width or weight, the position, the visibility and the sorting.</summary>
internal sealed class GuiTableSettings(uint id, int columnCount)
{
    public readonly float[] WidthRequest = new float[GuiTable.MaxColumns];
    public readonly float[] StretchWeight = new float[GuiTable.MaxColumns];
    public readonly int[] DisplayOrder = new int[GuiTable.MaxColumns];
    public readonly bool[] Enabled = new bool[GuiTable.MaxColumns];
    public readonly int[] SortOrder = new int[GuiTable.MaxColumns];
    public readonly GuiSortDirection[] SortDirection = new GuiSortDirection[GuiTable.MaxColumns];

    public uint Id { get; } = id;

    public int ColumnCount { get; } = columnCount;

    public void CopyFrom(GuiTableState state)
    {
        for (var column = 0; column < ColumnCount; ++column)
        {
            (WidthRequest[column], StretchWeight[column], DisplayOrder[column]) = (state.WidthRequest[column], state.StretchWeight[column], state.DisplayOrder[column]);
            (Enabled[column], SortOrder[column], SortDirection[column]) = (state.Enabled[column], state.SortOrder[column], state.SortDirection[column]);
        }
    }

    public void CopyTo(GuiTableState state)
    {
        for (var column = 0; column < ColumnCount; ++column)
        {
            (state.WidthRequest[column], state.StretchWeight[column], state.DisplayOrder[column]) = (WidthRequest[column], StretchWeight[column], DisplayOrder[column]);
            (state.Enabled[column], state.SortOrder[column], state.SortDirection[column]) = (Enabled[column], SortOrder[column], SortDirection[column]);
        }

        state.NeedsDefaults = false;
        state.SortSpecsChanged = true;
    }
}
