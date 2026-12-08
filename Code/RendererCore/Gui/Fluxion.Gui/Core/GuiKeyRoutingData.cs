// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Who gets a key chord of <see cref="Gui.Shortcut"/>: the owner of this frame and the best owner asking for the next frame.</summary>
internal struct GuiKeyRoutingData
{
    public uint Current;
    public uint Next;
    public int NextScore;
}
