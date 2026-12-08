// SPDX-License-Identifier: BSD-2-Clause
using System.Numerics;

namespace Fluxion.Gui;

/// <summary>
/// The drags, sliders and text fields for every number type: sbyte to ulong, Half, float, double, decimal and any other <see cref="INumber{TSelf}"/>.
/// The widgets work on doubles, so 64-bit integers above 2^53 lose their last digits while they are edited; results saturate at the type's range.
/// </summary>
public static partial class Gui
{
    /// <summary>A drag field for a number of any type; a range is only applied when <paramref name="min"/> is below <paramref name="max"/>.</summary>
    public static bool DragScalar<T>(string label, ref T value, float speed = 1, T min = default, T max = default, string? format = null, GuiSliderFlags flags = GuiSliderFlags.None)
        where T : unmanaged, INumber<T>
    {
        var scalar = double.CreateTruncating(value);
        return DragScalar(label, ref scalar, speed, double.CreateTruncating(min), double.CreateTruncating(max), format ?? DefaultFormatOf<T>(), flags, IsIntegerType<T>())
            && Store(ref value, scalar);
    }

    /// <summary>Drag fields for numbers of any type on one line.</summary>
    public static bool DragScalarN<T>(string label, Span<T> values, float speed = 1, T min = default, T max = default, string? format = null, GuiSliderFlags flags = GuiSliderFlags.None)
        where T : unmanaged, INumber<T>
    {
        if (!BeginMultiComponent(label, values.Length, out var widths))
            return false;
        var changed = false;
        for (var index = 0; index < values.Length; ++index)
        {
            BeginComponent(index, widths);
            changed |= DragScalar(string.Empty, ref values[index], speed, min, max, format, flags);
            PopID();
        }

        EndMultiComponent(label);
        return changed;
    }

    /// <summary>A slider for a number of any type between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public static bool SliderScalar<T>(string label, ref T value, T min, T max, string? format = null, GuiSliderFlags flags = GuiSliderFlags.None)
        where T : unmanaged, INumber<T>
    {
        var scalar = double.CreateTruncating(value);
        return SliderScalar(label, ref scalar, double.CreateTruncating(min), double.CreateTruncating(max), format ?? DefaultFormatOf<T>(), flags, IsIntegerType<T>())
            && Store(ref value, scalar);
    }

    /// <summary>Sliders for numbers of any type on one line.</summary>
    public static bool SliderScalarN<T>(string label, Span<T> values, T min, T max, string? format = null, GuiSliderFlags flags = GuiSliderFlags.None)
        where T : unmanaged, INumber<T>
    {
        if (!BeginMultiComponent(label, values.Length, out var widths))
            return false;
        var changed = false;
        for (var index = 0; index < values.Length; ++index)
        {
            BeginComponent(index, widths);
            changed |= SliderScalar(string.Empty, ref values[index], min, max, format, flags);
            PopID();
        }

        EndMultiComponent(label);
        return changed;
    }

    /// <summary>A vertical slider of <paramref name="size"/> for a number of any type; the top is <paramref name="max"/>.</summary>
    public static bool VSliderScalar<T>(string label, Vector2 size, ref T value, T min, T max, string? format = null, GuiSliderFlags flags = GuiSliderFlags.None)
        where T : unmanaged, INumber<T>
    {
        var scalar = double.CreateTruncating(value);
        return VSliderScalar(label, size, ref scalar, double.CreateTruncating(min), double.CreateTruncating(max), format ?? DefaultFormatOf<T>(), flags, IsIntegerType<T>())
            && Store(ref value, scalar);
    }

    /// <summary>A text field for a number of any type, with - and + buttons when <paramref name="step"/> is above 0; Ctrl makes them use <paramref name="stepFast"/>.</summary>
    public static bool InputScalar<T>(string label, ref T value, T step = default, T stepFast = default, string? format = null, GuiInputTextFlags flags = GuiInputTextFlags.None)
        where T : unmanaged, INumber<T>
    {
        var scalar = double.CreateTruncating(value);
        return InputScalar(label, ref scalar, double.CreateTruncating(step), double.CreateTruncating(stepFast), format ?? DefaultFormatOf<T>(), flags, IsIntegerType<T>())
            && Store(ref value, scalar);
    }

    /// <summary>Text fields for numbers of any type on one line.</summary>
    public static bool InputScalarN<T>(string label, Span<T> values, T step = default, T stepFast = default, string? format = null, GuiInputTextFlags flags = GuiInputTextFlags.None)
        where T : unmanaged, INumber<T>
    {
        if (!BeginMultiComponent(label, values.Length, out var widths))
            return false;
        var changed = false;
        for (var index = 0; index < values.Length; ++index)
        {
            BeginComponent(index, widths);
            changed |= InputScalar(string.Empty, ref values[index], step, stepFast, format, flags);
            PopID();
        }

        EndMultiComponent(label);
        return changed;
    }

    /// <summary>Text fields for two integers.</summary>
    public static bool InputInt2(string label, Span<int> values, GuiInputTextFlags flags = GuiInputTextFlags.None) => InputScalarN(label, values[..2], 0, 0, DefaultIntFormat, flags);

    /// <summary>Text fields for three integers.</summary>
    public static bool InputInt3(string label, Span<int> values, GuiInputTextFlags flags = GuiInputTextFlags.None) => InputScalarN(label, values[..ThreeComponents], 0, 0, DefaultIntFormat, flags);

    /// <summary>Text fields for four integers.</summary>
    public static bool InputInt4(string label, Span<int> values, GuiInputTextFlags flags = GuiInputTextFlags.None) => InputScalarN(label, values[..FourComponents], 0, 0, DefaultIntFormat, flags);

    /// <summary>Text fields for the components of a vector.</summary>
    public static bool InputFloat2(string label, ref Vector2 value, string format = DefaultFloatFormat, GuiInputTextFlags flags = GuiInputTextFlags.None)
    {
        Span<float> values = [value.X, value.Y];
        var changed = InputScalarN(label, values, 0, 0, format, flags);
        value = new Vector2(values[0], values[1]);
        return changed;
    }

    /// <summary>Text fields for the components of a vector.</summary>
    public static bool InputFloat4(string label, ref Vector4 value, string format = DefaultFloatFormat, GuiInputTextFlags flags = GuiInputTextFlags.None)
    {
        Span<float> values = [value.X, value.Y, value.Z, value.W];
        var changed = InputScalarN(label, values, 0, 0, format, flags);
        value = new Vector4(values[0], values[1], values[2], values[ThreeComponents]);
        return changed;
    }

    /// <summary>True for types without fractions, the integers.</summary>
    private static bool IsIntegerType<T>() where T : INumber<T> => T.IsInteger(T.CreateTruncating(Half));

    private static string DefaultFormatOf<T>() where T : INumber<T> => IsIntegerType<T>() ? DefaultIntFormat : DefaultFloatFormat;

    private static bool Store<T>(ref T value, double scalar) where T : INumber<T>
    {
        var stored = T.CreateSaturating(scalar);
        if (stored == value)
            return false;
        value = stored;
        return true;
    }
}
