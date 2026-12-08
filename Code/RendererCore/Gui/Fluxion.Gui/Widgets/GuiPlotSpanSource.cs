// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The values of a plot from a span.</summary>
internal readonly ref struct GuiPlotSpanSource(ReadOnlySpan<float> values) : IGuiPlotSource
{
    private readonly ReadOnlySpan<float> _values = values;

    public int Count => _values.Length;

    public float Get(int index) => _values[index];
}
