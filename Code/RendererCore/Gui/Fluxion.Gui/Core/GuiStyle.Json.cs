// SPDX-License-Identifier: BSD-2-Clause
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Fluxion.Gui;

/// <summary>
/// Themes as JSON: an object "Style" with the sizes and switches by their names in this class, and an object "Colors" with the colors by their
/// names in <see cref="GuiCol"/> as "#RRGGBBAA". Reading takes the values it finds and keeps the others, so a theme can hold only some of them.
/// </summary>
public sealed partial class GuiStyle
{
    private const string StyleProperty = "Style";
    private const string ColorsProperty = "Colors";
    private const int ColorChannels = 4;
    private const int HexDigitsRgb = 6;
    private const int HexDigitsRgba = 8;
    private const int BitsPerByte = 8;
    private const int HexDigitsPerByte = 2;
    private const int RedShift = 24;
    private const int GreenShift = 16;
    private const int BlueShift = 8;
    private const char HexPrefix = '#';
    private const string HexByteFormat = "X2";

    private static readonly string[] s_colorNames = CreateColorNames();

    /// <summary>The names of the colors, indexed by <see cref="GuiCol"/>.</summary>
    internal static ReadOnlySpan<string> ColorNames => s_colorNames;

    /// <summary>Writes the style as indented JSON.</summary>
    public string ToJson()
    {
        using var stream = new MemoryStream();
        WriteJson(stream);
        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
    }

    /// <summary>Writes the style as indented JSON into a file.</summary>
    public void SaveJsonFile(string path)
    {
        using var stream = File.Create(path);
        WriteJson(stream);
    }

    /// <summary>
    /// Takes the values a JSON theme holds; throws a <see cref="JsonException"/> when it is not JSON or a value has the wrong type, and then the
    /// style stays as it was.
    /// </summary>
    public void LoadJson(string json)
    {
        using var document = JsonDocument.Parse(json);
        Load(document.RootElement);
    }

