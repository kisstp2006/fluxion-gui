// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The metrics of a glyph that a <see cref="GuiFontSource"/> rasterizes, in pixels at the size the atlas asked for.</summary>
/// <param name="Width">The width of the bitmap.</param>
/// <param name="Height">The height of the bitmap.</param>
/// <param name="OffsetX">The left edge of the bitmap relative to the pen.</param>
/// <param name="OffsetY">The top edge of the bitmap relative to the top of the line.</param>
/// <param name="AdvanceX">The distance to the next character.</param>
public readonly record struct GuiFontSourceGlyph(int Width, int Height, float OffsetX, float OffsetY, float AdvanceX);
