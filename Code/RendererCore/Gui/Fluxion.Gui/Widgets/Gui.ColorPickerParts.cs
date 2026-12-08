// SPDX-License-Identifier: BSD-2-Clause
using System.Globalization;

namespace Fluxion.Gui;

public static partial class Gui
{
    private const int HueSegments = 6;
    private const int WheelSegments = 48;
    private const int QuadCornerCount = 4;
    private const int QuadIndexCount = 6;
    private const float MarkerRadiusInFrames = 0.27f;
    private const float WheelThicknessInFrames = 0.9f;
    private const float HueArrowSize = 4;
    private const int HexDigitsPerChannel = 2;
    private const int HexDigitsRgb = HexDigitsPerChannel * RgbChannels;
    private const int HexDigitsRgba = HexDigitsPerChannel * ColorChannels;
    private const char HexPrefix = '#';
    private const string HexByteFormat = "X2";
    private const byte CheckerDark = 128;
    private const byte CheckerLight = 204;

    private static bool SaturationValueSquare(GuiContext context, Vector2 origin, float size, float hue, ref float saturation, ref float value)
    {
        var rect = new GuiRect(origin, origin + new Vector2(size));
        SetCursorScreenPos(origin);
        InvisibleButton("sv", rect.Size);
        var changed = false;
        if (IsItemActive())
        {
            var mouse = context.IO.MousePos;
            saturation = float.Clamp((mouse.X - rect.Min.X) / size, 0, 1);
            value = 1 - float.Clamp((mouse.Y - rect.Min.Y) / size, 0, 1);
            changed = true;
        }

        DrawSaturationValueSquare(context, rect, hue, saturation, value);
        return changed;
    }

    private static void DrawSaturationValueSquare(GuiContext context, GuiRect rect, float hue, float saturation, float value)
    {
        var drawList = context.CurrentWindow!.DrawList;
        var white = GetColorU32(GuiColor.Unpack(GuiColor.White));
        var black = GetColorU32(GuiColor.Unpack(GuiColor.Black));
        var transparent = GuiColor.WithAlpha(black, 0);
        var pure = GetColorU32(MakePickerColor(hue, 1, 1, 1));
        drawList.AddRectFilledMultiColor(rect.Min, rect.Max, white, pure, pure, white);
        drawList.AddRectFilledMultiColor(rect.Min, rect.Max, transparent, transparent, black, black);
        var marker = new Vector2(float.Round(float.Lerp(rect.Min.X, rect.Max.X, saturation)), float.Round(float.Lerp(rect.Max.Y, rect.Min.Y, value)));
        DrawPickerMarker(context, marker, GetColorU32(MakePickerColor(hue, saturation, value, 1)));
    }

    private static void DrawPickerMarker(GuiContext context, Vector2 center, uint fill)
    {
        var drawList = context.CurrentWindow!.DrawList;
        var radius = float.Max(2, GetFrameHeight() * MarkerRadiusInFrames);
        drawList.AddCircleFilled(center, radius, fill);
        drawList.AddCircle(center, radius + 1, GetColorU32(GuiColor.Unpack(GuiColor.Black).WithAlpha(Half)));
        drawList.AddCircle(center, radius, GetColorU32(GuiColor.Unpack(GuiColor.White)));
    }

    private static bool HueBar(GuiContext context, Vector2 origin, float width, float height, ref float hue)
    {
        var rect = new GuiRect(origin, origin + new Vector2(width, height));
        SetCursorScreenPos(origin);
        InvisibleButton("hue", rect.Size);
        var changed = false;
        if (IsItemActive())
        {
            hue = float.Clamp((context.IO.MousePos.Y - rect.Min.Y) / height, 0, LargestHue);
            changed = true;
        }

        var drawList = context.CurrentWindow!.DrawList;
        for (var index = 0; index < HueSegments; ++index)
        {
            var top = GetColorU32(MakePickerColor((float)index / HueSegments, 1, 1, 1));
            var bottom = GetColorU32(MakePickerColor((float)(index + 1) / HueSegments % 1, 1, 1, 1));
            var y0 = float.Lerp(rect.Min.Y, rect.Max.Y, (float)index / HueSegments);
            var y1 = float.Lerp(rect.Min.Y, rect.Max.Y, (float)(index + 1) / HueSegments);
            drawList.AddRectFilledMultiColor(new Vector2(rect.Min.X, y0), new Vector2(rect.Max.X, y1), top, top, bottom, bottom);
        }

        DrawBarMarker(drawList, rect, float.Round(float.Lerp(rect.Min.Y, rect.Max.Y, hue)));
        return changed;
    }

