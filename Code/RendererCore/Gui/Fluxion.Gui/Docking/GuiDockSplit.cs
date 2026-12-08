// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>How a dock node divides its area between its two child nodes.</summary>
internal enum GuiDockSplit
{
    /// <summary>A leaf node.</summary>
    None,

    /// <summary>The first child on the left, the second on the right.</summary>
    Horizontal,

    /// <summary>The first child on the top, the second at the bottom.</summary>
    Vertical,
}
