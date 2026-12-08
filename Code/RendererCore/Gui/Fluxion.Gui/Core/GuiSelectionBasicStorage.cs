// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// A ready selection for <see cref="Gui.BeginMultiSelect"/>: a set of item ids that <see cref="ApplyRequests"/> keeps up to date. The ids come
/// from the item indices through <see cref="AdapterIndexToStorageId"/>, which by default uses the index itself, so the selection user data of each
/// item must be its index.
/// </summary>
public sealed class GuiSelectionBasicStorage
{
    private const int FirstSelectionOrder = 1;

    private readonly Dictionary<uint, int> _items = [];
    private readonly GuiList<SelectedItem> _ordered = new();
    private bool _orderedDirty;
    private int _selectionOrder = FirstSelectionOrder;

    /// <summary>The number of selected items.</summary>
    public int Size => _items.Count;

    /// <summary>When set, <see cref="GetNextSelectedItem"/> gives the items in the order they were selected, otherwise ordered by id.</summary>
    public bool PreserveOrder { get; set; }

    /// <summary>Gives the id of the item at an index; by default the index itself.</summary>
    public Func<int, uint>? AdapterIndexToStorageId { get; set; }

    /// <summary>Applies the requests of <see cref="Gui.BeginMultiSelect"/> or <see cref="Gui.EndMultiSelect"/>; selecting all uses <see cref="GuiMultiSelectIO.ItemsCount"/>.</summary>
    public void ApplyRequests(GuiMultiSelectIO io)
    {
        foreach (ref readonly var request in io.Requests)
        {
            if (request.Type == GuiSelectionRequestType.SetAll)
            {
                Clear();
                if (!request.Selected)
                    continue;
                for (var index = 0; index < io.ItemsCount; ++index)
                    SetItemSelected(GetStorageIdFromIndex(index), true, _selectionOrder++);
            }
            else if (request.Type == GuiSelectionRequestType.SetRange)
            {
                var count = (int)(request.RangeLastItem - request.RangeFirstItem) + 1;
                var firstOrder = _selectionOrder;
                for (var offset = 0; offset < count; ++offset)
                {
                    var order = firstOrder + (request.RangeDirection < 0 ? count - 1 - offset : offset);
                    SetItemSelected(GetStorageIdFromIndex((int)request.RangeFirstItem + offset), request.Selected, order);
                }

                if (request.Selected)
                    _selectionOrder += count;
            }
        }
    }

    /// <summary>True when the item with this id is selected.</summary>
    public bool Contains(uint id) => _items.ContainsKey(id);

    /// <summary>Unselects every item.</summary>
    public void Clear()
    {
        _items.Clear();
        _selectionOrder = FirstSelectionOrder;
        _orderedDirty = true;
    }

    /// <summary>Selects or unselects the item with this id; <see cref="ApplyRequests"/> calls it.</summary>
    public void SetItemSelected(uint id, bool selected) => SetItemSelected(id, selected, _selectionOrder++);

    /// <summary>
    /// Gives the selected items one by one: start with <paramref name="iterator"/> at 0 and call again while it returns true. The selection must not
    /// change in between.
    /// </summary>
    public bool GetNextSelectedItem(ref int iterator, out uint id)
    {
        if (iterator == 0 && _orderedDirty)
            SortSelection();
        if (iterator < 0 || iterator >= _ordered.Count)
        {
            id = 0;
            return false;
        }

        id = _ordered[iterator++].Id;
        return true;
    }

    /// <summary>The id of the item at an index, through <see cref="AdapterIndexToStorageId"/>.</summary>
    public uint GetStorageIdFromIndex(int index) => AdapterIndexToStorageId is { } adapter ? adapter(index) : (uint)index;

    private void SetItemSelected(uint id, bool selected, int order)
    {
        var changed = selected ? _items.TryAdd(id, order) : _items.Remove(id);
        _orderedDirty |= changed;
    }

    private void SortSelection()
    {
        _ordered.Clear();
        foreach (var (id, order) in _items)
            _ordered.Add(new SelectedItem(id, order));
        if (PreserveOrder)
            _ordered.Sort(new ByOrder());
        else
            _ordered.Sort(new ById());
        _orderedDirty = false;
    }

    private readonly record struct SelectedItem(uint Id, int Order);

    private readonly struct ById : IComparer<SelectedItem>
    {
        public int Compare(SelectedItem first, SelectedItem second) => first.Id.CompareTo(second.Id);
    }

    private readonly struct ByOrder : IComparer<SelectedItem>
    {
        public int Compare(SelectedItem first, SelectedItem second) => first.Order.CompareTo(second.Order);
    }
}
