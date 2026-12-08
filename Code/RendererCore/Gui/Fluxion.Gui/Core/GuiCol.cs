// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The colors of a <see cref="GuiStyle"/>.</summary>
public enum GuiCol
{
    /// <summary>Text.</summary>
    Text,

    /// <summary>Text of disabled items.</summary>
    TextDisabled,

    /// <summary>Background of windows.</summary>
    WindowBg,

    /// <summary>Background of child windows.</summary>
    ChildBg,

    /// <summary>Background of popups, menus and tooltips.</summary>
    PopupBg,

    /// <summary>Borders.</summary>
    Border,

    /// <summary>Background of checkboxes, sliders and text fields.</summary>
    FrameBg,

    /// <summary>Background of hovered frames.</summary>
    FrameBgHovered,

    /// <summary>Background of active frames.</summary>
    FrameBgActive,

    /// <summary>Title bar of windows.</summary>
    TitleBg,

    /// <summary>Title bar of the focused window.</summary>
    TitleBgActive,

    /// <summary>Title bar of collapsed windows.</summary>
    TitleBgCollapsed,

    /// <summary>Menu bars.</summary>
    MenuBarBg,

    /// <summary>Background of scrollbars.</summary>
    ScrollbarBg,

    /// <summary>Grab of scrollbars.</summary>
    ScrollbarGrab,

    /// <summary>Hovered grab of scrollbars.</summary>
    ScrollbarGrabHovered,

    /// <summary>Dragged grab of scrollbars.</summary>
    ScrollbarGrabActive,

    /// <summary>Check marks and radio button dots.</summary>
    CheckMark,

    /// <summary>Grab of sliders.</summary>
    SliderGrab,

    /// <summary>Dragged grab of sliders.</summary>
    SliderGrabActive,

    /// <summary>Buttons.</summary>
    Button,

    /// <summary>Hovered buttons.</summary>
    ButtonHovered,

    /// <summary>Pressed buttons.</summary>
    ButtonActive,

    /// <summary>Headers, selected items and menu items.</summary>
    Header,

    /// <summary>Hovered headers.</summary>
    HeaderHovered,

    /// <summary>Pressed headers.</summary>
    HeaderActive,

    /// <summary>Separators.</summary>
    Separator,

    /// <summary>Resize grips.</summary>
    ResizeGrip,

    /// <summary>Hovered resize grips.</summary>
    ResizeGripHovered,

    /// <summary>Dragged resize grips.</summary>
    ResizeGripActive,

    /// <summary>Header rows of tables.</summary>
    TableHeaderBg,

    /// <summary>Outer borders of tables.</summary>
    TableBorderStrong,

    /// <summary>Inner borders of tables.</summary>
    TableBorderLight,

    /// <summary>Even rows of tables with row backgrounds.</summary>
    TableRowBg,

    /// <summary>Odd rows of tables with row backgrounds.</summary>
    TableRowBgAlt,

    /// <summary>Selected text.</summary>
    TextSelectedBg,

    /// <summary>The bar of progress bars.</summary>
    PlotHistogram,

    /// <summary>The darkened screen behind modal popups.</summary>
    ModalWindowDimBg,

    /// <summary>The lines of <see cref="Gui.PlotLines(string, System.ReadOnlySpan{float}, int, System.ReadOnlySpan{char}, float, float, Vector2)"/>.</summary>
    PlotLines,

    /// <summary>The hovered point of line plots.</summary>
    PlotLinesHovered,

    /// <summary>The hovered bar of histograms.</summary>
    PlotHistogramHovered,

    /// <summary>Tabs of docked windows.</summary>
    Tab,

    /// <summary>Hovered tabs.</summary>
    TabHovered,

    /// <summary>The selected tab of the focused dock node.</summary>
    TabActive,

    /// <summary>Tabs of dock nodes without focus.</summary>
    TabUnfocused,

    /// <summary>The selected tab of a dock node without focus.</summary>
    TabUnfocusedActive,

    /// <summary>The area that a window takes when it is dropped onto a dock target.</summary>
    DockingPreview,

    /// <summary>The background of empty dock nodes.</summary>
    DockingEmptyBg,

    /// <summary>Hovered separators between dock nodes and table columns.</summary>
    SeparatorHovered,

    /// <summary>Dragged separators between dock nodes and table columns.</summary>
    SeparatorActive,

    /// <summary>The line over the selected tab of a tab bar.</summary>
    TabSelectedOverline,

    /// <summary>The line over the selected tab of a tab bar that is not focused.</summary>
    TabDimmedSelectedOverline,

    /// <summary>The frame around an item that a dragged payload can be dropped on.</summary>
    DragDropTarget,

    /// <summary>The frame around the item keyboard or gamepad navigation is on.</summary>
    NavCursor,

    /// <summary>The frame around the window ctrl+tab is about to focus.</summary>
    NavWindowingHighlight,

    /// <summary>What dims the display while ctrl+tab picks a window.</summary>
    NavWindowingDimBg,

    /// <summary>Links, see <see cref="Gui.TextLink"/>.</summary>
    TextLink,

    /// <summary>The cursor of text fields.</summary>
    InputTextCursor,

    /// <summary>The lines that join the nodes of a tree with <see cref="GuiTreeNodeFlags.DrawLinesFull"/>.</summary>
    TreeLines,

    /// <summary>The number of colors.</summary>
    Count,
}