    private static bool AlphaBar(GuiContext context, Vector2 origin, float width, float height, Vector4 opaque, ref float alpha)
    {
        var rect = new GuiRect(origin, origin + new Vector2(width, height));
        SetCursorScreenPos(origin);
        InvisibleButton("alpha", rect.Size);
        var changed = false;
        if (IsItemActive())
        {
            alpha = 1 - float.Clamp((context.IO.MousePos.Y - rect.Min.Y) / height, 0, 1);
            changed = true;
        }

        var drawList = context.CurrentWindow!.DrawList;
        RenderCheckerboard(drawList, rect, width * Half);
        var top = GetColorU32(opaque);
        var bottom = GuiColor.WithAlpha(top, 0);
        drawList.AddRectFilledMultiColor(rect.Min, rect.Max, top, top, bottom, bottom);
        DrawBarMarker(drawList, rect, float.Round(float.Lerp(rect.Max.Y, rect.Min.Y, alpha)));
        return changed;
    }

    private static void DrawBarMarker(GuiDrawList drawList, GuiRect rect, float markerY)
    {
        var white = GetColorU32(GuiColor.Unpack(GuiColor.White));
        drawList.AddLine(new Vector2(rect.Min.X, markerY), new Vector2(rect.Max.X, markerY), GetColorU32(GuiColor.Unpack(GuiColor.Black)), 2);
        drawList.AddTriangleFilled(new Vector2(rect.Min.X - 1, markerY - HueArrowSize), new Vector2(rect.Min.X + HueArrowSize, markerY), new Vector2(rect.Min.X - 1, markerY + HueArrowSize), white);
        drawList.AddTriangleFilled(new Vector2(rect.Max.X + 1, markerY - HueArrowSize), new Vector2(rect.Max.X + 1, markerY + HueArrowSize), new Vector2(rect.Max.X - HueArrowSize, markerY), white);
    }

    internal static void RenderCheckerboard(GuiDrawList drawList, GuiRect rect, float cell)
    {
        var dark = GetColorU32(GuiColor.FromBytes(CheckerDark, CheckerDark, CheckerDark));
        var light = GetColorU32(GuiColor.FromBytes(CheckerLight, CheckerLight, CheckerLight));
        drawList.AddRectFilled(rect.Min, rect.Max, light);
        cell = float.Max(1, float.Floor(cell));
        var row = 0;
        for (var cellY = rect.Min.Y; cellY < rect.Max.Y; cellY += cell, ++row)
        {
            for (var cellX = rect.Min.X + ((row & 1) * cell); cellX < rect.Max.X; cellX += cell * 2)
                drawList.AddRectFilled(new Vector2(cellX, cellY), new Vector2(float.Min(cellX + cell, rect.Max.X), float.Min(cellY + cell, rect.Max.Y)), dark);
        }
    }

