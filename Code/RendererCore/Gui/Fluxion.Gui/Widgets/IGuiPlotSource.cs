// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The values of a plot.</summary>
internal interface IGuiPlotSource
{
    int Count { get; }

    float Get(int index);
}
