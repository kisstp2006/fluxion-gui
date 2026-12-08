// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// What <see cref="Gui.BeginMultiSelect"/> and <see cref="Gui.EndMultiSelect"/> give the application: the requests to apply to its selection and
/// the items that must not be clipped. Valid until the next call of either; the same object is used again in every frame.
/// </summary>
public sealed class GuiMultiSelectIO
{
    /// <summary>The changes to make to the selection, in order; <see cref="GuiSelectionBasicStorage.ApplyRequests"/> makes them.</summary>
    public GuiList<GuiSelectionRequest> Requests { get; } = new();

    /// <summary>The item a Shift range starts from; with a list clipper, include it with <see cref="GuiListClipper.IncludeItemByIndex"/>.</summary>
    public long RangeSrcItem { get; internal set; } = Gui.SelectionUserDataInvalid;

    /// <summary>The item that has the keyboard focus, when it was submitted, to move the focus when it is deleted.</summary>
    public long NavIdItem { get; internal set; } = Gui.SelectionUserDataInvalid;

    /// <summary>Whether the item that has the keyboard focus is selected.</summary>
    public bool NavIdSelected { get; internal set; }

    /// <summary>Set before <see cref="Gui.EndMultiSelect"/> to forget <see cref="RangeSrcItem"/>, for example after deleting the selection.</summary>
    public bool RangeSrcReset { get; set; }

    /// <summary>The number of items given to <see cref="Gui.BeginMultiSelect"/>, which <see cref="GuiSelectionRequestType.SetAll"/> selects.</summary>
    public int ItemsCount { get; internal set; }
}
