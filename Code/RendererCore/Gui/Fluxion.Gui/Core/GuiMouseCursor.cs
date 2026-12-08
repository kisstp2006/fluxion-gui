// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The mouse cursor shape that the UI asks for, see <see cref="Gui.GetMouseCursor"/>.</summary>
public enum GuiMouseCursor
{
    /// <summary>No cursor.</summary>
    None = -1,

    /// <summary>The arrow.</summary>
    Arrow = 0,

    /// <summary>Over text fields.</summary>
    TextInput,

    /// <summary>While moving windows.</summary>
    ResizeAll,

    /// <summary>Over horizontal borders.</summary>
    ResizeNS,

    /// <summary>Over vertical borders.</summary>
    ResizeEW,

    /// <summary>Over bottom left corners.</summary>
    ResizeNESW,

    /// <summary>Over bottom right corners.</summary>
    ResizeNWSE,

    /// <summary>Over links.</summary>
    Hand,

    /// <summary>Over disabled items.</summary>
    NotAllowed,
}
