// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>An axis aligned rectangle in pixels, given by its top left and bottom right corner.</summary>
public struct GuiRect(Vector2 min, Vector2 max)
{
    /// <summary>The top left corner.</summary>
    public Vector2 Min = min;

    /// <summary>The bottom right corner.</summary>
    public Vector2 Max = max;

    /// <summary>Creates the rectangle from its corner coordinates.</summary>
    public GuiRect(float minX, float minY, float maxX, float maxY)
        : this(new Vector2(minX, minY), new Vector2(maxX, maxY))
    {
    }

    /// <summary>The width.</summary>
    public readonly float Width => Max.X - Min.X;

    /// <summary>The height.</summary>
    public readonly float Height => Max.Y - Min.Y;

    /// <summary>The size.</summary>
    public readonly Vector2 Size => Max - Min;

    /// <summary>The center.</summary>
    public readonly Vector2 Center => new((Min.X + Max.X) * Gui.Half, (Min.Y + Max.Y) * Gui.Half);

    /// <summary>True when the rectangle has no area.</summary>
    public readonly bool IsInverted => Min.X > Max.X || Min.Y > Max.Y;

    /// <summary>True when the point lies inside; the right and bottom edges are outside.</summary>
    public readonly bool Contains(Vector2 point) => point.X >= Min.X && point.Y >= Min.Y && point.X < Max.X && point.Y < Max.Y;

    /// <summary>True when the other rectangle lies completely inside.</summary>
    public readonly bool Contains(GuiRect other) => other.Min.X >= Min.X && other.Min.Y >= Min.Y && other.Max.X <= Max.X && other.Max.Y <= Max.Y;

    /// <summary>True when the rectangles overlap.</summary>
    public readonly bool Overlaps(GuiRect other) => other.Min.Y < Max.Y && other.Max.Y > Min.Y && other.Min.X < Max.X && other.Max.X > Min.X;

    /// <summary>The corners, for messages.</summary>
    public override readonly string ToString() => $"({Min.X}, {Min.Y})-({Max.X}, {Max.Y})";

    /// <summary>Grows the rectangle to include the point.</summary>
    public void Add(Vector2 point) => (Min, Max) = (Vector2.Min(Min, point), Vector2.Max(Max, point));

    /// <summary>Grows the rectangle to include the other one.</summary>
    public void Add(GuiRect other) => (Min, Max) = (Vector2.Min(Min, other.Min), Vector2.Max(Max, other.Max));

    /// <summary>Grows the rectangle by the amount on every side.</summary>
    public void Expand(float amount) => Expand(new Vector2(amount));

    /// <summary>Grows the rectangle by the amounts on every side.</summary>
    public void Expand(Vector2 amount) => (Min, Max) = (Min - amount, Max + amount);

    /// <summary>Moves the rectangle.</summary>
    public void Translate(Vector2 offset) => (Min, Max) = (Min + offset, Max + offset);

    /// <summary>Shrinks the rectangle to its intersection with the other one; the result may be inverted.</summary>
    public void ClipWith(GuiRect other) => (Min, Max) = (Vector2.Max(Min, other.Min), Vector2.Min(Max, other.Max));

    /// <summary>Shrinks the rectangle to its intersection with the other one, keeping it from being inverted.</summary>
    public void ClipWithFull(GuiRect other) => (Min, Max) = (Vector2.Clamp(Min, other.Min, other.Max), Vector2.Clamp(Max, other.Min, other.Max));

    /// <summary>Rounds the corners down to whole pixels.</summary>
    public void Floor() => (Min, Max) = (new Vector2(float.Floor(Min.X), float.Floor(Min.Y)), new Vector2(float.Floor(Max.X), float.Floor(Max.Y)));

    /// <summary>The rectangle as a vector of left, top, right and bottom.</summary>
    public readonly Vector4 ToVec4() => new(Min.X, Min.Y, Max.X, Max.Y);
}
