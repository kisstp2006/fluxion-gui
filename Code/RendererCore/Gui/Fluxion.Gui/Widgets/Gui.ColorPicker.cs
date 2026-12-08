// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float HueTurn = 360;
    private const float LargestHue = 0.9999f;
    private const float PercentScale = 100;
    private const float SidePreviewHeightInFrames = 2;
    private const string PickerPopupId = "picker";
    private const GuiColorEditFlags PickerTypeMask = GuiColorEditFlags.PickerHueBar | GuiColorEditFlags.PickerHueWheel;
    private const GuiColorEditFlags DisplayMask = GuiColorEditFlags.DisplayRGB | GuiColorEditFlags.DisplayHSV | GuiColorEditFlags.DisplayHex;

    private static readonly string[] s_hsvFormats = ["H:%3d", "S:%3d", "V:%3d"];
    private static readonly float[] s_hsvMaxima = [HueTurn, PercentScale, PercentScale];

    /// <summary>A color picker for red, green and blue: a saturation and value square with a hue bar or wheel, fields and previews; returns true when the color changed.</summary>
    public static bool ColorPicker3(string label, ref Vector4 color, GuiColorEditFlags flags = GuiColorEditFlags.None) =>
        ColorPicker4(label, ref color, flags | GuiColorEditFlags.NoAlpha);

    /// <summary>
    /// A color picker with an alpha bar: a saturation and value square with a hue bar or, with <see cref="GuiColorEditFlags.PickerHueWheel"/>, a hue wheel around it,
    /// fields for red, green and blue, for hue, saturation and value and for the hexadecimal code, and previews of the current and the original color, where
    /// clicking the original one restores it. Right clicking the picker chooses the hue bar or the wheel. Returns true when the color changed.
    /// </summary>
    public static bool ColorPicker4(string label, ref Vector4 color, GuiColorEditFlags flags = GuiColorEditFlags.None, Vector4? referenceColor = null)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(label);
        PushID(label);
        BeginGroup();
        if ((flags & PickerTypeMask) == 0)
            flags |= context.ColorPickerOptions & PickerTypeMask;
        var hasAlpha = (flags & GuiColorEditFlags.NoAlpha) == 0;
        var bars = GetFrameHeight();
        var width = CalcItemWidth();
        context.NextItemData.HasWidth = false;
        var square = float.Max(bars, width - ((hasAlpha ? 2 : 1) * (bars + style.ItemInnerSpacing.X)));
        var origin = window.DC.CursorPos;
        GetPickerHsv(context, color, out var hue, out var saturation, out var value);
        var alpha = color.W;
        var changed = (flags & GuiColorEditFlags.PickerHueWheel) != 0
            ? HueWheel(context, origin, square + bars + style.ItemInnerSpacing.X, bars, ref hue, ref saturation, ref value)
            : SaturationValueSquare(context, origin, square, hue, ref saturation, ref value) | HueBar(context, new Vector2(origin.X + square + style.ItemInnerSpacing.X, origin.Y), bars, square, ref hue);
        if (hasAlpha)
            changed |= AlphaBar(context, new Vector2(origin.X + square + bars + (style.ItemInnerSpacing.X * 2), origin.Y), bars, square, MakePickerColor(hue, saturation, value, 1), ref alpha);
        if ((flags & GuiColorEditFlags.NoOptions) == 0)
            PickerOptionsPopup(context, new GuiRect(origin, origin + new Vector2(width, square)));
        if (changed)
        {
            color = MakePickerColor(hue, saturation, value, hasAlpha ? alpha : color.W);
            RememberPickerHsv(context, color, hue, saturation);
        }

        SetCursorScreenPos(new Vector2(origin.X, origin.Y + square + style.ItemSpacing.Y));
        var fieldsChanged = (flags & GuiColorEditFlags.NoInputs) == 0 && PickerInputs(context, ref color, flags, width);
        fieldsChanged |= (flags & GuiColorEditFlags.NoSidePreview) == 0
            && PickerSidePreview(context, new Vector2(origin.X + width + style.ItemInnerSpacing.X, origin.Y), label, ref color, flags, referenceColor);
        if (fieldsChanged)
            RememberPickerHsv(context, color);
        changed |= fieldsChanged;
        EndGroup();
        PopID();
        if (changed)
            MarkItemEdited(id);

        return changed;
    }

    private static void GetPickerHsv(GuiContext context, Vector4 color, out float hue, out float saturation, out float value)
    {
        GuiColor.ToHsv(color, out hue, out saturation, out value);
        hue /= HueTurn;
        if (color.WithAlpha(1) != context.ColorPickerLastColor.WithAlpha(1))
            return;
        if (saturation == 0 || value == 0)
            hue = context.ColorPickerLastHue;
        if (value == 0)
            saturation = context.ColorPickerLastSaturation;
    }

    private static void RememberPickerHsv(GuiContext context, Vector4 color)
    {
        GuiColor.ToHsv(color, out var hue, out var saturation, out var value);
        hue = saturation == 0 || value == 0 ? context.ColorPickerLastHue : hue / HueTurn;
        saturation = value == 0 ? context.ColorPickerLastSaturation : saturation;
        RememberPickerHsv(context, color, hue, saturation);
    }

    private static void RememberPickerHsv(GuiContext context, Vector4 color, float hue, float saturation) =>
        (context.ColorPickerLastColor, context.ColorPickerLastHue, context.ColorPickerLastSaturation) = (color, hue, saturation);

    private static Vector4 MakePickerColor(float hue, float saturation, float value, float alpha) =>
        GuiColor.FromHsv(float.Clamp(hue, 0, LargestHue) * HueTurn, float.Clamp(saturation, 0, 1), float.Clamp(value, 0, 1)).WithAlpha(alpha);

    private static void PickerOptionsPopup(GuiContext context, GuiRect area)
    {
        if (IsMouseHoveringRect(area.Min, area.Max) && IsMouseReleased(GuiMouseButton.Right) && IsWindowHovered(GuiHoveredFlags.ChildWindows))
            OpenPopup("context");
        if (!BeginPopup("context"))
            return;
        if (MenuItem("Hue bar", null, (context.ColorPickerOptions & GuiColorEditFlags.PickerHueBar) != 0))
            context.ColorPickerOptions = (context.ColorPickerOptions & ~PickerTypeMask) | GuiColorEditFlags.PickerHueBar;
        if (MenuItem("Hue wheel", null, (context.ColorPickerOptions & GuiColorEditFlags.PickerHueWheel) != 0))
            context.ColorPickerOptions = (context.ColorPickerOptions & ~PickerTypeMask) | GuiColorEditFlags.PickerHueWheel;
        EndPopup();
    }

    private static bool PickerInputs(GuiContext context, ref Vector4 color, GuiColorEditFlags flags, float width)
    {
        var display = (flags & DisplayMask) == 0 ? DisplayMask : flags & DisplayMask;
        var changed = false;
        var fieldFlags = (flags & GuiColorEditFlags.NoAlpha) | GuiColorEditFlags.NoPicker | GuiColorEditFlags.NoSmallPreview | GuiColorEditFlags.NoLabel | GuiColorEditFlags.NoOptions;
        if ((display & GuiColorEditFlags.DisplayRGB) != 0)
        {
            SetNextItemWidth(width);
            changed |= ColorEdit4("##rgb", ref color, fieldFlags);
        }

        if ((display & GuiColorEditFlags.DisplayHSV) != 0)
            changed |= PickerHsvInputs(context, ref color, width);
        if ((display & GuiColorEditFlags.DisplayHex) != 0)
            changed |= PickerHexInput(context, ref color, flags, width);
        return changed;
    }

    private static bool PickerHsvInputs(GuiContext context, ref Vector4 color, float width)
    {
        var style = context.Style;
        GetPickerHsv(context, color, out var hue, out var saturation, out var value);
        Span<float> values = [hue * HueTurn, saturation * PercentScale, value * PercentScale];
        var one = float.Max(1, float.Floor((width - (style.ItemInnerSpacing.X * (RgbChannels - 1))) / RgbChannels));
        var last = float.Max(1, float.Floor(width - ((one + style.ItemInnerSpacing.X) * (RgbChannels - 1))));
        var changed = false;
        PushID("##hsv");
        for (var index = 0; index < RgbChannels; ++index)
        {
            if (index > 0)
                SameLine(0, style.ItemInnerSpacing.X);
            PushID(index);
            SetNextItemWidth(index == RgbChannels - 1 ? last : one);
            double edited = float.Round(values[index]);
            if (DragScalar(string.Empty, ref edited, ColorDragSpeed, 0, s_hsvMaxima[index], s_hsvFormats[index], GuiSliderFlags.AlwaysClamp, true))
            {
                values[index] = (float)edited;
                changed = true;
            }

            PopID();
        }

        PopID();
        if (!changed)
            return false;
        (hue, saturation, value) = (values[0] / HueTurn, values[1] / PercentScale, values[2] / PercentScale);
        color = MakePickerColor(hue, saturation, value, color.W);
        RememberPickerHsv(context, color, hue, saturation);
        return true;
    }

    private static bool PickerSidePreview(GuiContext context, Vector2 position, string label, ref Vector4 color, GuiColorEditFlags flags, Vector4? referenceColor)
    {
        var style = context.Style;
        var size = new Vector2(GetFrameHeight() * SidePreviewHeightInFrames, GetFrameHeight() * SidePreviewHeightInFrames);
        var previewFlags = (flags & GuiColorEditFlags.NoAlpha) | GuiColorEditFlags.NoTooltip;
        var backup = context.CurrentWindow!.DC.CursorPos;
        SetCursorScreenPos(position);
        BeginGroup();
        var text = FindRenderedText(label);
        if (!text.IsEmpty && (flags & GuiColorEditFlags.NoLabel) == 0)
            TextUnformatted(text);
        TextUnformatted("Current");
        ColorButton("##current", color, previewFlags, size);
        var restored = false;
        if (referenceColor is { } original)
        {
            TextUnformatted("Original");
            if (ColorButton("##original", original, previewFlags, size))
            {
                color = original;
                restored = true;
            }
        }

        EndGroup();
        var window = context.CurrentWindow!;
        window.DC.CursorPos = backup;
        window.DC.CursorMaxPos.X = float.Max(window.DC.CursorMaxPos.X, position.X + size.X + style.ItemSpacing.X);
        return restored;
    }

    private static bool PickerHexInput(GuiContext context, ref Vector4 color, GuiColorEditFlags flags, float width)
    {
        var hasAlpha = (flags & GuiColorEditFlags.NoAlpha) == 0;
        var length = FormatColorHex(context.ColorPickerHex, color, hasAlpha);
        SetNextItemWidth(width);
        var edited = InputTextCore("##hex", default, context.ColorPickerHex.AsSpan(0, length), GuiContext.ColorHexLength, default,
            GuiInputTextFlags.CharsHexadecimal | GuiInputTextFlags.CharsUppercase | GuiInputTextFlags.CharsNoBlank, false, out _);
        if (!edited || !TryParseColorHex(context.InputTextState.Span, out var parsed))
            return false;
        color = hasAlpha ? parsed : parsed.WithAlpha(color.W);
        return true;
    }
}
