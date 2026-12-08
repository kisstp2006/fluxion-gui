// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Names the texture of a draw command: the renderer gives out the values and binds the texture that an id names. The default value names no
/// texture.
/// </summary>
/// <param name="Value">The value the renderer gave the texture.</param>
public readonly record struct GuiTextureId(ulong Value)
{
    /// <summary>True when the id names a texture.</summary>
    public bool IsValid => Value != 0;
}
