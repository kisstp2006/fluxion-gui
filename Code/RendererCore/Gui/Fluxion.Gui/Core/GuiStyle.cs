// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// The sizes and colors of a context; <see cref="Gui.GetStyle"/> returns the style of the current context. Sizes are in pixels before
/// <see cref="ScaleAllSizes"/>; colors are sRGB from 0 to 1, see <see cref="GuiColor"/>, and are packed to bytes when they are drawn. A new style is dark, see
/// <see cref="GuiStyleColors.SetDark"/>.
/// </summary>
public sealed partial class GuiStyle
{
    private const float DefaultWindowPadding = 8;
    private const float DefaultWindowRounding = 4;
    private const float DefaultWindowMinSize = 32;
    private const float DefaultPopupRounding = 2;
    private const float DefaultFramePaddingX = 4;
    private const float DefaultFramePaddingY = 3;
    private const float DefaultFrameRounding = 2;
    private const float DefaultItemSpacingX = 8;
    private const float DefaultItemSpacingY = 4;
    private const float DefaultItemInnerSpacing = 4;
    private const float DefaultCellPaddingX = 4;
    private const float DefaultIndentSpacing = 20;
    private const float DefaultScrollbarSize = 14;
    private const float DefaultScrollbarRounding = 7;
    private const float DefaultGrabMinSize = 10;
    private const float DefaultGrabRounding = 2;
    private const float DefaultSafeAreaPadding = 3;
    private const float DefaultCurveTessellationTolerance = 1.25f;
    private const float DefaultCircleMaxError = 0.3f;
    private const float DefaultDisabledAlpha = 0.6f;
    private const float DefaultTabRounding = 4;
    private const float DefaultTabMinWidthShrink = 80;
    private const float DefaultTabBarOverlineSize = 2;
    private const float DefaultSeparatorTextBorderSize = 3;
    private const float DefaultSeparatorTextPaddingX = 20;
    private const float DefaultSeparatorTextPaddingY = 3;
    private const float DefaultLogSliderDeadzone = 4;
    private const float DefaultHoverStationaryDelay = 0.15f;
    private const float DefaultHoverDelayShort = 0.15f;
    private const float DefaultHoverDelayNormal = 0.4f;
    private const float DefaultColumnsMinSpacing = 6;
    private const float DefaultDragDropTargetPadding = 3;
    private const float DefaultNavCursorThickness = 2;

    /// <summary>Creates the default dark style.</summary>
    public GuiStyle() => GuiStyleColors.SetDark(this);

    /// <summary>The opacity of everything that is drawn.</summary>
    public float Alpha = 1;

    /// <summary>The space between the border of a window and its content.</summary>
    public Vector2 WindowPadding = new(DefaultWindowPadding);

    /// <summary>The radius of the corners of windows.</summary>
    public float WindowRounding = DefaultWindowRounding;

    /// <summary>The thickness of the border of windows; 0 for none.</summary>
    public float WindowBorderSize = 1;

    /// <summary>The smallest size of a window that is resized with the mouse.</summary>
    public Vector2 WindowMinSize = new(DefaultWindowMinSize);

    /// <summary>The alignment of the title in the title bar; 0 left, 0.5 centered.</summary>
    public Vector2 WindowTitleAlign = new(0, Gui.Half);

    /// <summary>The radius of the corners of child windows.</summary>
    public float ChildRounding;

    /// <summary>The thickness of the border of child windows with a border.</summary>
    public float ChildBorderSize = 1;

    /// <summary>The radius of the corners of popups.</summary>
    public float PopupRounding = DefaultPopupRounding;

    /// <summary>The thickness of the border of popups.</summary>
    public float PopupBorderSize = 1;

    /// <summary>The space between the frame of a widget and its text.</summary>
    public Vector2 FramePadding = new(DefaultFramePaddingX, DefaultFramePaddingY);

    /// <summary>The radius of the corners of frames.</summary>
    public float FrameRounding = DefaultFrameRounding;

    /// <summary>The thickness of the border of frames; 0 for none.</summary>
    public float FrameBorderSize;

    /// <summary>The space between items, horizontally and vertically.</summary>
    public Vector2 ItemSpacing = new(DefaultItemSpacingX, DefaultItemSpacingY);

