// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of the text fields of <see cref="Gui.InputText(string, ref string, int, GuiInputTextFlags)"/>.</summary>
[System.Flags]
public enum GuiInputTextFlags
{
    /// <summary>A plain text field.</summary>
    None = 0,

    /// <summary>Only 0 to 9, '.', '+', '-', '*' and '/'.</summary>
    CharsDecimal = 1 << 0,

    /// <summary>Only 0 to 9 and a to f in either case.</summary>
    CharsHexadecimal = 1 << 1,

    /// <summary>Letters are turned into upper case.</summary>
    CharsUppercase = 1 << 2,

    /// <summary>No spaces and tabs.</summary>
    CharsNoBlank = 1 << 3,

    /// <summary>All text is selected when the field becomes active.</summary>
    AutoSelectAll = 1 << 4,

    /// <summary>The function returns true only when Enter is pressed instead of on every change.</summary>
    EnterReturnsTrue = 1 << 5,

    /// <summary>The text cannot be changed, only selected and copied.</summary>
    ReadOnly = 1 << 6,

    /// <summary>The text is shown as asterisks and cannot be copied.</summary>
    Password = 1 << 7,

    /// <summary>Like <see cref="CharsDecimal"/>, also with 'e' and 'E' for exponents.</summary>
    CharsScientific = 1 << 8,

    /// <summary>Tab inserts a tab character instead of moving to the next field.</summary>
    AllowTabInput = 1 << 9,

    /// <summary>The value is applied when the field loses the focus, not on every change.</summary>
    NoLiveEdit = 1 << 10,

    /// <summary>Tab calls the <see cref="GuiInputTextCallback"/> instead of moving the focus, for example to complete a word.</summary>
    CallbackCompletion = 1 << 11,

    /// <summary>Up and Down call the <see cref="GuiInputTextCallback"/> of a single line field, for example to browse a history.</summary>
    CallbackHistory = 1 << 12,

    /// <summary>The <see cref="GuiInputTextCallback"/> is called in every frame in which the field is active, after the keys were handled.</summary>
    CallbackAlways = 1 << 13,

    /// <summary>Escape clears the text when there is one and keeps the field active; it ends the editing of an empty field.</summary>
    EscapeClearsAll = 1 << 14,
}
