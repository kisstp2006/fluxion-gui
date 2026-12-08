// SPDX-License-Identifier: BSD-2-Clause
using System.Runtime.CompilerServices;

namespace Fluxion.Gui;

/// <summary>Visits the values of a <see cref="GuiStyle"/> by name, for the style editor and the JSON themes, without reflection.</summary>
internal interface IGuiStyleVisitor
{
    /// <summary>Starts a group of values with a title.</summary>
    void Section(string title);

    /// <summary>A number; the editor offers it from <paramref name="min"/> to <paramref name="max"/>.</summary>
    void Float(string name, ref float value, float min, float max, string format);

    /// <summary>A pair of numbers; the editor offers each from <paramref name="min"/> to <paramref name="max"/>.</summary>
    void Vector(string name, ref Vector2 value, float min, float max, string format);

    /// <summary>A switch.</summary>
    void Bool(string name, ref bool value);

    /// <summary>A value of an enum: one of <paramref name="values"/> or, with <paramref name="isFlags"/>, any of them combined.</summary>
    void Enum(string name, ref int value, string[] labels, int[] values, bool isFlags);
}

public sealed partial class GuiStyle
{
    private const string PixelFormat = "%.0f";
    private const string FractionFormat = "%.2f";
    private const float MaxPadding = 20;
    private const float MaxRounding = 12;
    private const float MaxSafeAreaPadding = 30;
    private const float MaxSpacing = 30;
    private const float MaxGrabSize = 20;
    private const float MaxWindowMinSize = 100;
    private const float MaxTabWidth = 100;
    private const float MaxThinLine = 4;
    private const float MaxSeparatorPadding = 40;
    private const float MaxSeparatorBorder = 10;
    private const float MinOpacity = 0.2f;
    private const float MaxCurveTolerance = 10;
    private const float MaxCircleError = 5;
    private const float MinTessellation = 0.1f;
    private const float MaxCursorScale = 3;
    private const float MinScale = 0.5f;
    private const float MaxDelay = 2;
    private const float MaxDpiScale = 4;

    private static readonly string[] s_directionLabels = ["Left", "Right"];
    private static readonly int[] s_directionValues = [(int)GuiDir.Left, (int)GuiDir.Right];
    private static readonly string[] s_treeLineLabels = ["None", "Full", "ToNodes"];
    private static readonly int[] s_treeLineValues = [(int)GuiTreeNodeFlags.DrawLinesNone, (int)GuiTreeNodeFlags.DrawLinesFull, (int)GuiTreeNodeFlags.DrawLinesToNodes];
    private static readonly string[] s_hoverLabels = ["Stationary", "DelayNone", "DelayShort", "DelayNormal", "NoSharedDelay", "AllowWhenDisabled"];

    private static readonly int[] s_hoverValues =
    [
        (int)GuiHoveredFlags.Stationary, (int)GuiHoveredFlags.DelayNone, (int)GuiHoveredFlags.DelayShort, (int)GuiHoveredFlags.DelayNormal,
        (int)GuiHoveredFlags.NoSharedDelay, (int)GuiHoveredFlags.AllowWhenDisabled,
    ];

