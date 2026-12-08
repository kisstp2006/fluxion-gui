// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// How a sortable table is sorted, from <see cref="Gui.TableGetSortSpecs"/>: the columns in order of priority. When <see cref="SpecsDirty"/> is true the
/// sorting changed; sort the data and set it to false.
/// </summary>
public sealed class GuiTableSortSpecs
{
    private readonly GuiTableColumnSortSpecs[] _specs = new GuiTableColumnSortSpecs[GuiTable.MaxColumns];

    /// <summary>The columns to sort by, the primary one first.</summary>
    public ReadOnlySpan<GuiTableColumnSortSpecs> Specs => _specs.AsSpan(0, SpecsCount);

    /// <summary>The number of columns to sort by.</summary>
    public int SpecsCount { get; private set; }

    /// <summary>True when the sorting changed since the flag was cleared.</summary>
    public bool SpecsDirty { get; set; }

    internal void Clear() => SpecsCount = 0;

    internal void Add(in GuiTableColumnSortSpecs spec)
    {
        var index = SpecsCount++;
        while (index > 0 && _specs[index - 1].SortOrder > spec.SortOrder)
        {
            _specs[index] = _specs[index - 1];
            --index;
        }

        _specs[index] = spec;
    }
}
