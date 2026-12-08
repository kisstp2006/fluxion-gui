// SPDX-License-Identifier: BSD-2-Clause
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Fluxion.Gui;

/// <summary>
/// Formats an interpolated string into a buffer of the current context without allocating, for <see cref="Gui.Text(ref GuiTextHandler)"/> and
/// the other text functions: <c>Gui.Text($"{fps:F1} fps")</c>. Numbers are formatted with the invariant culture.
/// </summary>
[InterpolatedStringHandler]
public ref struct GuiTextHandler
{
    private const int MinimumSpace = 32;
    private const int CharactersPerHole = 8;

    private readonly GuiList<char> _buffer;

    /// <summary>Starts formatting into the buffer of the current context.</summary>
    public GuiTextHandler(int literalLength, int formattedCount)
    {
        _buffer = Gui.Context.TextScratch;
        _buffer.Clear();
        _buffer.Reserve(literalLength + (formattedCount * CharactersPerHole));
    }

    /// <summary>The formatted text.</summary>
    public readonly ReadOnlySpan<char> Text => _buffer.AsSpan();

    /// <summary>Appends a literal part.</summary>
    public readonly void AppendLiteral(string value) => _buffer.AddRange(value);

    /// <summary>Appends characters.</summary>
    public readonly void AppendFormatted(ReadOnlySpan<char> value) => _buffer.AddRange(value);

    /// <summary>Appends a string.</summary>
    public readonly void AppendFormatted(string? value)
    {
        if (value is not null)
            _buffer.AddRange(value);
    }

    /// <summary>Appends an integer.</summary>
    public readonly void AppendFormatted(int value, string? format = null) => AppendNumber(value, format);

    /// <summary>Appends an unsigned integer.</summary>
    public readonly void AppendFormatted(uint value, string? format = null) => AppendNumber(value, format);

    /// <summary>Appends a long integer.</summary>
    public readonly void AppendFormatted(long value, string? format = null) => AppendNumber(value, format);

    /// <summary>Appends an unsigned long integer.</summary>
    public readonly void AppendFormatted(ulong value, string? format = null) => AppendNumber(value, format);

    /// <summary>Appends a byte.</summary>
    public readonly void AppendFormatted(byte value, string? format = null) => AppendNumber(value, format);

    /// <summary>Appends a float.</summary>
    public readonly void AppendFormatted(float value, string? format = null) => AppendNumber(value, format);

    /// <summary>Appends a double.</summary>
    public readonly void AppendFormatted(double value, string? format = null) => AppendNumber(value, format);

    /// <summary>Appends "True" or "False".</summary>
    public readonly void AppendFormatted(bool value) => AppendLiteral(value ? bool.TrueString : bool.FalseString);

    /// <summary>Appends a value; types without their own overload are converted with ToString.</summary>
    public readonly void AppendFormatted<T>(T value, string? format = null)
    {
        if (value is ISpanFormattable formattable)
            AppendNumber(formattable, format);
        else if (value is not null)
            AppendFormatted(value.ToString());
    }

    private readonly void AppendNumber<T>(T value, string? format)
        where T : ISpanFormattable
    {
        while (true)
        {
            var start = _buffer.Count;
            if (_buffer.Capacity - start < MinimumSpace)
                _buffer.Reserve(int.Max(_buffer.Capacity * 2, start + MinimumSpace));
            _buffer.SetCount(_buffer.Capacity);
            var done = value.TryFormat(_buffer.AsSpan()[start..], out var written, format, CultureInfo.InvariantCulture);
            _buffer.SetCount(start + (done ? written : 0));
            if (done)
                return;
            _buffer.Reserve(_buffer.Capacity * 2);
        }
    }
}
