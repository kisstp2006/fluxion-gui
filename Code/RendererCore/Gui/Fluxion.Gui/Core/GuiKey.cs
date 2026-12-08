// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// The keys that the UI reads through <see cref="GuiIO.AddKeyEvent"/>, named by where they are on a US keyboard; the buttons and sticks of a
/// gamepad, which keyboard and gamepad navigation reads; and the modifiers, which combine with a key into a chord for
/// <see cref="Gui.Shortcut"/> and <see cref="Gui.IsKeyChordPressed"/>, as in <c>GuiKey.ModCtrl | GuiKey.S</c>.
/// </summary>
public enum GuiKey
{
    /// <summary>No key.</summary>
    None,

    // The keys of a keyboard.
#pragma warning disable CS1591 // The names say what they are.
    Tab,
    LeftArrow,
    RightArrow,
    UpArrow,
    DownArrow,
    PageUp,
    PageDown,
    Home,
    End,
    Insert,
    Delete,
    Backspace,
    Space,
    Enter,
    Escape,
    LeftCtrl,
    LeftShift,
    LeftAlt,
    LeftSuper,
    RightCtrl,
    RightShift,
    RightAlt,
    RightSuper,
    Menu,
    Digit0,
    Digit1,
    Digit2,
    Digit3,
    Digit4,
    Digit5,
    Digit6,
    Digit7,
    Digit8,
    Digit9,
    A,
    B,
    C,
    D,
    E,
    F,
    G,
    H,
    I,
    J,
    K,
    L,
    M,
    N,
    O,
    P,
    Q,
    R,
    S,
    T,
    U,
    V,
    W,
    X,
    Y,
    Z,
    F1,
    F2,
    F3,
    F4,
    F5,
    F6,
    F7,
    F8,
    F9,
    F10,
    F11,
    F12,
    F13,
    F14,
    F15,
    F16,
    F17,
    F18,
    F19,
    F20,
    F21,
    F22,
    F23,
    F24,
    Apostrophe,
    Comma,
    Minus,
    Period,
    Slash,
    Semicolon,
    Equal,
    LeftBracket,
    Backslash,
    RightBracket,
    GraveAccent,
    CapsLock,
    ScrollLock,
    NumLock,
    PrintScreen,
    Pause,
    Keypad0,
    Keypad1,
    Keypad2,
    Keypad3,
    Keypad4,
    Keypad5,
    Keypad6,
    Keypad7,
    Keypad8,
    Keypad9,
    KeypadDecimal,
    KeypadDivide,
    KeypadMultiply,
    KeypadSubtract,
    KeypadAdd,
    KeypadEnter,
    KeypadEqual,
    AppBack,
    AppForward,

    // The buttons and sticks of a gamepad, by where they are on an Xbox controller: Face Down is A, Face Right is B, Face Left is X,
    // Face Up is Y. A stick is down while it is pushed past a third of the way in that direction.
    GamepadStart,
    GamepadBack,
    GamepadFaceLeft,
    GamepadFaceRight,
    GamepadFaceUp,
    GamepadFaceDown,
    GamepadDpadLeft,
    GamepadDpadRight,
    GamepadDpadUp,
    GamepadDpadDown,
    GamepadL1,
    GamepadR1,
    GamepadL2,
    GamepadR2,
    GamepadL3,
    GamepadR3,
    GamepadLStickLeft,
    GamepadLStickRight,
    GamepadLStickUp,
    GamepadLStickDown,
    GamepadRStickLeft,
    GamepadRStickRight,
    GamepadRStickUp,
    GamepadRStickDown,

    // The mouse buttons and the wheel, as keys, for chords and for what a shortcut is bound to.
    MouseLeft,
    MouseRight,
    MouseMiddle,
    MouseX1,
    MouseX2,
    MouseWheelX,
    MouseWheelY,

    // Set by the UI from the left and right keys of each modifier, and by a platform backend that only knows the modifiers.
    ReservedForModCtrl,
    ReservedForModShift,
    ReservedForModAlt,
    ReservedForModSuper,
#pragma warning restore CS1591

    /// <summary>The number of keys.</summary>
    Count,

    /// <summary>Control, in a chord; command on a Mac when <see cref="GuiIO.ConfigMacOSXBehaviors"/> is set.</summary>
    ModCtrl = 1 << 12,

    /// <summary>Shift, in a chord.</summary>
    ModShift = 1 << 13,

    /// <summary>Alt, in a chord.</summary>
    ModAlt = 1 << 14,

    /// <summary>The Windows or command key, in a chord.</summary>
    ModSuper = 1 << 15,

    /// <summary>The bits of the modifiers in a chord.</summary>
    ModMask = ModCtrl | ModShift | ModAlt | ModSuper,
}

/// <summary>What a key is.</summary>
public static class GuiKeyExtensions
{
    /// <summary>True for the keys of a gamepad.</summary>
    public static bool IsGamepad(this GuiKey key) => key >= GuiKey.GamepadStart && key <= GuiKey.GamepadRStickDown;

    /// <summary>True for the keys of the mouse.</summary>
    public static bool IsMouse(this GuiKey key) => key >= GuiKey.MouseLeft && key <= GuiKey.MouseWheelY;

    /// <summary>True for the left and right keys of the modifiers and for the modifiers themselves.</summary>
    public static bool IsModifier(this GuiKey key)
        => (key >= GuiKey.LeftCtrl && key <= GuiKey.RightSuper) || (key >= GuiKey.ReservedForModCtrl && key <= GuiKey.ReservedForModSuper);

    /// <summary>True for a key the UI knows, without modifiers.</summary>
    public static bool IsNamed(this GuiKey key) => key > GuiKey.None && key < GuiKey.Count;
}
