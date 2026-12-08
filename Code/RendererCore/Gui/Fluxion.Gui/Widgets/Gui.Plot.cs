// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float PlotHoverEnd = 0.9999f;
    private const float PlotDefaultHeightInFrames = 1;
    private const float HistogramBarGap = 1;

    /// <summary>
    /// A graph of the values as connected lines. The values start at <paramref name="valuesOffset"/> and wrap around, for ring buffers; the overlay text is
    /// drawn at the top; the scale is computed from the values where it is <see cref="float.MaxValue"/>; a size component of 0 takes the item width or the
    /// frame height, below 0 leaves that much space to the right edge. Hovering shows the value under the mouse.
    /// </summary>
    public static void PlotLines(string label, ReadOnlySpan<float> values, int valuesOffset = 0, ReadOnlySpan<char> overlayText = default, float scaleMin = float.MaxValue,
        float scaleMax = float.MaxValue, Vector2 graphSize = default) =>
        PlotEx(false, label, new GuiPlotSpanSource(values), valuesOffset, overlayText, scaleMin, scaleMax, graphSize);

    /// <summary>A line graph whose values come from <paramref name="valuesGetter"/> for the indices 0 to <paramref name="valuesCount"/> - 1.</summary>
    public static void PlotLines(string label, Func<int, float> valuesGetter, int valuesCount, int valuesOffset = 0, ReadOnlySpan<char> overlayText = default,
        float scaleMin = float.MaxValue, float scaleMax = float.MaxValue, Vector2 graphSize = default) =>
        PlotEx(false, label, new GuiPlotGetterSource(valuesGetter, valuesCount), valuesOffset, overlayText, scaleMin, scaleMax, graphSize);

    /// <summary>A graph of the values as bars from zero, with the options of <see cref="PlotLines(string, ReadOnlySpan{float}, int, ReadOnlySpan{char}, float, float, Vector2)"/>.</summary>
    public static void PlotHistogram(string label, ReadOnlySpan<float> values, int valuesOffset = 0, ReadOnlySpan<char> overlayText = default, float scaleMin = float.MaxValue,
        float scaleMax = float.MaxValue, Vector2 graphSize = default) =>
        PlotEx(true, label, new GuiPlotSpanSource(values), valuesOffset, overlayText, scaleMin, scaleMax, graphSize);

    /// <summary>A bar graph whose values come from <paramref name="valuesGetter"/> for the indices 0 to <paramref name="valuesCount"/> - 1.</summary>
    public static void PlotHistogram(string label, Func<int, float> valuesGetter, int valuesCount, int valuesOffset = 0, ReadOnlySpan<char> overlayText = default,
        float scaleMin = float.MaxValue, float scaleMax = float.MaxValue, Vector2 graphSize = default) =>
        PlotEx(true, label, new GuiPlotGetterSource(valuesGetter, valuesCount), valuesOffset, overlayText, scaleMin, scaleMax, graphSize);

    private static int PlotEx<TSource>(bool histogram, string label, TSource source, int offset, ReadOnlySpan<char> overlay, float scaleMin, float scaleMax, Vector2 graphSize)
        where TSource : IGuiPlotSource, allows ref struct
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return -1;
        var style = context.Style;
        var id = window.GetID(label);
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var size = CalcItemSize(graphSize, CalcItemWidth(), (context.FontSize * PlotDefaultHeightInFrames) + (style.FramePadding.Y * 2));
        var frame = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + size);
        var inner = new GuiRect(frame.Min + style.FramePadding, frame.Max - style.FramePadding);
        var total = new GuiRect(frame.Min, frame.Max + new Vector2(labelSize.X > 0 ? style.ItemInnerSpacing.X + labelSize.X : 0, 0));
        ItemSize(total, style.FramePadding.Y);
        if (!ItemAdd(total, 0))
            return -1;
        var hovered = ItemHoverable(frame, id);
        RenderFrame(frame.Min, frame.Max, GetColorU32(GuiCol.FrameBg), true, style.FrameRounding);
        var count = source.Count;
        var hoveredIndex = -1;
        var minimum = histogram ? 1 : 2;
        if (count >= minimum)
        {
            if (scaleMin == float.MaxValue || scaleMax == float.MaxValue)
                FindPlotScale(source, ref scaleMin, ref scaleMax);
            hoveredIndex = DrawPlot(context, window, histogram, source, offset, inner, scaleMin, scaleMax, hovered);
        }

        if (!overlay.IsEmpty)
            RenderTextClipped(new Vector2(frame.Min.X, frame.Min.Y + style.FramePadding.Y), frame.Max, overlay, CalcTextSize(overlay), new Vector2(Half, 0));
        if (labelSize.X > 0)
            RenderText(new Vector2(frame.Max.X + style.ItemInnerSpacing.X, inner.Min.Y), text, false);
        return hoveredIndex;
    }

    private static void FindPlotScale<TSource>(TSource source, ref float scaleMin, ref float scaleMax)
        where TSource : IGuiPlotSource, allows ref struct
    {
        var (low, high) = (float.MaxValue, float.MinValue);
        for (var index = 0; index < source.Count; ++index)
        {
            var value = source.Get(index);
            if (float.IsNaN(value))
                continue;
            (low, high) = (float.Min(low, value), float.Max(high, value));
        }

        if (scaleMin == float.MaxValue)
            scaleMin = low;
        if (scaleMax == float.MaxValue)
            scaleMax = high;
    }

    private static int DrawPlot<TSource>(GuiContext context, GuiWindow window, bool histogram, TSource source, int offset, GuiRect inner, float scaleMin, float scaleMax, bool hovered)
        where TSource : IGuiPlotSource, allows ref struct
    {
        var count = source.Count;
        var steps = histogram ? count : count - 1;
        var pixels = int.Max(1, (int)inner.Width);
        var segments = int.Min(steps, pixels);
        var range = scaleMax - scaleMin;
        var inverseRange = range == 0 ? 0 : 1 / range;
        var hoveredIndex = -1;
        if (hovered && inner.Contains(context.IO.MousePos))
        {
            var fraction = float.Clamp((context.IO.MousePos.X - inner.Min.X) / inner.Width, 0, PlotHoverEnd);
            hoveredIndex = (int)(fraction * steps);
            ShowPlotTooltip(histogram, source, offset, hoveredIndex);
        }

        var drawList = window.DrawList;
        var color = GetColorU32(histogram ? GuiCol.PlotHistogram : GuiCol.PlotLines);
        var hoveredColor = GetColorU32(histogram ? GuiCol.PlotHistogramHovered : GuiCol.PlotLinesHovered);
        var baseline = scaleMin * scaleMax < 0 ? 1 + (scaleMin * inverseRange) : scaleMin < 0 ? 0 : 1;
        var previous = PlotPoint(inner, 0, PlotValueAt(source, offset, 0), scaleMin, inverseRange);
        var (hoveredStart, hoveredEnd) = (previous, previous);
        if (!histogram)
            drawList.PathLineTo(previous);
        for (var segment = 0; segment < segments; ++segment)
        {
            var startT = (float)segment / segments;
            var endT = (float)(segment + 1) / segments;
            var index = (int)((startT * steps) + Half);
            var isHovered = index == hoveredIndex;
            if (histogram)
            {
                var top = PlotPoint(inner, startT, PlotValueAt(source, offset, int.Min(index, count - 1)), scaleMin, inverseRange);
                var right = float.Lerp(inner.Min.X, inner.Max.X, endT);
                var bottom = float.Lerp(inner.Min.Y, inner.Max.Y, baseline);
                if (right >= top.X + HistogramBarGap + 1)
                    right -= HistogramBarGap;
                drawList.AddRectFilled(new Vector2(top.X, float.Min(top.Y, bottom)), new Vector2(right, float.Max(top.Y, bottom)), isHovered ? hoveredColor : color);
                continue;
            }

            var next = PlotPoint(inner, endT, PlotValueAt(source, offset, int.Min((int)((endT * steps) + Half), count - 1)), scaleMin, inverseRange);
            drawList.PathLineTo(next);
            if (isHovered)
                (hoveredStart, hoveredEnd) = (previous, next);
            previous = next;
        }

        if (histogram)
            return hoveredIndex;
        drawList.PathStroke(color);
        if (hoveredStart != hoveredEnd)
            drawList.AddLine(hoveredStart, hoveredEnd, hoveredColor);
        return hoveredIndex;
    }

    private static float PlotValueAt<TSource>(TSource source, int offset, int index)
        where TSource : IGuiPlotSource, allows ref struct
    {
        var count = source.Count;
        var wrapped = (((index + offset) % count) + count) % count;
        return source.Get(wrapped);
    }

    private static Vector2 PlotPoint(GuiRect inner, float fraction, float value, float scaleMin, float inverseRange)
    {
        var normalized = float.IsNaN(value) ? 0 : float.Clamp((value - scaleMin) * inverseRange, 0, 1);
        return new Vector2(float.Lerp(inner.Min.X, inner.Max.X, fraction), float.Lerp(inner.Max.Y, inner.Min.Y, normalized));
    }

    private static void ShowPlotTooltip<TSource>(bool histogram, TSource source, int offset, int index)
        where TSource : IGuiPlotSource, allows ref struct
    {
        if (BeginTooltip())
        {
            var value = PlotValueAt(source, offset, index);
            if (histogram)
                Text($"{index}: {value:F3}");
            else
                Text($"{index}: {value:F3} - {index + 1}: {PlotValueAt(source, offset, index + 1):F3}");
        }

        EndTooltip();
    }
}
