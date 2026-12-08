// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.BeginTabBar"/>.</summary>
[System.Flags]
public enum GuiTabBarFlags
{
    /// <summary>No options: tabs shrink to fit.</summary>
    None = 0,

    /// <summary>Tabs are reordered by dragging them.</summary>
    Reorderable = 1 << 0,

    /// <summary>A tab that appears is selected.</summary>
    AutoSelectNewTabs = 1 << 1,

    /// <summary>A button on the left opens a list of all tabs.</summary>
    TabListPopupButton = 1 << 2,

    /// <summary>The middle mouse button does not close tabs.</summary>
    NoCloseWithMiddleMouseButton = 1 << 3,

    /// <summary>No arrow buttons scroll tabs that do not fit.</summary>
    NoTabListScrollingButtons = 1 << 4,

    /// <summary>No tooltips show the labels of tabs too narrow for them.</summary>
    NoTooltip = 1 << 5,

    /// <summary>A line over the selected tab.</summary>
    DrawSelectedOverline = 1 << 6,

    /// <summary>Tabs that do not fit shrink, the widest first.</summary>
    FittingPolicyShrink = 1 << 7,

    /// <summary>Tabs that do not fit keep their width, and the bar scrolls.</summary>
    FittingPolicyScroll = 1 << 8,
}

/// <summary>Options of <see cref="Gui.BeginTabItem(string, GuiTabItemFlags)"/> and <see cref="Gui.TabItemButton"/>.</summary>
[System.Flags]
public enum GuiTabItemFlags
{
    /// <summary>No options.</summary>
    None = 0,

    /// <summary>A dot shows that the document of the tab has changes not saved, and the tab does not close by itself when its close button is pressed.</summary>
    UnsavedDocument = 1 << 0,

    /// <summary>The tab is selected in this frame.</summary>
    SetSelected = 1 << 1,

    /// <summary>The middle mouse button does not close the tab.</summary>
    NoCloseWithMiddleMouseButton = 1 << 2,

    /// <summary>The content of the tab is not in an id scope of its own.</summary>
    NoPushId = 1 << 3,

    /// <summary>No tooltip shows the label when the tab is too narrow for it.</summary>
    NoTooltip = 1 << 4,

    /// <summary>The tab is not moved by dragging.</summary>
    NoReorder = 1 << 5,

    /// <summary>The tab stays at the left of the bar.</summary>
    Leading = 1 << 6,

    /// <summary>The tab stays at the right of the bar.</summary>
    Trailing = 1 << 7,

    /// <summary>A tab with a close button that was not declared in a frame is not taken as closed by it.</summary>
    NoAssumedClosure = 1 << 8,
}
