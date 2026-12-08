// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>How a <see cref="GuiDrawList"/> draws its shapes; the context sets them from the style every frame.</summary>
[System.Flags]
public enum GuiDrawListFlags
{
    /// <summary>Hard edges.</summary>
    None = 0,

    /// <summary>Lines and outlines get anti-aliased edges.</summary>
    AntiAliasedLines = 1 << 0,

    /// <summary>Filled shapes get anti-aliased edges.</summary>
    AntiAliasedFill = 1 << 2,
}
