// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of <see cref="Gui.BeginDragDropSource"/> and <see cref="Gui.AcceptDragDropPayload"/>.</summary>
[Flags]
public enum GuiDragDropFlags
{
    /// <summary>The defaults.</summary>
    None = 0,

    /// <summary>The source shows no tooltip next to the mouse while dragging.</summary>
    SourceNoPreviewTooltip = 1 << 0,

    /// <summary>The source item still reports itself hovered while it is dragged.</summary>
    SourceNoDisableHover = 1 << 1,

    /// <summary>Holding the payload over tree nodes and tabs does not open them.</summary>
    SourceNoHoldToOpenOthers = 1 << 2,

    /// <summary>Items without id, such as text and images, may be sources; their id comes from their place in the window.</summary>
    SourceAllowNullID = 1 << 3,

    /// <summary>The source is outside the UI, such as a file dragged from the desktop: no item, always active.</summary>
    SourceExtern = 1 << 4,

    /// <summary>The payload ends when the source stops being declared, even while the mouse button is held.</summary>
    PayloadAutoExpire = 1 << 5,

    /// <summary>The target accepts the payload before the mouse button is released, to show a preview; check <see cref="GuiPayload.Delivery"/>.</summary>
    AcceptBeforeDelivery = 1 << 10,

    /// <summary>The target draws no rectangle around itself while the payload is over it.</summary>
    AcceptNoDrawDefaultRect = 1 << 11,

    /// <summary>The source hides its tooltip while the payload is over this target.</summary>
    AcceptNoPreviewTooltip = 1 << 12,

    /// <summary>Looks at the payload before delivery without drawing anything.</summary>
    AcceptPeekOnly = AcceptBeforeDelivery | AcceptNoDrawDefaultRect,
}
