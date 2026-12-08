// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The sizes of a <see cref="GuiStyle"/> that <see cref="Gui.PushStyleVar(GuiStyleVar, float)"/> changes temporarily.</summary>
public enum GuiStyleVar
{
    /// <summary><see cref="GuiStyle.Alpha"/>, a float.</summary>
    Alpha,

    /// <summary><see cref="GuiStyle.WindowPadding"/>, a vector.</summary>
    WindowPadding,

    /// <summary><see cref="GuiStyle.WindowRounding"/>, a float.</summary>
    WindowRounding,

    /// <summary><see cref="GuiStyle.WindowBorderSize"/>, a float.</summary>
    WindowBorderSize,

    /// <summary><see cref="GuiStyle.WindowMinSize"/>, a vector.</summary>
    WindowMinSize,

    /// <summary><see cref="GuiStyle.ChildRounding"/>, a float.</summary>
    ChildRounding,

    /// <summary><see cref="GuiStyle.ChildBorderSize"/>, a float.</summary>
    ChildBorderSize,

    /// <summary><see cref="GuiStyle.PopupRounding"/>, a float.</summary>
    PopupRounding,

    /// <summary><see cref="GuiStyle.PopupBorderSize"/>, a float.</summary>
    PopupBorderSize,

    /// <summary><see cref="GuiStyle.FramePadding"/>, a vector.</summary>
    FramePadding,

    /// <summary><see cref="GuiStyle.FrameRounding"/>, a float.</summary>
    FrameRounding,

    /// <summary><see cref="GuiStyle.FrameBorderSize"/>, a float.</summary>
    FrameBorderSize,

    /// <summary><see cref="GuiStyle.ItemSpacing"/>, a vector.</summary>
    ItemSpacing,

    /// <summary><see cref="GuiStyle.ItemInnerSpacing"/>, a vector.</summary>
    ItemInnerSpacing,

    /// <summary><see cref="GuiStyle.IndentSpacing"/>, a float.</summary>
    IndentSpacing,

    /// <summary><see cref="GuiStyle.ScrollbarSize"/>, a float.</summary>
    ScrollbarSize,

    /// <summary><see cref="GuiStyle.ScrollbarRounding"/>, a float.</summary>
    ScrollbarRounding,

    /// <summary><see cref="GuiStyle.GrabMinSize"/>, a float.</summary>
    GrabMinSize,

    /// <summary><see cref="GuiStyle.GrabRounding"/>, a float.</summary>
    GrabRounding,

    /// <summary><see cref="GuiStyle.ButtonTextAlign"/>, a vector.</summary>
    ButtonTextAlign,

    /// <summary><see cref="GuiStyle.SelectableTextAlign"/>, a vector.</summary>
    SelectableTextAlign,
}
