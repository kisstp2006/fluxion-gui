// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const int DefaultIntStepFast = 100;

    /// <summary>A text field for a float, with - and + buttons when <paramref name="step"/> is above 0; returns true when the value changed.</summary>
    public static bool InputFloat(string label, ref float value, float step = 0, float stepFast = 0, string format = DefaultFloatFormat, GuiInputTextFlags flags = GuiInputTextFlags.None)
    {
        double scalar = value;
        var changed = InputScalar(label, ref scalar, step, stepFast, format, flags, false);
        if (changed)
            value = (float)scalar;
        return changed;
    }

    /// <summary>A text field for a double.</summary>
    public static bool InputDouble(string label, ref double value, double step = 0, double stepFast = 0, string format = "%.6f", GuiInputTextFlags flags = GuiInputTextFlags.None) =>
        InputScalar(label, ref value, step, stepFast, format, flags, false);

    /// <summary>A text field for an integer with - and + buttons; Ctrl makes the buttons step by <paramref name="stepFast"/>.</summary>
    public static bool InputInt(string label, ref int value, int step = 1, int stepFast = DefaultIntStepFast, GuiInputTextFlags flags = GuiInputTextFlags.None)
    {
        double scalar = value;
        var changed = InputScalar(label, ref scalar, step, stepFast, DefaultIntFormat, flags, true);
        if (changed)
            value = (int)scalar;
        return changed;
    }

    /// <summary>Text fields for the components of a vector.</summary>
    public static bool InputFloat3(string label, ref Vector3 value, string format = DefaultFloatFormat, GuiInputTextFlags flags = GuiInputTextFlags.None)
    {
        if (!BeginMultiComponent(label, ThreeComponents, out var widths))
            return false;
        Span<float> values = stackalloc float[ThreeComponents];
        (values[0], values[1], values[2]) = (value.X, value.Y, value.Z);
        var changed = false;
        for (var index = 0; index < ThreeComponents; ++index)
        {
            BeginComponent(index, widths);
            double scalar = values[index];
            if (InputScalar(string.Empty, ref scalar, 0, 0, format, flags, false))
            {
                values[index] = (float)scalar;
                changed = true;
            }

            PopID();
        }

        EndMultiComponent(label);
        value = new Vector3(values[0], values[1], values[2]);
        return changed;
    }

    internal static bool InputScalar(string label, ref double value, double step, double stepFast, string format, GuiInputTextFlags flags, bool isInteger)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        Span<char> buffer = stackalloc char[FormatBufferSize];
        var written = GuiFormat.Format(buffer, format, value);
        flags |= GuiInputTextFlags.CharsScientific | GuiInputTextFlags.AutoSelectAll;
        if (step <= 0)
            return InputTextCore(label, default, buffer[..written], FormatBufferSize, default, flags, false, out _) && ApplyParsedValue(context, ref value, isInteger);
        var button = GetFrameHeight();
        var width = CalcItemWidth();
        context.NextItemData.HasWidth = false;
        BeginGroup();
        PushID(label);
        SetNextItemWidth(float.Max(1, width - ((button + style.ItemInnerSpacing.X) * 2)));
        var changed = InputTextCore(string.Empty, default, buffer[..written], FormatBufferSize, default, flags, false, out _) && ApplyParsedValue(context, ref value, isInteger);
        var fast = context.IO.KeyCtrl && stepFast > 0;
        SameLine(0, style.ItemInnerSpacing.X);
        if (ButtonEx("-", new Vector2(button), GuiButtonFlags.Repeat))
        {
            value -= fast ? stepFast : step;
            changed = true;
        }

        SameLine(0, style.ItemInnerSpacing.X);
        if (ButtonEx("+", new Vector2(button), GuiButtonFlags.Repeat))
        {
            value += fast ? stepFast : step;
            changed = true;
        }

        var text = FindRenderedText(label);
        if (!text.IsEmpty)
        {
            SameLine(0, style.ItemInnerSpacing.X);
            AlignTextToFramePadding();
            TextUnformatted(text);
        }

        PopID();
        EndGroup();
        if (changed)
            context.LastItemStatus |= GuiItemStatusFlags.Edited;
        return changed;
    }

    private static bool ApplyParsedValue(GuiContext context, ref double value, bool isInteger)
    {
        if (!GuiFormat.TryParse(context.InputTextState.Span, out var parsed))
            return false;
        if (isInteger)
            parsed = double.Round(parsed);
        if (parsed == value)
            return false;
        value = parsed;
        return true;
    }
}
