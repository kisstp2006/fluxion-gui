// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// The sizes and colors of a context; <see cref="Gui.GetStyle"/> returns the style of the current context. Sizes are in pixels before
/// <see cref="ScaleAllSizes"/>; colors are sRGB from 0 to 1, see <see cref="GuiColor"/>, and are packed to bytes when they are drawn. A new style is dark, see
/// <see cref="GuiStyleColors.SetDark"/>.
/// </summary>
public sealed class GuiStyle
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
    }

    private static Vector2 Round(Vector2 value) => new(float.Round(value.X), float.Round(value.Y));
}
