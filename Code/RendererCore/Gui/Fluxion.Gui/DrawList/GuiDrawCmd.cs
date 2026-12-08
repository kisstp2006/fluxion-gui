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

    /// <summary>When set, the renderer calls it instead of drawing, for drawing of the application's own between the UI's triangles.</summary>
    public GuiDrawCallback? UserCallback;

    /// <summary>The data the application gave with <see cref="UserCallback"/>.</summary>
    public object? UserCallbackData;
}

/// <summary>Drawing of the application's own in a draw list; see <see cref="GuiDrawList.AddCallback"/>.</summary>
public delegate void GuiDrawCallback(GuiDrawList drawList, in GuiDrawCmd command);
