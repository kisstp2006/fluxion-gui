// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.ColorEdit4"/>, <see cref="Gui.ColorPicker4"/> and <see cref="Gui.ColorButton"/>.</summary>
[System.Flags]
public enum GuiColorEditFlags
{
    /// <summary>Drag fields for every channel, a preview and a label.</summary>
    None = 0,

    /// <summary>Ignores the alpha channel.</summary>
    NoAlpha = 1 << 1,

    /// <summary>Clicking the preview of <see cref="Gui.ColorEdit4"/> does not open the color picker.</summary>
    NoPicker = 1 << 2,

    /// <summary>Right clicking the picker does not open the menu that chooses between the hue bar and the hue wheel.</summary>
    NoOptions = 1 << 3,

    /// <summary>The picker shows no large preview of the current and the original color next to it.</summary>
    NoSidePreview = 1 << 4,

    /// <summary>Only the preview, no drag fields.</summary>
    NoInputs = 1 << 5,

    /// <summary>No tooltip over the preview.</summary>
    NoTooltip = 1 << 6,

    /// <summary>No label after the fields.</summary>
    NoLabel = 1 << 7,

    /// <summary>No preview after the fields.</summary>
    NoSmallPreview = 1 << 8,

    /// <summary>No border around the preview.</summary>
    NoBorder = 1 << 10,

    /// <summary>The picker shows the red, green and blue fields; without any display option it shows all fields.</summary>
    DisplayRGB = 1 << 20,

    /// <summary>The picker shows the hue, saturation and value fields.</summary>
    DisplayHSV = 1 << 21,

    /// <summary>The picker shows the hexadecimal field.</summary>
    DisplayHex = 1 << 22,

    /// <summary>The picker has a saturation and value square with a hue bar next to it.</summary>
    PickerHueBar = 1 << 25,

    /// <summary>The picker has a hue wheel around the saturation and value square.</summary>
    PickerHueWheel = 1 << 26,
}