    /// <summary>Visits every size and switch of the style, in the order of the style editor; the colors are not among them.</summary>
    internal void Visit<TVisitor>(ref TVisitor visitor)
        where TVisitor : struct, IGuiStyleVisitor
    {
        visitor.Section("Main");
        visitor.Vector(nameof(WindowPadding), ref WindowPadding, 0, MaxPadding, PixelFormat);
        visitor.Vector(nameof(FramePadding), ref FramePadding, 0, MaxPadding, PixelFormat);
        visitor.Vector(nameof(ItemSpacing), ref ItemSpacing, 0, MaxPadding, PixelFormat);
        visitor.Vector(nameof(ItemInnerSpacing), ref ItemInnerSpacing, 0, MaxPadding, PixelFormat);
        visitor.Vector(nameof(CellPadding), ref CellPadding, 0, MaxPadding, PixelFormat);
        visitor.Vector(nameof(DisplaySafeAreaPadding), ref DisplaySafeAreaPadding, 0, MaxSafeAreaPadding, PixelFormat);
        visitor.Float(nameof(IndentSpacing), ref IndentSpacing, 0, MaxSpacing, PixelFormat);
        visitor.Float(nameof(ScrollbarSize), ref ScrollbarSize, 1, MaxGrabSize, PixelFormat);
        visitor.Float(nameof(GrabMinSize), ref GrabMinSize, 1, MaxGrabSize, PixelFormat);
        visitor.Section("Borders");
        visitor.Float(nameof(WindowBorderSize), ref WindowBorderSize, 0, 1, PixelFormat);
        visitor.Float(nameof(ChildBorderSize), ref ChildBorderSize, 0, 1, PixelFormat);
        visitor.Float(nameof(PopupBorderSize), ref PopupBorderSize, 0, 1, PixelFormat);
        visitor.Float(nameof(FrameBorderSize), ref FrameBorderSize, 0, 1, PixelFormat);
        visitor.Float(nameof(ImageBorderSize), ref ImageBorderSize, 0, 1, PixelFormat);
        visitor.Section("Rounding");
        visitor.Float(nameof(WindowRounding), ref WindowRounding, 0, MaxRounding, PixelFormat);
        visitor.Float(nameof(ChildRounding), ref ChildRounding, 0, MaxRounding, PixelFormat);
        visitor.Float(nameof(FrameRounding), ref FrameRounding, 0, MaxRounding, PixelFormat);
        visitor.Float(nameof(PopupRounding), ref PopupRounding, 0, MaxRounding, PixelFormat);
        visitor.Float(nameof(ScrollbarRounding), ref ScrollbarRounding, 0, MaxRounding, PixelFormat);
        visitor.Float(nameof(GrabRounding), ref GrabRounding, 0, MaxRounding, PixelFormat);
        visitor.Section("Tabs");
        visitor.Float(nameof(TabBorderSize), ref TabBorderSize, 0, 1, PixelFormat);
        visitor.Float(nameof(TabBarBorderSize), ref TabBarBorderSize, 0, MaxThinLine, PixelFormat);
        visitor.Float(nameof(TabBarOverlineSize), ref TabBarOverlineSize, 0, MaxThinLine, PixelFormat);
        visitor.Float(nameof(TabRounding), ref TabRounding, 0, MaxRounding, PixelFormat);
        visitor.Float(nameof(TabMinWidthShrink), ref TabMinWidthShrink, 0, MaxTabWidth, PixelFormat);
        visitor.Float(nameof(TabCloseButtonMinWidthSelected), ref TabCloseButtonMinWidthSelected, 0, MaxTabWidth, PixelFormat);
        visitor.Float(nameof(TabCloseButtonMinWidthUnselected), ref TabCloseButtonMinWidthUnselected, 0, MaxTabWidth, PixelFormat);
        visitor.Section("Trees");
        visitor.Enum(nameof(TreeLinesFlags), ref Unsafe.As<GuiTreeNodeFlags, int>(ref TreeLinesFlags), s_treeLineLabels, s_treeLineValues, false);
        visitor.Float(nameof(TreeLinesSize), ref TreeLinesSize, 0, MaxThinLine, PixelFormat);
        visitor.Float(nameof(TreeLinesRounding), ref TreeLinesRounding, 0, MaxRounding, PixelFormat);
        visitor.Section("Windows");
        visitor.Vector(nameof(WindowTitleAlign), ref WindowTitleAlign, 0, 1, FractionFormat);
        visitor.Vector(nameof(WindowMinSize), ref WindowMinSize, 1, MaxWindowMinSize, PixelFormat);
        visitor.Section("Widgets");
        visitor.Enum(nameof(ColorButtonPosition), ref Unsafe.As<GuiDir, int>(ref ColorButtonPosition), s_directionLabels, s_directionValues, false);
        visitor.Vector(nameof(ButtonTextAlign), ref ButtonTextAlign, 0, 1, FractionFormat);
        visitor.Vector(nameof(SelectableTextAlign), ref SelectableTextAlign, 0, 1, FractionFormat);
        visitor.Float(nameof(SeparatorTextBorderSize), ref SeparatorTextBorderSize, 0, MaxSeparatorBorder, PixelFormat);
        visitor.Vector(nameof(SeparatorTextAlign), ref SeparatorTextAlign, 0, 1, FractionFormat);
        visitor.Vector(nameof(SeparatorTextPadding), ref SeparatorTextPadding, 0, MaxSeparatorPadding, PixelFormat);
        visitor.Float(nameof(LogSliderDeadzone), ref LogSliderDeadzone, 0, MaxRounding, PixelFormat);
        visitor.Float(nameof(DragDropTargetPadding), ref DragDropTargetPadding, 0, MaxRounding, PixelFormat);
        visitor.Float(nameof(ColumnsMinSpacing), ref ColumnsMinSpacing, 0, MaxPadding, PixelFormat);
        visitor.Float(nameof(NavCursorThickness), ref NavCursorThickness, 0, MaxThinLine, PixelFormat);
        visitor.Section("Tooltips");
        visitor.Enum(nameof(HoverFlagsForTooltipMouse), ref Unsafe.As<GuiHoveredFlags, int>(ref HoverFlagsForTooltipMouse), s_hoverLabels, s_hoverValues, true);
        visitor.Enum(nameof(HoverFlagsForTooltipNav), ref Unsafe.As<GuiHoveredFlags, int>(ref HoverFlagsForTooltipNav), s_hoverLabels, s_hoverValues, true);
        visitor.Float(nameof(HoverStationaryDelay), ref HoverStationaryDelay, 0, MaxDelay, FractionFormat);
        visitor.Float(nameof(HoverDelayShort), ref HoverDelayShort, 0, MaxDelay, FractionFormat);
        visitor.Float(nameof(HoverDelayNormal), ref HoverDelayNormal, 0, MaxDelay, FractionFormat);
        visitor.Section("Rendering");
        visitor.Float(nameof(Alpha), ref Alpha, MinOpacity, 1, FractionFormat);
        visitor.Float(nameof(DisabledAlpha), ref DisabledAlpha, 0, 1, FractionFormat);
        visitor.Bool(nameof(AntiAliasedLines), ref AntiAliasedLines);
        visitor.Bool(nameof(AntiAliasedFill), ref AntiAliasedFill);
        visitor.Float(nameof(CurveTessellationTol), ref CurveTessellationTol, MinTessellation, MaxCurveTolerance, FractionFormat);
        visitor.Float(nameof(CircleTessellationMaxError), ref CircleTessellationMaxError, MinTessellation, MaxCircleError, FractionFormat);
        visitor.Float(nameof(MouseCursorScale), ref MouseCursorScale, MinScale, MaxCursorScale, FractionFormat);
        visitor.Section("Fonts");
        visitor.Float(nameof(FontScaleDpi), ref FontScaleDpi, MinScale, MaxDpiScale, FractionFormat);
    }
}
