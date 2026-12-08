// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of the slider and drag widgets.</summary>
[System.Flags]
public enum GuiSliderFlags
{
    /// <summary>Plain sliders and drags.</summary>
    None = 0,

    /// <summary>Changes values logarithmically, for ranges that cover several orders of magnitude.</summary>
    Logarithmic = 1 << 5,

    /// <summary>Does not round the value to the precision of the format.</summary>
    NoRoundToFormat = 1 << 6,

    /// <summary>Ctrl+click and, on drags, a double click do not turn the widget into a text field to type the value.</summary>
    NoInput = 1 << 7,

    /// <summary>A drag past the end of the range comes in at the other end.</summary>
    WrapAround = 1 << 8,

    /// <summary>Clamps a value typed into the text field to the range.</summary>
    ClampOnInput = 1 << 9,

    /// <summary>Clamps drags also when both ends of the range are 0, which otherwise means no range.</summary>
    ClampZeroRange = 1 << 10,

    /// <summary>Shift and Alt do not speed up or slow down a drag.</summary>
    NoSpeedTweaks = 1 << 11,

    /// <summary>Clamps typed values and zero ranges.</summary>
    AlwaysClamp = ClampOnInput | ClampZeroRange,
}
