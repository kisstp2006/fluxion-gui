// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Colors as the UI keeps them, the way Dear ImGui does: a <see cref="Vector4"/> of red, green, blue and alpha from 0 to 1 in sRGB, and
/// packed for <see cref="GuiDrawVert.Col"/> as four bytes, red in the lowest.
/// </summary>
public static class GuiColor
{
    /// <summary>Opaque white.</summary>
    public const uint White = uint.MaxValue;

    /// <summary>Opaque black.</summary>
    public const uint Black = AlphaMask;

    /// <summary>Transparent black.</summary>
    public const uint Transparent = 0;

    /// <summary>The bits of the alpha channel.</summary>
    public const uint AlphaMask = 0xFF000000;

    private const int GreenShift = 8;
    private const int BlueShift = 16;
    private const int AlphaShift = 24;
    private const float ByteMax = byte.MaxValue;
    private const float HueFullTurn = 360;
    private const float HueSector = 60;
    private const int HueSectorCount = 6;

    /// <summary>Packs bytes.</summary>
    public static uint Pack(byte red, byte green, byte blue, byte alpha = byte.MaxValue)
        => red | ((uint)green << GreenShift) | ((uint)blue << BlueShift) | ((uint)alpha << AlphaShift);

    /// <summary>Packs a color, each channel held to 0 to 1.</summary>
    public static uint Pack(Vector4 color) => Pack(ToByte(color.X), ToByte(color.Y), ToByte(color.Z), ToByte(color.W));

    /// <summary>Unpacks a packed color.</summary>
    public static Vector4 Unpack(uint color) => FromBytes((byte)color, (byte)(color >> GreenShift), (byte)(color >> BlueShift), (byte)(color >> AlphaShift));

    /// <summary>A color from bytes.</summary>
    public static Vector4 FromBytes(byte red, byte green, byte blue, byte alpha = byte.MaxValue)
        => new Vector4(red, green, blue, alpha) / ByteMax;

    /// <summary>The color with another alpha.</summary>
    public static Vector4 WithAlpha(this Vector4 color, float alpha) => color with { W = alpha };

    /// <summary>An opaque color from hue in degrees, saturation and value.</summary>
    public static Vector4 FromHsv(float hue, float saturation, float value)
    {
        var sector = WrapHue(hue) / HueSector;
        var chroma = value * saturation;
        var second = chroma * (1 - float.Abs((sector % 2) - 1));
        var (red, green, blue) = (int)sector switch
        {
            0 => (chroma, second, 0f),
            1 => (second, chroma, 0f),
            2 => (0f, chroma, second),
            3 => (0f, second, chroma),
            4 => (second, 0f, chroma),
            _ => (chroma, 0f, second),
        };
        var offset = value - chroma;
        return new Vector4(red + offset, green + offset, blue + offset, 1);
    }

    /// <summary>The hue in degrees, the saturation and the value of a color.</summary>
    public static void ToHsv(Vector4 color, out float hue, out float saturation, out float value)
    {
        var (red, green, blue) = (color.X, color.Y, color.Z);
        value = float.Max(red, float.Max(green, blue));
        var chroma = value - float.Min(red, float.Min(green, blue));
        saturation = value > 0 ? chroma / value : 0;
        if (chroma <= 0)
        {
            hue = 0;
            return;
        }
        const int greenSector = 2;
        const int blueSector = 4;
        var sector = value == red ? ((green - blue) / chroma) % HueSectorCount
            : value == green ? ((blue - red) / chroma) + greenSector
            : ((red - green) / chroma) + blueSector;
        hue = WrapHue(sector * HueSector);
    }

    /// <summary>The alpha byte.</summary>
    public static byte GetAlpha(uint color) => (byte)(color >> AlphaShift);

    /// <summary>The color with its alpha multiplied by the factor.</summary>
    public static uint MultiplyAlpha(uint color, float factor)
    {
        if (factor >= 1)
            return color;
        var alpha = (uint)float.Clamp(float.Round(GetAlpha(color) * factor), 0, ByteMax);
        return (color & ~AlphaMask) | (alpha << AlphaShift);
    }

    /// <summary>The color with another alpha byte.</summary>
    public static uint WithAlpha(uint color, byte alpha) => (color & ~AlphaMask) | ((uint)alpha << AlphaShift);

    /// <summary>A channel from 0 to 1 as a byte, held to the range.</summary>
    internal static byte ToByte(float channel) => (byte)float.Round(float.Clamp(channel, 0, 1) * ByteMax);

    private static float WrapHue(float hue) => hue - (HueFullTurn * float.Floor(hue / HueFullTurn));
}

/// <summary>A color as four bytes, the way hexadecimal text and the integer inputs of the color editor show it.</summary>
public struct GuiColorBytes(byte red, byte green, byte blue, byte alpha = byte.MaxValue) : IEquatable<GuiColorBytes>
{
    /// <summary>Red.</summary>
    public byte Red = red;

    /// <summary>Green.</summary>
    public byte Green = green;

    /// <summary>Blue.</summary>
    public byte Blue = blue;

    /// <summary>Alpha.</summary>
    public byte Alpha = alpha;

    /// <summary>A color's bytes, each channel held to 0 to 1.</summary>
    public GuiColorBytes(Vector4 color)
        : this(GuiColor.ToByte(color.X), GuiColor.ToByte(color.Y), GuiColor.ToByte(color.Z), GuiColor.ToByte(color.W))
    {
    }

    /// <summary>The color as the UI keeps it.</summary>
    public readonly Vector4 ToVector4() => GuiColor.FromBytes(Red, Green, Blue, Alpha);

    /// <inheritdoc/>
    public readonly bool Equals(GuiColorBytes other) => Red == other.Red && Green == other.Green && Blue == other.Blue && Alpha == other.Alpha;

    /// <inheritdoc/>
    public override readonly bool Equals(object? obj) => obj is GuiColorBytes other && Equals(other);

    /// <inheritdoc/>
    public override readonly int GetHashCode() => HashCode.Combine(Red, Green, Blue, Alpha);
}
