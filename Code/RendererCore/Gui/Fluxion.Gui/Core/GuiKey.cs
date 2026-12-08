// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The keys that the UI reads through <see cref="GuiIO.AddKeyEvent"/>.</summary>
public enum GuiKey
{
    /// <summary>No key.</summary>
    None,

    /// <summary>Tab.</summary>
    Tab,

    /// <summary>Left arrow.</summary>
    LeftArrow,

    /// <summary>Right arrow.</summary>
    RightArrow,

    /// <summary>Up arrow.</summary>
    UpArrow,

    /// <summary>Down arrow.</summary>
    DownArrow,

    /// <summary>Page up.</summary>
    PageUp,

    /// <summary>Page down.</summary>
    PageDown,

    /// <summary>Home.</summary>
    Home,

    /// <summary>End.</summary>
    End,

    /// <summary>Insert.</summary>
    Insert,

    /// <summary>Delete.</summary>
    Delete,

    /// <summary>Backspace.</summary>
    Backspace,

    /// <summary>Space.</summary>
    Space,

    /// <summary>Enter.</summary>
    Enter,

    /// <summary>Escape.</summary>
    Escape,

    /// <summary>Enter on the number pad.</summary>
    KeypadEnter,

    /// <summary>A, for select all.</summary>
    A,

    /// <summary>C, for copy.</summary>
    C,

    /// <summary>V, for paste.</summary>
    V,

    /// <summary>X, for cut.</summary>
    X,

    /// <summary>Y, for redo.</summary>
    Y,

    /// <summary>Z, for undo.</summary>
    Z,

    /// <summary>Left control.</summary>
    LeftCtrl,

    /// <summary>Right control.</summary>
    RightCtrl,

    /// <summary>Left shift.</summary>
    LeftShift,

    /// <summary>Right shift.</summary>
    RightShift,

    /// <summary>Left alt.</summary>
    LeftAlt,

    /// <summary>Right alt.</summary>
    RightAlt,

    /// <summary>Left Windows or command key.</summary>
    LeftSuper,

    /// <summary>Right Windows or command key.</summary>
    RightSuper,

    /// <summary>The number of keys.</summary>
    Count,
}