    /// <summary>The space between the parts of a widget, for example a slider and its label.</summary>
    public Vector2 ItemInnerSpacing = new(DefaultItemInnerSpacing);

    /// <summary>The space between the border of a table cell and its content.</summary>
    public Vector2 CellPadding = new(DefaultCellPaddingX, DefaultFramePaddingY - 1);

    /// <summary>The indentation of tree nodes and of <see cref="Gui.Indent"/>.</summary>
    public float IndentSpacing = DefaultIndentSpacing;

    /// <summary>The width of vertical and the height of horizontal scrollbars.</summary>
    public float ScrollbarSize = DefaultScrollbarSize;

    /// <summary>The radius of the corners of scrollbar grabs.</summary>
    public float ScrollbarRounding = DefaultScrollbarRounding;

    /// <summary>The smallest width of slider grabs and length of scrollbar grabs.</summary>
    public float GrabMinSize = DefaultGrabMinSize;

    /// <summary>The radius of the corners of slider grabs.</summary>
    public float GrabRounding = DefaultGrabRounding;

    /// <summary>The alignment of the text in buttons; 0.5 centers it.</summary>
    public Vector2 ButtonTextAlign = new(Gui.Half);

    /// <summary>The alignment of the text in selectables.</summary>
    public Vector2 SelectableTextAlign;

    /// <summary>The distance that windows, popups and tooltips keep from the edges of the display.</summary>
    public Vector2 DisplaySafeAreaPadding = new(DefaultSafeAreaPadding);

    /// <summary>Lines and borders get anti-aliased edges.</summary>
    public bool AntiAliasedLines = true;

    /// <summary>Filled shapes get anti-aliased edges.</summary>
    public bool AntiAliasedFill = true;

    /// <summary>The largest distance in pixels between a curve and the lines that approximate it.</summary>
    public float CurveTessellationTol = DefaultCurveTessellationTolerance;

    /// <summary>The largest distance in pixels between a circle and the polygon that approximates it.</summary>
    public float CircleTessellationMaxError = DefaultCircleMaxError;

    /// <summary>The opacity of disabled items, multiplied with <see cref="Alpha"/>.</summary>
    public float DisabledAlpha = DefaultDisabledAlpha;

    /// <summary>The radius of the top corners of tabs.</summary>
    public float TabRounding = DefaultTabRounding;

    /// <summary>The thickness of the border around tabs.</summary>
    public float TabBorderSize;

    /// <summary>The narrowest a tab shrinks to when a tab bar is too narrow for its tabs.</summary>
    public float TabMinWidthShrink = DefaultTabMinWidthShrink;

    /// <summary>The narrowest the selected tab is with a close button; 0 always shows it, a negative width never.</summary>
    public float TabCloseButtonMinWidthSelected;

    /// <summary>The narrowest the other tabs are with a close button while hovered; a negative width only shows it on the selected tab.</summary>
    public float TabCloseButtonMinWidthUnselected;

    /// <summary>The thickness of the line under a tab bar.</summary>
    public float TabBarBorderSize = 1;

    /// <summary>The thickness of the line over the selected tab when a tab bar asks for it.</summary>
    public float TabBarOverlineSize = DefaultTabBarOverlineSize;

    /// <summary>The thickness of the line of <see cref="Gui.SeparatorText"/>.</summary>
    public float SeparatorTextBorderSize = DefaultSeparatorTextBorderSize;

    /// <summary>Where the text of <see cref="Gui.SeparatorText"/> sits on its line, from 0 to 1.</summary>
    public Vector2 SeparatorTextAlign = new(0, Gui.Half);

    /// <summary>The space around the text of <see cref="Gui.SeparatorText"/>.</summary>
    public Vector2 SeparatorTextPadding = new(DefaultSeparatorTextPaddingX, DefaultSeparatorTextPaddingY);

    /// <summary>The thickness of the border of images.</summary>
    public float ImageBorderSize;

    /// <summary>The scale of the cursor the UI draws itself, see <see cref="GuiIO.MouseDrawCursor"/>.</summary>
    public float MouseCursorScale = 1;

    /// <summary>The pixels around zero of a logarithmic slider that snap to zero.</summary>
    public float LogSliderDeadzone = DefaultLogSliderDeadzone;

