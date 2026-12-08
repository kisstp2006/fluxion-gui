// SPDX-License-Identifier: BSD-2-Clause
using System.Globalization;

namespace Fluxion.Gui;

/// <summary>
/// Formats numbers with printf style formats like the ones of Dear ImGui: text with one placeholder "%d", "%i", "%u", "%x", "%X", "%f", "%e"
/// or "%g" with an optional width and precision, such as "%.3f" or "Count: %4d"; "%%" is a percent sign.
/// </summary>
public static class GuiFormat
{
    private const int DefaultFloatPrecision = 6;
    private const int MaxPrecision = 9;
    private const int Base = 10;

    private static readonly string[] s_fixed = ["F0", "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9"];
    private static readonly string[] s_exponent = ["E0", "E1", "E2", "E3", "E4", "E5", "E6", "E7", "E8", "E9"];

    /// <summary>Writes the value with the format into <paramref name="destination"/> and returns the number of characters.</summary>
    public static int Format(Span<char> destination, ReadOnlySpan<char> format, double value)
    {
        var length = 0;
        var index = 0;
        while (index < format.Length && length < destination.Length)
        {
            var character = format[index++];
            if (character != '%')
            {
                destination[length++] = character;
                continue;
            }

            if (index < format.Length && format[index] == '%')
            {
                destination[length++] = '%';
                ++index;
                continue;
            }

            index = ParseSpecifier(format, index, out var width, out var precision, out var type, out var zeroPad);
            length += FormatNumber(destination[length..], value, width, precision, type, zeroPad);
        }

        return length;
    }

    /// <summary>Writes only the number of the format, without its other text and padding, as a text field to type the value into shows it.</summary>
    public static int FormatNumberOnly(Span<char> destination, ReadOnlySpan<char> format, double value)
    {
        var start = FindSpecifier(format);
        if (start < 0)
            return FormatNumber(destination, value, 0, DefaultFloatPrecision, 'f', false);
        ParseSpecifier(format, start, out _, out var precision, out var type, out _);
        return FormatNumber(destination, value, 0, precision, type, false);
    }

    /// <summary>The number of decimals that the format shows; 0 for integer formats.</summary>
    public static int GetPrecision(ReadOnlySpan<char> format)
    {
        var start = FindSpecifier(format);
        if (start < 0)
            return DefaultFloatPrecision;
        ParseSpecifier(format, start, out _, out var precision, out var type, out _);
        return type is 'f' or 'F' or 'e' or 'E' or 'g' or 'G' ? (precision >= 0 ? precision : DefaultFloatPrecision) : 0;
    }

    /// <summary>The value rounded to the precision of the format.</summary>
    public static double RoundToFormat(ReadOnlySpan<char> format, double value)
    {
        var precision = int.Min(GetPrecision(format), MaxPrecision);
        return double.Round(value, precision, MidpointRounding.AwayFromZero);
    }

    /// <summary>Parses a number, also with a leading '+' and with an exponent.</summary>
    public static bool TryParse(ReadOnlySpan<char> text, out double value) =>
        double.TryParse(text.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value);

    private static int FindSpecifier(ReadOnlySpan<char> format)
    {
        for (var index = 0; index < format.Length - 1; ++index)
        {
            if (format[index] != '%')
                continue;
            if (format[index + 1] == '%')
            {
                ++index;
                continue;
            }

            return index + 1;
        }

        return -1;
    }

    private static int ParseSpecifier(ReadOnlySpan<char> format, int index, out int width, out int precision, out char type, out bool zeroPad)
    {
        (width, precision, type, zeroPad) = (0, -1, 'f', false);
        while (index < format.Length && format[index] is '-' or '+' or ' ' or '#' or '0' or '\'')
            zeroPad |= format[index++] == '0';
        while (index < format.Length && char.IsAsciiDigit(format[index]))
            width = (width * Base) + (format[index++] - '0');
        if (index < format.Length && format[index] == '.')
        {
            precision = 0;
            ++index;
            while (index < format.Length && char.IsAsciiDigit(format[index]))
                precision = (precision * Base) + (format[index++] - '0');
        }

        while (index < format.Length && format[index] is 'l' or 'h' or 'z' or 'j' or 't' or 'L')
            ++index;
        if (index < format.Length)
            type = format[index++];
        return index;
    }

    private static int FormatNumber(Span<char> destination, double value, int width, int precision, char type, bool zeroPad)
    {
        var provider = CultureInfo.InvariantCulture;
        int written;
        var success = type switch
        {
            'd' or 'i' or 'u' => ((long)double.Round(value)).TryFormat(destination, out written, default, provider),
            'x' => ((long)double.Round(value)).TryFormat(destination, out written, "x", provider),
            'X' => ((long)double.Round(value)).TryFormat(destination, out written, "X", provider),
            'e' or 'E' => value.TryFormat(destination, out written, s_exponent[int.Clamp(precision < 0 ? DefaultFloatPrecision : precision, 0, MaxPrecision)], provider),
            'g' or 'G' => value.TryFormat(destination, out written, default, provider),
            _ => value.TryFormat(destination, out written, s_fixed[int.Clamp(precision < 0 ? DefaultFloatPrecision : precision, 0, MaxPrecision)], provider),
        };
        if (!success)
            return 0;
        if (written >= width || width > destination.Length)
            return written;
        var padding = width - written;
        destination[..written].CopyTo(destination[padding..]);
        destination[..padding].Fill(zeroPad ? '0' : ' ');
        return width;
    }
}