    /// <summary>Takes the values of a JSON theme file, see <see cref="LoadJson"/>.</summary>
    public void LoadJsonFile(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(path));
        Load(document.RootElement);
    }

    private void Load(JsonElement root)
    {
        var loaded = new GuiStyle();
        loaded.CopyFrom(this);
        loaded.ReadJson(root);
        CopyFrom(loaded);
    }

    private void WriteJson(Stream stream)
    {
        using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
        writer.WriteStartObject();
        writer.WriteStartObject(StyleProperty);
        var visitor = new JsonWriteVisitor(writer);
        Visit(ref visitor);
        writer.WriteEndObject();
        writer.WriteStartObject(ColorsProperty);
        Span<char> hex = stackalloc char[1 + HexDigitsRgba];
        for (var index = 0; index < Colors.Length; ++index)
            writer.WriteString(s_colorNames[index], FormatHex(Colors[index], hex));
        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    private void ReadJson(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("A theme is a JSON object.");
        if (root.TryGetProperty(StyleProperty, out var values))
        {
            RequireKind(StyleProperty, values, JsonValueKind.Object);
            var visitor = new JsonReadVisitor(values);
            Visit(ref visitor);
        }

        if (!root.TryGetProperty(ColorsProperty, out var colors))
            return;
        RequireKind(ColorsProperty, colors, JsonValueKind.Object);
        for (var index = 0; index < Colors.Length; ++index)
        {
            if (colors.TryGetProperty(s_colorNames[index], out var color))
                Colors[index] = ReadColor(s_colorNames[index], color);
        }
    }

    private static ReadOnlySpan<char> FormatHex(Vector4 color, Span<char> hex)
    {
        var packed = GuiColor.Pack(color);
        hex[0] = HexPrefix;
        for (var channel = 0; channel < ColorChannels; ++channel)
            ((byte)(packed >> (channel * BitsPerByte))).TryFormat(hex[(1 + (channel * HexDigitsPerByte))..], out _, HexByteFormat, CultureInfo.InvariantCulture);
        return hex;
    }

    private static Vector4 ReadColor(string name, JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array && element.GetArrayLength() == ColorChannels)
            return new Vector4(ReadFloat(name, element[0]), ReadFloat(name, element[1]), ReadFloat(name, element[2]), ReadFloat(name, element[ColorChannels - 1]));
        var text = element.ValueKind == JsonValueKind.String ? element.GetString().AsSpan() : default;
        if (text.Length < 1 || text[0] != HexPrefix || (text.Length - 1 != HexDigitsRgb && text.Length - 1 != HexDigitsRgba)
            || !uint.TryParse(text[1..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            throw new JsonException($"The color {name} is neither \"#RRGGBBAA\", \"#RRGGBB\" nor [red, green, blue, alpha].");
        }

        if (text.Length - 1 == HexDigitsRgb)
            value = (value << BitsPerByte) | byte.MaxValue;
        return GuiColor.FromBytes((byte)(value >> RedShift), (byte)(value >> GreenShift), (byte)(value >> BlueShift), (byte)value);
    }

    private static float ReadFloat(string name, JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Number)
            throw new JsonException($"The style value {name} needs a number.");
        return element.GetSingle();
    }

    private static void RequireKind(string name, JsonElement element, JsonValueKind kind)
    {
        if (element.ValueKind != kind)
            throw new JsonException($"The theme's {name} is not a JSON {kind}.");
    }

    private static string[] CreateColorNames()
    {
        var names = new string[(int)GuiCol.Count];
        for (var index = 0; index < names.Length; ++index)
            names[index] = Enum.GetName((GuiCol)index) ?? index.ToString(CultureInfo.InvariantCulture);
        return names;
    }

    /// <summary>Writes each value under its name; enums as the label of their value, flags as a list of labels, or as a number when a label is missing.</summary>
    private readonly struct JsonWriteVisitor(Utf8JsonWriter writer) : IGuiStyleVisitor
    {
        public void Section(string title)
        {
        }

        public void Float(string name, ref float value, float min, float max, string format) => writer.WriteNumber(name, value);

        public void Vector(string name, ref Vector2 value, float min, float max, string format)
        {
            writer.WriteStartArray(name);
            writer.WriteNumberValue(value.X);
            writer.WriteNumberValue(value.Y);
            writer.WriteEndArray();
        }

        public void Bool(string name, ref bool value) => writer.WriteBoolean(name, value);

        public void Enum(string name, ref int value, string[] labels, int[] values, bool isFlags)
        {
            if (!isFlags)
            {
                var index = Array.IndexOf(values, value);
                if (index >= 0)
                    writer.WriteString(name, labels[index]);
                else
                    writer.WriteNumber(name, value);
                return;
            }

            var covered = 0;
            foreach (var flag in values)
                covered |= value & flag;
            if (covered != value)
            {
                writer.WriteNumber(name, value);
                return;
            }

            writer.WriteStartArray(name);
            for (var index = 0; index < values.Length; ++index)
            {
                if ((value & values[index]) != 0)
                    writer.WriteStringValue(labels[index]);
            }

            writer.WriteEndArray();
        }
    }

    /// <summary>Takes each value the JSON object has under its name and keeps the others.</summary>
    private readonly struct JsonReadVisitor(JsonElement properties) : IGuiStyleVisitor
    {
        public void Section(string title)
        {
        }

        public void Float(string name, ref float value, float min, float max, string format)
        {
            if (properties.TryGetProperty(name, out var element))
                value = ReadFloat(name, element);
        }

        public void Vector(string name, ref Vector2 value, float min, float max, string format)
        {
            if (!properties.TryGetProperty(name, out var element))
                return;
            if (element.ValueKind == JsonValueKind.Number)
                value = new Vector2(element.GetSingle());
            else if (element.ValueKind == JsonValueKind.Array && element.GetArrayLength() == 2)
                value = new Vector2(ReadFloat(name, element[0]), ReadFloat(name, element[1]));
            else
                throw new JsonException($"The style value {name} needs [x, y] or a number.");
        }

        public void Bool(string name, ref bool value)
        {
            if (!properties.TryGetProperty(name, out var element))
                return;
            if (element.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                throw new JsonException($"The style value {name} needs true or false.");
            value = element.GetBoolean();
        }

        public void Enum(string name, ref int value, string[] labels, int[] values, bool isFlags)
        {
            if (!properties.TryGetProperty(name, out var element))
                return;
            if (element.ValueKind == JsonValueKind.Number)
            {
                value = element.GetInt32();
                return;
            }

            if (element.ValueKind == JsonValueKind.String && !isFlags)
            {
                value = values[FindLabel(name, element, labels)];
                return;
            }

            if (element.ValueKind != JsonValueKind.Array || !isFlags)
                throw new JsonException($"The style value {name} needs one of: {string.Join(", ", labels)}.");
            var combined = 0;
            foreach (var flag in element.EnumerateArray())
                combined |= values[FindLabel(name, flag, labels)];
            value = combined;
        }

        private static int FindLabel(string name, JsonElement element, string[] labels)
        {
            var index = element.ValueKind == JsonValueKind.String ? Array.IndexOf(labels, element.GetString()) : -1;
            return index >= 0 ? index : throw new JsonException($"The style value {name} needs one of: {string.Join(", ", labels)}.");
        }
    }
}
