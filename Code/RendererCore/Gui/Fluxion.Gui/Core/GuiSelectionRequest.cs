// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What a <see cref="GuiSelectionRequest"/> asks for.</summary>
public enum GuiSelectionRequestType
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Select every item, or none when <see cref="GuiSelectionRequest.Selected"/> is false.</summary>
    SetAll,

    /// <summary>Select or unselect the items from <see cref="GuiSelectionRequest.RangeFirstItem"/> to <see cref="GuiSelectionRequest.RangeLastItem"/>, both included.</summary>
    SetRange,
}

/// <summary>A change that <see cref="Gui.BeginMultiSelect"/> or <see cref="Gui.EndMultiSelect"/> asks the application to make to its selection.</summary>
public struct GuiSelectionRequest
{
    /// <summary>What to change.</summary>
    public GuiSelectionRequestType Type;

    /// <summary>True to select, false to unselect.</summary>
    public bool Selected;

    /// <summary>+1 when the range was selected from its first to its last item, -1 the other way, to keep the order of a Shift+click upward.</summary>
    public int RangeDirection;

    /// <summary>The selection user data of the first item of a range.</summary>
    public long RangeFirstItem;

    /// <summary>The selection user data of the last item of a range, included.</summary>
    public long RangeLastItem;
}
