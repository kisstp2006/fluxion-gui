// SPDX-License-Identifier: BSD-2-Clause
using System.Globalization;

namespace Fluxion.Gui;

public static partial class GuiDemo
{
    private const int PlotSamples = 90;
    private const float PlotHeight = 70;
    private const float PlotSampleRate = 60;
    private const float PlotFrequency = 0.7f;
    private const float PlotHarmonic = 3.1f;
    private const float PlotHarmonicAmount = 0.3f;
    private const string HistogramOverlay = "bars";
    private const int PlotOverlayLength = 24;
    private const string AverageOverlayPrefix = "avg ";
    private const string AverageFormat = "F2";

    private static readonly float[] s_plotValues = new float[PlotSamples];
    private static readonly float[] s_histogram = [0.6f, 0.1f, 1.0f, 0.5f, 0.92f, 0.1f, 0.2f, 0.8f, 0.35f];
    private static readonly char[] s_plotOverlay = new char[PlotOverlayLength];
    private static int s_plotOffset;
    private static double s_plotTime;
    private static double s_plotRefresh;
    private static readonly Vector4 s_pickerOriginal = GuiColor.FromBytes(114, 144, 154, 200);
    private static Vector4 s_pickerColor = s_pickerOriginal;
    private static readonly Vector4 s_wheelInitial = GuiColor.FromBytes(200, 90, 160);
    private static Vector4 s_wheelColor = s_wheelInitial;

    private static void ShowPlots()
    {
        var time = Gui.GetTime();
        if (s_plotRefresh == 0 || time - s_plotRefresh > 1)
            s_plotRefresh = time;
        while (s_plotRefresh < time)
        {
            var phase = (float)(s_plotTime * float.Tau * PlotFrequency);
            s_plotValues[s_plotOffset] = float.Sin(phase) + (float.Sin(phase * PlotHarmonic) * PlotHarmonicAmount);
            s_plotOffset = (s_plotOffset + 1) % PlotSamples;
            s_plotTime += 1 / PlotSampleRate;
            s_plotRefresh += 1 / PlotSampleRate;
        }

        var average = 0.0f;
        foreach (var value in s_plotValues)
            average += value;
        average /= PlotSamples;
        Gui.PlotLines("Lines", s_plotValues, s_plotOffset, FormatPlotOverlay(average), -1, 1, new Vector2(0, PlotHeight));
        Gui.PlotHistogram("Histogram", s_histogram, 0, HistogramOverlay, 0, 1, new Vector2(0, PlotHeight));
        Gui.TextDisabled("Hover a plot to see its values.");
    }

    private static ReadOnlySpan<char> FormatPlotOverlay(float average)
    {
        AverageOverlayPrefix.AsSpan().CopyTo(s_plotOverlay);
        average.TryFormat(s_plotOverlay.AsSpan(AverageOverlayPrefix.Length), out var written, AverageFormat, CultureInfo.InvariantCulture);
        return s_plotOverlay.AsSpan(0, AverageOverlayPrefix.Length + written);
    }

    private static void ShowColorPickers()
    {
        Gui.TextDisabled("Click the color squares of the color fields to open a picker.");
        Gui.ColorPicker4("Hue bar", ref s_pickerColor, GuiColorEditFlags.None, s_pickerOriginal);
        Gui.Spacing();
        Gui.ColorPicker3("Hue wheel", ref s_wheelColor, GuiColorEditFlags.PickerHueWheel);
    }
}
