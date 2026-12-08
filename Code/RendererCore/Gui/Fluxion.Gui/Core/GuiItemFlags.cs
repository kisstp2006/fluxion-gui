// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options for the items that follow, set with <see cref="Gui.PushItemFlag"/> and undone with <see cref="Gui.PopItemFlag"/>.</summary>
[System.Flags]
public enum GuiItemFlags
{
    /// <summary>No options.</summary>
    None = 0,

    /// <summary>Tab and Shift+Tab skip the items.</summary>
    NoTabStop = 1 << 0,

    /// <summary>Keyboard and gamepad navigation skip the items, and Tab too.</summary>
    NoNav = 1 << 1,

    /// <summary>The items are not picked as the first focused item of a window that gets the focus.</summary>
    NoNavDefaultFocus = 1 << 2,

    /// <summary>Buttons press again and again while they are held, at the key repeat rate.</summary>
    ButtonRepeat = 1 << 3,

    /// <summary>Set by the widgets that take typed values, text fields, drags and sliders: Tab moves to them and starts the typing.</summary>
    Inputable = 1 << 10,
}
