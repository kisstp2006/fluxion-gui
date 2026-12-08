// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const int ColorChannels = 4;
    private const int RgbChannels = 3;
    private const float ColorDragSpeed = 1;
    private const float PickerWidthInFrames = 12;

    private static readonly string[] s_colorFormats = ["R:%3d", "G:%3d", "B:%3d", "A:%3d"];

    /// <summary>Edits the red, green and blue channels of a color as bytes, with a preview; returns true when it changed.</summary>
    public static bool ColorEdit3(string label, ref Vector4 color, GuiColorEditFlags flags = GuiColorEditFlags.None) => ColorEdit4(label, ref color, flags | GuiColorEditFlags.NoAlpha);

    /// <summary>
    /// Edits all channels of a color as bytes, red, green and blue in sRGB, with a preview; clicking the preview opens a <see cref="ColorPicker4"/> in a popup
    /// unless <see cref="GuiColorEditFlags.NoPicker"/> is set. Returns true when the color changed.
    /// </summary>
    public static bool ColorEdit4(string label, ref Vector4 color, GuiColorEditFlags flags = GuiColorEditFlags.None)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var channels = (flags & GuiColorEditFlags.NoAlpha) != 0 ? RgbChannels : ColorChannels;
        var square = GetFrameHeight();
        var fullWidth = CalcItemWidth();
        context.NextItemData.HasWidth = false;
        var inputsWidth = fullWidth - ((flags & GuiColorEditFlags.NoSmallPreview) != 0 ? 0 : square + style.ItemInnerSpacing.X);
        BeginGroup();
        PushID(label);
        var colorBytes = new GuiColorBytes(color);
        Span<int> values = stackalloc int[ColorChannels];
        (values[0], values[1], values[2], values[RgbChannels]) = (colorBytes.Red, colorBytes.Green, colorBytes.Blue, colorBytes.Alpha);
        var changed = false;
        if ((flags & GuiColorEditFlags.NoInputs) == 0)
        {
            var one = float.Max(1, float.Floor((inputsWidth - (style.ItemInnerSpacing.X * (channels - 1))) / channels));
            var last = float.Max(1, float.Floor(inputsWidth - ((one + style.ItemInnerSpacing.X) * (channels - 1))));
            for (var index = 0; index < channels; ++index)
            {
                if (index > 0)
                    SameLine(0, style.ItemInnerSpacing.X);
                PushID(index);
                SetNextItemWidth(index == channels - 1 ? last : one);
                double value = values[index];
                if (DragScalar(string.Empty, ref value, ColorDragSpeed, 0, byte.MaxValue, s_colorFormats[index], GuiSliderFlags.AlwaysClamp, true))
                {
                    values[index] = (int)value;
                    changed = true;
                }

                PopID();
            }
        }

        if (changed)
        {
            var alpha = channels == ColorChannels ? (byte)values[RgbChannels] : colorBytes.Alpha;
            var edited = GuiColor.FromBytes((byte)values[0], (byte)values[1], (byte)values[2], alpha);
            color = channels == ColorChannels ? edited : edited.WithAlpha(color.W);
        }

        if ((flags & GuiColorEditFlags.NoSmallPreview) == 0)
        {
            if ((flags & GuiColorEditFlags.NoInputs) == 0)
                SameLine(0, style.ItemInnerSpacing.X);
            if (ColorButton("##preview", color, flags) && (flags & GuiColorEditFlags.NoPicker) == 0)
            {
                context.ColorPickerReference = color;
                OpenPopup(PickerPopupId);
                SetNextWindowPos(context.LastItemRect.Min + new Vector2(-1, style.ItemSpacing.Y + GetFrameHeight()));
            }

            changed |= ColorPickerPopup(context, label, ref color, flags);
        }

        var text = FindRenderedText(label);
        if ((flags & GuiColorEditFlags.NoLabel) == 0 && !text.IsEmpty)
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

    private static bool ColorPickerPopup(GuiContext context, string label, ref Vector4 color, GuiColorEditFlags flags)
    {
        if (!BeginPopup(PickerPopupId))
            return false;
        var text = FindRenderedText(label);
        if (!text.IsEmpty)
        {
            TextUnformatted(text);
            Separator();
        }

        var pickerFlags = (flags & (GuiColorEditFlags.NoAlpha | PickerTypeMask | DisplayMask | GuiColorEditFlags.NoOptions)) | GuiColorEditFlags.NoLabel;
        SetNextItemWidth(GetFrameHeight() * PickerWidthInFrames);
        var changed = ColorPicker4("##picker", ref color, pickerFlags, context.ColorPickerReference);
        EndPopup();
        return changed;
    }

    /// <summary>A square that shows a color, opaque on the left and with its alpha on the right; returns true when it was clicked.</summary>
    public static bool ColorButton(string descriptionId, Vector4 color, GuiColorEditFlags flags = GuiColorEditFlags.None, Vector2 size = default)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(descriptionId);
        var height = GetFrameHeight();
        size = new Vector2(size.X > 0 ? size.X : height, size.Y > 0 ? size.Y : height);
        var rect = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + size);
        ItemSize(rect, size.Y >= height ? style.FramePadding.Y : 0);
        if (!ItemAdd(rect, id))
            return false;
        var pressed = ButtonBehavior(rect, id, out var hovered, out _);
        var drawList = window.DrawList;
        var opaque = GetColorU32(color.WithAlpha(1));
        if ((flags & GuiColorEditFlags.NoAlpha) != 0 || color.W >= 1)
        {
            drawList.AddRectFilled(rect.Min, rect.Max, opaque, style.FrameRounding);
        }
        else
        {
            var middle = float.Floor(rect.Center.X);
            drawList.AddRectFilled(rect.Min, new Vector2(middle, rect.Max.Y), opaque, style.FrameRounding, GuiDrawFlags.RoundCornersLeft);
            drawList.AddRectFilled(new Vector2(middle, rect.Min.Y), rect.Max, GetColorU32(GuiCol.WindowBg), style.FrameRounding, GuiDrawFlags.RoundCornersRight);
            drawList.AddRectFilled(new Vector2(middle, rect.Min.Y), rect.Max, GetColorU32(color), style.FrameRounding, GuiDrawFlags.RoundCornersRight);
        }

        if ((flags & GuiColorEditFlags.NoBorder) == 0)
            drawList.AddRect(rect.Min, rect.Max, GetColorU32(hovered ? GuiCol.Text : GuiCol.Border), style.FrameRounding);
        if (hovered && (flags & GuiColorEditFlags.NoTooltip) == 0 && BeginTooltip())
        {
            var colorBytes = new GuiColorBytes(color);
            Text($"#{colorBytes.Red:X2}{colorBytes.Green:X2}{colorBytes.Blue:X2}{colorBytes.Alpha:X2}");
            Text($"R {color.X:F3}, G {color.Y:F3}, B {color.Z:F3}, A {color.W:F3}");
            EndTooltip();
        }
        else if (hovered && (flags & GuiColorEditFlags.NoTooltip) == 0)
        {
            EndTooltip();
        }

        return pressed;
    }
}
