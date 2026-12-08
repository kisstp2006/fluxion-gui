// SPDX-License-Identifier: BSD-2-Clause
using System.Runtime.InteropServices;

namespace Fluxion.Gui;

/// <summary>A vertex of a <see cref="GuiDrawList"/>: a position in pixels, a texture coordinate and a color packed into the bytes red, green, blue and alpha, see <see cref="GuiColor"/>.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct GuiDrawVert
{
    /// <summary>The size of a vertex in bytes.</summary>
    public const uint Size = 20;

    /// <summary>The offset of <see cref="Uv"/> in bytes.</summary>
    public const byte UvOffset = 8;

    /// <summary>The offset of <see cref="Col"/> in bytes.</summary>
    public const byte ColOffset = 16;

    /// <summary>The position in pixels.</summary>
    public Vector2 Pos;

    /// <summary>The texture coordinate.</summary>
    public Vector2 Uv;

    /// <summary>The color, see <see cref="GuiColor.Pack(byte, byte, byte, byte)"/>.</summary>
    public uint Col;

    /// <summary>Creates a vertex.</summary>
    public GuiDrawVert(Vector2 pos, Vector2 uv, uint col) => (Pos, Uv, Col) = (pos, uv, col);
}