    /// <summary>The narrowest a column of the old columns is.</summary>
    public float ColumnsMinSpacing = DefaultColumnsMinSpacing;

    /// <summary>The seconds the mouse has to rest before <see cref="GuiHoveredFlags.Stationary"/>.</summary>
    public float HoverStationaryDelay = DefaultHoverStationaryDelay;

    /// <summary>The seconds of <see cref="GuiHoveredFlags.DelayShort"/>.</summary>
    public float HoverDelayShort = DefaultHoverDelayShort;

    /// <summary>The seconds of <see cref="GuiHoveredFlags.DelayNormal"/>.</summary>
    public float HoverDelayNormal = DefaultHoverDelayNormal;

    /// <summary>What <see cref="GuiHoveredFlags.ForTooltip"/> waits for with the mouse.</summary>
    public GuiHoveredFlags HoverFlagsForTooltipMouse = GuiHoveredFlags.Stationary | GuiHoveredFlags.DelayShort | GuiHoveredFlags.AllowWhenDisabled;

    /// <summary>What <see cref="GuiHoveredFlags.ForTooltip"/> waits for with keyboard or gamepad navigation.</summary>
    public GuiHoveredFlags HoverFlagsForTooltipNav = GuiHoveredFlags.NoSharedDelay | GuiHoveredFlags.DelayNormal | GuiHoveredFlags.AllowWhenDisabled;

    /// <summary>How far the frame around a drop target stands out from it.</summary>
    public float DragDropTargetPadding = DefaultDragDropTargetPadding;

    /// <summary>The thickness of the frame around the item navigation is on.</summary>
    public float NavCursorThickness = DefaultNavCursorThickness;

    /// <summary>Where the color button of a color edit is: <see cref="GuiDir.Right"/> or <see cref="GuiDir.Left"/>.</summary>
    public GuiDir ColorButtonPosition = GuiDir.Right;

    /// <summary>How lines join the nodes of trees, unless a node asks otherwise.</summary>
    public GuiTreeNodeFlags TreeLinesFlags = GuiTreeNodeFlags.DrawLinesNone;

    /// <summary>The thickness of the lines of trees.</summary>
    public float TreeLinesSize = 1;

    /// <summary>The radius of the corners where the lines of trees turn to a child node; 0 for square corners.</summary>
    public float TreeLinesRounding;

    /// <summary>
    /// Multiplies the size of every font, for displays with a high pixel density; <see cref="Gui.SetDpiScale"/> sets it with the sizes and the
    /// density of the font atlas. <see cref="ScaleAllSizes"/> leaves it alone.
    /// </summary>
    public float FontScaleDpi = 1;

    /// <summary>The colors, indexed by <see cref="GuiCol"/>.</summary>
    public Vector4[] Colors { get; } = new Vector4[(int)GuiCol.Count];

