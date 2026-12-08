// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>A draw call of a <see cref="GuiDrawList"/>: triangles with one texture and one clip rectangle.</summary>
public struct GuiDrawCmd
{
    /// <summary>The clip rectangle in pixels as left, top, right and bottom; the renderer sets it as scissor rectangle.</summary>
    public Vector4 ClipRect;

    /// <summary>The texture.</summary>
    public GuiTextureId TextureId;

    /// <summary>The first index of the command in the index buffer of the draw list.</summary>
    public uint IdxOffset;

    /// <summary>The number of indices, three per triangle.</summary>
    public uint ElemCount;
}
