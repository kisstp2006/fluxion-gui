// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>When a value that is set for the next window or item is applied.</summary>
public enum GuiCond
{
    /// <summary>Like <see cref="Always"/>.</summary>
    None = 0,

    /// <summary>Every time.</summary>
    Always = 1,

    /// <summary>Only the first time during the run.</summary>
    Once = 2,

    /// <summary>Only when the window or item is used for the first time.</summary>
    FirstUseEver = 4,

    /// <summary>When the window appears after it was hidden or inactive in the previous frame.</summary>
    Appearing = 8,
}
