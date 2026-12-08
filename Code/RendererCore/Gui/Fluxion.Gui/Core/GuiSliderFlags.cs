// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of the slider and drag widgets.</summary>
[System.Flags]
public enum GuiSliderFlags
{
    /// <summary>Plain sliders and drags.</summary>
    None = 0,

    /// <summary>Clamps the value to the range also when it was set outside of it.</summary>
    AlwaysClamp = 1 << 4,

    /// <summary>Changes values logarithmically, for ranges that cover several orders of magnitude.</summary>
    Logarithmic = 1 << 5,

    /// <summary>Does not round the value to the precision of the format.</summary>
    NoRoundToFormat = 1 << 6,
}
