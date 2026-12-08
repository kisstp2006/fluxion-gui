// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Applies the requests of <see cref="Gui.BeginMultiSelect"/> to a selection the application keeps itself, for example a flag in each item, through
/// <see cref="AdapterSetItemSelected"/>, which gets the item index as the selection user data.
/// </summary>
public sealed class GuiSelectionExternalStorage
{
    /// <summary>Selects or unselects the item at an index.</summary>
    public Action<int, bool>? AdapterSetItemSelected { get; set; }

    /// <summary>Applies the requests; selecting or clearing all uses <see cref="GuiMultiSelectIO.ItemsCount"/>.</summary>
    public void ApplyRequests(GuiMultiSelectIO io)
    {
        if (AdapterSetItemSelected is not { } setItemSelected)
            return;
        foreach (ref readonly var request in io.Requests)
        {
            if (request.Type == GuiSelectionRequestType.SetAll)
            {
                for (var index = 0; index < io.ItemsCount; ++index)
                    setItemSelected(index, request.Selected);
            }
            else if (request.Type == GuiSelectionRequestType.SetRange)
            {
                for (var item = request.RangeFirstItem; item <= request.RangeLastItem; ++item)
                    setItemSelected((int)item, request.Selected);
            }
        }
    }
}