    /// <summary>Copies all sizes and colors of another style.</summary>
    public void CopyFrom(GuiStyle other)
    {
        (Alpha, WindowPadding, WindowRounding, WindowBorderSize, WindowMinSize, WindowTitleAlign) =
            (other.Alpha, other.WindowPadding, other.WindowRounding, other.WindowBorderSize, other.WindowMinSize, other.WindowTitleAlign);
        (ChildRounding, ChildBorderSize, PopupRounding, PopupBorderSize, FramePadding, FrameRounding, FrameBorderSize) =
            (other.ChildRounding, other.ChildBorderSize, other.PopupRounding, other.PopupBorderSize, other.FramePadding, other.FrameRounding, other.FrameBorderSize);
        (ItemSpacing, ItemInnerSpacing, CellPadding, IndentSpacing, ScrollbarSize, ScrollbarRounding, GrabMinSize, GrabRounding) =
            (other.ItemSpacing, other.ItemInnerSpacing, other.CellPadding, other.IndentSpacing, other.ScrollbarSize, other.ScrollbarRounding, other.GrabMinSize, other.GrabRounding);
        (ButtonTextAlign, SelectableTextAlign, DisplaySafeAreaPadding, AntiAliasedLines, AntiAliasedFill, CurveTessellationTol, CircleTessellationMaxError) =
            (other.ButtonTextAlign, other.SelectableTextAlign, other.DisplaySafeAreaPadding, other.AntiAliasedLines, other.AntiAliasedFill, other.CurveTessellationTol, other.CircleTessellationMaxError);
        (DisabledAlpha, TabRounding, TabBorderSize, TabMinWidthShrink, TabCloseButtonMinWidthSelected, TabCloseButtonMinWidthUnselected, TabBarBorderSize, TabBarOverlineSize) =
            (other.DisabledAlpha, other.TabRounding, other.TabBorderSize, other.TabMinWidthShrink, other.TabCloseButtonMinWidthSelected, other.TabCloseButtonMinWidthUnselected, other.TabBarBorderSize, other.TabBarOverlineSize);
        (SeparatorTextBorderSize, SeparatorTextAlign, SeparatorTextPadding, ImageBorderSize, MouseCursorScale, LogSliderDeadzone, ColumnsMinSpacing) =
            (other.SeparatorTextBorderSize, other.SeparatorTextAlign, other.SeparatorTextPadding, other.ImageBorderSize, other.MouseCursorScale, other.LogSliderDeadzone, other.ColumnsMinSpacing);
        (HoverStationaryDelay, HoverDelayShort, HoverDelayNormal, HoverFlagsForTooltipMouse, HoverFlagsForTooltipNav, DragDropTargetPadding, NavCursorThickness) =
            (other.HoverStationaryDelay, other.HoverDelayShort, other.HoverDelayNormal, other.HoverFlagsForTooltipMouse, other.HoverFlagsForTooltipNav, other.DragDropTargetPadding, other.NavCursorThickness);
        (ColorButtonPosition, TreeLinesFlags, TreeLinesSize, TreeLinesRounding, FontScaleDpi) =
            (other.ColorButtonPosition, other.TreeLinesFlags, other.TreeLinesSize, other.TreeLinesRounding, other.FontScaleDpi);
        other.Colors.CopyTo(Colors, 0);
    }

    /// <summary>Multiplies all sizes with the factor, for displays with a high pixel density; the sizes are rounded to whole pixels.</summary>
    public void ScaleAllSizes(float factor)
    {
        WindowPadding = Round(WindowPadding * factor);
        WindowRounding = float.Round(WindowRounding * factor);
        WindowMinSize = Round(WindowMinSize * factor);
        ChildRounding = float.Round(ChildRounding * factor);
        PopupRounding = float.Round(PopupRounding * factor);
        FramePadding = Round(FramePadding * factor);
        FrameRounding = float.Round(FrameRounding * factor);
        ItemSpacing = Round(ItemSpacing * factor);
        ItemInnerSpacing = Round(ItemInnerSpacing * factor);
        CellPadding = Round(CellPadding * factor);
        IndentSpacing = float.Round(IndentSpacing * factor);
        ScrollbarSize = float.Round(ScrollbarSize * factor);
        ScrollbarRounding = float.Round(ScrollbarRounding * factor);
        GrabMinSize = float.Round(GrabMinSize * factor);
        GrabRounding = float.Round(GrabRounding * factor);
        DisplaySafeAreaPadding = Round(DisplaySafeAreaPadding * factor);
        TabRounding = float.Round(TabRounding * factor);
        TabMinWidthShrink = float.Round(TabMinWidthShrink * factor);
        TabCloseButtonMinWidthSelected = TabCloseButtonMinWidthSelected > 0 ? float.Round(TabCloseButtonMinWidthSelected * factor) : TabCloseButtonMinWidthSelected;
        TabCloseButtonMinWidthUnselected = TabCloseButtonMinWidthUnselected > 0 ? float.Round(TabCloseButtonMinWidthUnselected * factor) : TabCloseButtonMinWidthUnselected;
        TabBarOverlineSize = float.Round(TabBarOverlineSize * factor);
        SeparatorTextPadding = Round(SeparatorTextPadding * factor);
        LogSliderDeadzone = float.Round(LogSliderDeadzone * factor);
        ColumnsMinSpacing = float.Round(ColumnsMinSpacing * factor);
        DragDropTargetPadding = float.Round(DragDropTargetPadding * factor);
        MouseCursorScale = float.Round(MouseCursorScale * factor);
        TreeLinesRounding = float.Round(TreeLinesRounding * factor);
    }

    private static Vector2 Round(Vector2 value) => new(float.Round(value.X), float.Round(value.Y));
}
