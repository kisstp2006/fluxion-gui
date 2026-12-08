// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>An affine 2D transform for the outlines of a <see cref="TrueTypeFont"/>: a 2x2 matrix, given by the images of the axes, and an offset.</summary>
/// <param name="XAxis">Where the transform moves the point (1, 0), minus the offset.</param>
/// <param name="YAxis">Where the transform moves the point (0, 1), minus the offset.</param>
/// <param name="Offset">Where the transform moves the origin.</param>
public readonly record struct TrueTypeTransform(Vector2 XAxis, Vector2 YAxis, Vector2 Offset)
{
    /// <summary>
    /// The transform from font units into the pixels of a bitmap: scales by <paramref name="scale"/>, flips the y axis so that it points down and
    /// moves the font point (<paramref name="left"/>, <paramref name="top"/>) to the top left corner of the bitmap.
    /// </summary>
    public static TrueTypeTransform MakeBitmap(float scale, float left, float top) =>
        new(new Vector2(scale, 0), new Vector2(0, -scale), new Vector2(-left * scale, top * scale));

    /// <summary>Applies the transform to a point.</summary>
    public Vector2 Apply(Vector2 point) => (XAxis * point.X) + (YAxis * point.Y) + Offset;

    /// <summary>The transform that applies <paramref name="inner"/> first and then this one.</summary>
    public TrueTypeTransform Combine(in TrueTypeTransform inner) =>
        new(Apply(inner.XAxis) - Offset, Apply(inner.YAxis) - Offset, Apply(inner.Offset));
}