    private static bool HueWheel(GuiContext context, Vector2 origin, float size, float thicknessBase, ref float hue, ref float saturation, ref float value)
    {
        var rect = new GuiRect(origin, origin + new Vector2(size));
        SetCursorScreenPos(origin);
        InvisibleButton("hsv", rect.Size);
        var center = rect.Center;
        var outer = size * Half;
        var inner = outer - (thicknessBase * WheelThicknessInFrames);
        var squareHalf = float.Floor(inner * float.Sqrt(Half)) - 1;
        var square = new GuiRect(center - new Vector2(squareHalf), center + new Vector2(squareHalf));
        var mouse = context.IO.MousePos;
        if (IsItemActivated())
            context.ColorPickerDragHue = (mouse - center).Length() >= inner;
        var changed = false;
        if (IsItemActive())
        {
            if (context.ColorPickerDragHue)
            {
                var angle = float.Atan2(mouse.Y - center.Y, mouse.X - center.X) / float.Tau;
                hue = float.Clamp(angle < 0 ? angle + 1 : angle, 0, LargestHue);
            }
            else
            {
                saturation = float.Clamp((mouse.X - square.Min.X) / square.Width, 0, 1);
                value = 1 - float.Clamp((mouse.Y - square.Min.Y) / square.Height, 0, 1);
            }

            changed = true;
        }

        DrawHueRing(context, center, inner, outer);
        var angleMarker = hue * float.Tau;
        var direction = new Vector2(float.Cos(angleMarker), float.Sin(angleMarker));
        DrawPickerMarker(context, center + (direction * ((inner + outer) * Half)), GetColorU32(MakePickerColor(hue, 1, 1, 1)));
        DrawSaturationValueSquare(context, square, hue, saturation, value);
        return changed;
    }

    private static void DrawHueRing(GuiContext context, Vector2 center, float inner, float outer)
    {
        var drawList = context.CurrentWindow!.DrawList;
        var uv = drawList.SharedData.TexUvWhitePixel;
        for (var segment = 0; segment < WheelSegments; ++segment)
        {
            var t0 = (float)segment / WheelSegments;
            var t1 = (float)(segment + 1) / WheelSegments;
            var d0 = new Vector2(float.Cos(t0 * float.Tau), float.Sin(t0 * float.Tau));
            var d1 = new Vector2(float.Cos(t1 * float.Tau), float.Sin(t1 * float.Tau));
            var c0 = GetColorU32(MakePickerColor(t0, 1, 1, 1));
            var c1 = GetColorU32(MakePickerColor(t1 % 1, 1, 1, 1));
            var first = drawList.PrimReserve(QuadIndexCount, QuadCornerCount, out var indices, out var vertices);
            vertices[0] = new GuiDrawVert(center + (d0 * outer), uv, c0);
            vertices[1] = new GuiDrawVert(center + (d1 * outer), uv, c1);
            vertices[2] = new GuiDrawVert(center + (d1 * inner), uv, c1);
            vertices[QuadCornerCount - 1] = new GuiDrawVert(center + (d0 * inner), uv, c0);
            GuiDrawList.WriteQuad(indices, first, first + 1, first + 2, first + QuadCornerCount - 1);
        }
    }

    internal static int FormatColorHex(Span<char> destination, Vector4 color, bool withAlpha)
    {
        var colorBytes = new GuiColorBytes(color);
        destination[0] = HexPrefix;
        var written = 1;
        Span<byte> channels = [colorBytes.Red, colorBytes.Green, colorBytes.Blue, colorBytes.Alpha];
        var count = withAlpha ? ColorChannels : RgbChannels;
        for (var index = 0; index < count; ++index)
        {
            channels[index].TryFormat(destination[written..], out var length, HexByteFormat, CultureInfo.InvariantCulture);
            written += length;
        }

        return written;
    }

    internal static bool TryParseColorHex(ReadOnlySpan<char> text, out Vector4 color)
    {
        color = default;
        text = text.Trim();
        if (!text.IsEmpty && text[0] == HexPrefix)
            text = text[1..];
        if (text.Length != HexDigitsRgb && text.Length != HexDigitsRgba)
            return false;
        Span<byte> channels = [0, 0, 0, byte.MaxValue];
        for (var index = 0; index < text.Length / HexDigitsPerChannel; ++index)
        {
            if (!byte.TryParse(text.Slice(index * HexDigitsPerChannel, HexDigitsPerChannel), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out channels[index]))
                return false;
        }

        color = GuiColor.FromBytes(channels[0], channels[1], channels[2], channels[RgbChannels]);
        return true;
    }
}
