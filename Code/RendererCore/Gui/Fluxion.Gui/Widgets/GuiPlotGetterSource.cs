// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The values of a plot from a function.</summary>
internal readonly struct GuiPlotGetterSource(Func<int, float> getter, int count) : IGuiPlotSource
{
    public int Count => int.Max(0, count);

    public float Get(int index) => getter(index);
}
