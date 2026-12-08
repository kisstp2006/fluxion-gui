// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    internal const int FormatBufferSize = 64;

    private const string DefaultFloatFormat = "%.3f";
    private const string DefaultIntFormat = "%d";
    private const float GrabPadding = 2;
    private const int ThreeComponents = 3;
    private const int FourComponents = 4;
    private const float FullCircleDegrees = 360;

    /// <summary>A slider for a float between <paramref name="min"/> and <paramref name="max"/>; returns true when the value changed.</summary>
    public static bool SliderFloat(string label, ref float value, float min, float max, string format = DefaultFloatFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        double scalar = value;
        var changed = SliderScalar(label, ref scalar, min, max, format, flags, false);
        if (changed)
            value = (float)scalar;
        return changed;
    }

    /// <summary>Sliders for the components of a vector.</summary>
    public static bool SliderFloat2(string label, ref Vector2 value, float min, float max, string format = DefaultFloatFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        Span<float> values = stackalloc float[2];
        (values[0], values[1]) = (value.X, value.Y);
        var changed = SliderFloatN(label, values, min, max, format, flags);
        value = new Vector2(values[0], values[1]);
        return changed;
    }

    /// <summary>Sliders for the components of a vector.</summary>
    public static bool SliderFloat3(string label, ref Vector3 value, float min, float max, string format = DefaultFloatFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        Span<float> values = stackalloc float[ThreeComponents];
        (values[0], values[1], values[2]) = (value.X, value.Y, value.Z);
        var changed = SliderFloatN(label, values, min, max, format, flags);
        value = new Vector3(values[0], values[1], values[2]);
        return changed;
    }

    /// <summary>Sliders for the components of a vector.</summary>
    public static bool SliderFloat4(string label, ref Vector4 value, float min, float max, string format = DefaultFloatFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        Span<float> values = stackalloc float[FourComponents];
        (values[0], values[1], values[2], values[ThreeComponents]) = (value.X, value.Y, value.Z, value.W);
        var changed = SliderFloatN(label, values, min, max, format, flags);
        value = new Vector4(values[0], values[1], values[2], values[ThreeComponents]);
        return changed;
    }

    /// <summary>Sliders for any number of floats on one line.</summary>
    public static bool SliderFloatN(string label, Span<float> values, float min, float max, string format = DefaultFloatFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        if (!BeginMultiComponent(label, values.Length, out var widths))
            return false;
        var changed = false;
        for (var index = 0; index < values.Length; ++index)
        {
            BeginComponent(index, widths);
            double scalar = values[index];
            if (SliderScalar(string.Empty, ref scalar, min, max, format, flags, false))
            {
                values[index] = (float)scalar;
                changed = true;
            }

            PopID();
        }

        EndMultiComponent(label);
        return changed;
    }

    /// <summary>A slider for an angle in radians that shows degrees.</summary>
    public static bool SliderAngle(string label, ref float radians, float minDegrees = -FullCircleDegrees, float maxDegrees = FullCircleDegrees, string format = "%.0f deg")
    {
        var degrees = float.RadiansToDegrees(radians);
        var changed = SliderFloat(label, ref degrees, minDegrees, maxDegrees, format);
        if (changed)
            radians = float.DegreesToRadians(degrees);
        return changed;
    }

    /// <summary>A slider for an integer between <paramref name="min"/> and <paramref name="max"/>; returns true when the value changed.</summary>
    public static bool SliderInt(string label, ref int value, int min, int max, string format = DefaultIntFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        double scalar = value;
        var changed = SliderScalar(label, ref scalar, min, max, format, flags, true);
        if (changed)
            value = (int)scalar;
        return changed;
    }

    /// <summary>Sliders for two integers.</summary>
    public static bool SliderInt2(string label, Span<int> values, int min, int max, string format = DefaultIntFormat) => SliderIntN(label, values[..2], min, max, format);

    /// <summary>Sliders for three integers.</summary>
    public static bool SliderInt3(string label, Span<int> values, int min, int max, string format = DefaultIntFormat) => SliderIntN(label, values[..ThreeComponents], min, max, format);

    /// <summary>Sliders for four integers.</summary>
    public static bool SliderInt4(string label, Span<int> values, int min, int max, string format = DefaultIntFormat) => SliderIntN(label, values[..FourComponents], min, max, format);

    /// <summary>Sliders for any number of integers on one line.</summary>
    public static bool SliderIntN(string label, Span<int> values, int min, int max, string format = DefaultIntFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        if (!BeginMultiComponent(label, values.Length, out var widths))
            return false;
        var changed = false;
        for (var index = 0; index < values.Length; ++index)
        {
            BeginComponent(index, widths);
            double scalar = values[index];
            if (SliderScalar(string.Empty, ref scalar, min, max, format, flags, true))
            {
                values[index] = (int)scalar;
                changed = true;
            }

            PopID();
        }

        EndMultiComponent(label);
        return changed;
    }

    /// <summary>A vertical slider of <paramref name="size"/> for a float; the top is <paramref name="max"/>.</summary>
    public static bool VSliderFloat(string label, Vector2 size, ref float value, float min, float max, string format = DefaultFloatFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        double scalar = value;
        var changed = VSliderScalar(label, size, ref scalar, min, max, format, flags, false);
        if (changed)
            value = (float)scalar;
        return changed;
    }

    /// <summary>A vertical slider of <paramref name="size"/> for an integer; the top is <paramref name="max"/>.</summary>
    public static bool VSliderInt(string label, Vector2 size, ref int value, int min, int max, string format = DefaultIntFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        double scalar = value;
        var changed = VSliderScalar(label, size, ref scalar, min, max, format, flags, true);
        if (changed)
            value = (int)scalar;
        return changed;
    }

    internal static bool SliderScalar(string label, ref double value, double min, double max, string format, GuiSliderFlags flags, bool isInteger)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(label);
        if (context.TempInputId == id)
            return TempInputScalar(context, label, id, ref value, format, flags, isInteger, min, max);
        var width = CalcItemWidth();
        context.NextItemData.HasWidth = false;
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var frame = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + new Vector2(width, labelSize.Y + (style.FramePadding.Y * 2)));
        var total = new GuiRect(frame.Min, frame.Max + new Vector2(labelSize.X > 0 ? style.ItemInnerSpacing.X + labelSize.X : 0, 0));
        ItemSize(total, style.FramePadding.Y);
        if (!ItemAdd(total, id, GuiItemFlags.Inputable))
            return false;
        var changed = SliderCore(context, window, frame, id, ref value, min, max, format, flags, isInteger, false);
        if (labelSize.X > 0)
            RenderText(new Vector2(frame.Max.X + style.ItemInnerSpacing.X, frame.Min.Y + style.FramePadding.Y), text, false);
        return changed;
    }

    private static bool VSliderScalar(string label, Vector2 size, ref double value, double min, double max, string format, GuiSliderFlags flags, bool isInteger)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(label);
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var frame = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + size);
        var total = new GuiRect(frame.Min, frame.Max + new Vector2(labelSize.X > 0 ? style.ItemInnerSpacing.X + labelSize.X : 0, 0));
        ItemSize(total, style.FramePadding.Y);
        if (!ItemAdd(frame, id))
            return false;
        var changed = SliderCore(context, window, frame, id, ref value, min, max, format, flags | GuiSliderFlags.NoInput, isInteger, true);
        if (labelSize.X > 0)
            RenderText(new Vector2(frame.Max.X + style.ItemInnerSpacing.X, frame.Min.Y + style.FramePadding.Y), text, false);
        return changed;
    }

    private static bool SliderCore(GuiContext context, GuiWindow window, GuiRect frame, uint id, ref double value, double min, double max, string format, GuiSliderFlags flags, bool isInteger, bool vertical)
    {
        var style = context.Style;
        var hovered = ItemHoverable(frame, id);
        if (hovered && IsMouseClicked(GuiMouseButton.Left))
        {
            if ((flags & GuiSliderFlags.NoInput) == 0 && context.IO.KeyCtrl)
                StartTempInput(context, id);
            SetActiveID(id, window);
            FocusWindow(window);
            SetFocusID(id, window);
        }
        else if (context.NavActivateId == id)
        {
            if ((flags & GuiSliderFlags.NoInput) == 0 && IsNavActivatedForInput(context, id))
                StartTempInput(context, id);
            else
                SetActiveIdFromNav(context, id, window, NavDirMask(vertical));
        }

        var changed = SliderBehavior(context, frame, id, ref value, min, max, format, flags, isInteger, vertical, out var grab);
        if (changed)
            MarkItemEdited(id);
        var active = context.ActiveId == id;
        RenderFrame(frame.Min, frame.Max, GetColorU32(active ? GuiCol.FrameBgActive : hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg), true, style.FrameRounding);
        if (grab.Max.X > grab.Min.X && grab.Max.Y > grab.Min.Y)
            window.DrawList.AddRectFilled(grab.Min, grab.Max, GetColorU32(active ? GuiCol.SliderGrabActive : GuiCol.SliderGrab), style.GrabRounding);
        Span<char> buffer = stackalloc char[FormatBufferSize];
        var written = GuiFormat.Format(buffer, format, value);
        var align = vertical ? new Vector2(Half, 0) : new Vector2(Half);
        var textMin = vertical ? new Vector2(frame.Min.X, frame.Min.Y + style.FramePadding.Y) : frame.Min;
        RenderTextClipped(textMin, frame.Max, buffer[..written], CalcTextSize(buffer[..written]), align, frame);
        return changed;
    }

    private static bool SliderBehavior(GuiContext context, GuiRect frame, uint id, ref double value, double min, double max, string format, GuiSliderFlags flags, bool isInteger, bool vertical,
        out GuiRect grab)
    {
        var style = context.Style;
        var range = double.Abs(max - min);
        var length = (vertical ? frame.Height : frame.Width) - (GrabPadding * 2);
        var grabSize = isInteger && range > 0 ? float.Max(length / (float)(range + 1), style.GrabMinSize) : style.GrabMinSize;
        grabSize = float.Min(grabSize, length);
        var usable = length - grabSize;
        var usableMin = (vertical ? frame.Min.Y : frame.Min.X) + GrabPadding + (grabSize * Half);
        var logarithmic = (flags & GuiSliderFlags.Logarithmic) != 0 && min > 0 && max > 0;
        var changed = false;
        if (context.ActiveId == id && context.ActiveIdSource is GuiInputSource.Keyboard or GuiInputSource.Gamepad)
        {
            var amount = GetNavTweakPressedAmount(context, vertical) * (vertical ? -1 : 1);
            if (context.NavActivatePressedId == id && !context.ActiveIdJustActivated)
            {
                ClearActiveID();
            }
            else if (amount != 0)
            {
                var target = NavTweakSliderValue(context, value, min, max, amount, isInteger, logarithmic);
                target = isInteger ? double.Round(target) : (flags & GuiSliderFlags.NoRoundToFormat) != 0 ? target : GuiFormat.RoundToFormat(format, target);
                if (target != value)
                {
                    value = target;
                    changed = true;
                }
            }
        }
        else if (context.ActiveId == id)
        {
            if (context.IO.MouseDown[0])
            {
                var mouse = vertical ? context.IO.MousePos.Y : context.IO.MousePos.X;
                var fraction = usable > 0 ? double.Clamp((mouse - usableMin) / usable, 0, 1) : 0;
                if (vertical)
                    fraction = 1 - fraction;
                var target = logarithmic ? min * double.Pow(max / min, fraction) : min + ((max - min) * fraction);
                target = isInteger ? double.Round(target) : (flags & GuiSliderFlags.NoRoundToFormat) != 0 ? target : GuiFormat.RoundToFormat(format, target);
                if (target != value)
                {
                    value = target;
                    changed = true;
                }
            }
            else
            {
                ClearActiveID();
            }
        }

        var ratio = range > 0 ? (logarithmic ? double.Log(value / min) / double.Log(max / min) : (value - min) / (max - min)) : 0;
        ratio = double.Clamp(ratio, 0, 1);
        if (vertical)
        {
            var center = usableMin + ((float)(1 - ratio) * usable);
            grab = new GuiRect(frame.Min.X + GrabPadding, center - (grabSize * Half), frame.Max.X - GrabPadding, center + (grabSize * Half));
        }
        else
        {
            var center = usableMin + ((float)ratio * usable);
            grab = new GuiRect(center - (grabSize * Half), frame.Min.Y + GrabPadding, center + (grabSize * Half), frame.Max.Y - GrabPadding);
        }

        return changed;
    }
}
