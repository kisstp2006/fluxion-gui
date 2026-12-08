// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Options of the shapes of a <see cref="GuiDrawList"/>.</summary>
[System.Flags]
public enum GuiDrawFlags
{
    /// <summary>Open poly lines and all corners rounded.</summary>
    None = 0,

    /// <summary>Closes poly lines.</summary>
    Closed = 1 << 0,

    /// <summary>Rounds the top left corner.</summary>
    RoundCornersTopLeft = 1 << 4,

    /// <summary>Rounds the top right corner.</summary>
    RoundCornersTopRight = 1 << 5,

    /// <summary>Rounds the bottom left corner.</summary>
    RoundCornersBottomLeft = 1 << 6,

    /// <summary>Rounds the bottom right corner.</summary>
    RoundCornersBottomRight = 1 << 7,

    /// <summary>No rounded corners.</summary>
    RoundCornersNone = 1 << 8,

    /// <summary>Rounds the top corners.</summary>
    RoundCornersTop = RoundCornersTopLeft | RoundCornersTopRight,

    /// <summary>Rounds the bottom corners.</summary>
    RoundCornersBottom = RoundCornersBottomLeft | RoundCornersBottomRight,

    /// <summary>Rounds the left corners.</summary>
    RoundCornersLeft = RoundCornersBottomLeft | RoundCornersTopLeft,

    /// <summary>Rounds the right corners.</summary>
    RoundCornersRight = RoundCornersBottomRight | RoundCornersTopRight,

    /// <summary>Rounds all corners.</summary>
    RoundCornersAll = RoundCornersTopLeft | RoundCornersTopRight | RoundCornersBottomLeft | RoundCornersBottomRight,
}
