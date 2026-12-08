// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>A glyph of a <see cref="GuiFont"/>: its quad relative to the pen at the top of the line, its texture coordinates and its advance, at the size of the font.</summary>
public struct GuiFontGlyph
{
    /// <summary>The character.</summary>
    public char Codepoint;

    /// <summary>False for glyphs without pixels, such as the space.</summary>
    public bool Visible;

    /// <summary>The distance to the next character.</summary>
    public float AdvanceX;

    /// <summary>The left edge of the quad.</summary>
    public float X0;

    /// <summary>The top edge of the quad.</summary>
    public float Y0;

    /// <summary>The right edge of the quad.</summary>
    public float X1;

    /// <summary>The bottom edge of the quad.</summary>
    public float Y1;

    /// <summary>The left texture coordinate.</summary>
    public float U0;

    /// <summary>The top texture coordinate.</summary>
    public float V0;

    /// <summary>The right texture coordinate.</summary>
    public float U1;

    /// <summary>The bottom texture coordinate.</summary>
    public float V1;
}
