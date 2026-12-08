// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.BeginCombo"/>.</summary>
[System.Flags]
public enum GuiComboFlags
{
    /// <summary>A combo box whose popup shows about eight items.</summary>
    None = 0,

    /// <summary>The popup is aligned to the left edge of the frame.</summary>
    PopupAlignLeft = 1 << 0,

    /// <summary>The popup shows about four items.</summary>
    HeightSmall = 1 << 1,

    /// <summary>The popup shows about eight items.</summary>
    HeightRegular = 1 << 2,

    /// <summary>The popup shows about twenty items.</summary>
    HeightLarge = 1 << 3,

    /// <summary>The popup shows as many items as fit.</summary>
    HeightLargest = 1 << 4,

    /// <summary>No arrow button next to the preview.</summary>
    NoArrowButton = 1 << 5,

    /// <summary>Only the arrow button, no preview.</summary>
    NoPreview = 1 << 6,
}
