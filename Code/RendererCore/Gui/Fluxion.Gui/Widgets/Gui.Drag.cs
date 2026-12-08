// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float DragFastFactor = 10;
    private const float DragSlowFactor = 0.1f;

    /// <summary>A field that changes the float by <paramref name="speed"/> per pixel the mouse is dragged; a range is only applied when <paramref name="min"/> is below <paramref name="max"/>.</summary>
    public static bool DragFloat(string label, ref float value, float speed = 1, float min = 0, float max = 0, string format = DefaultFloatFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        double scalar = value;
        var changed = DragScalar(label, ref scalar, speed, min, max, format, flags, false);
        if (changed)
            value = (float)scalar;
        return changed;
    }

    /// <summary>Drag fields for the components of a vector.</summary>
    public static bool DragFloat2(string label, ref Vector2 value, float speed = 1, float min = 0, float max = 0, string format = DefaultFloatFormat)
    {
        Span<float> values = stackalloc float[2];
        (values[0], values[1]) = (value.X, value.Y);
        var changed = DragFloatN(label, values, speed, min, max, format);
        value = new Vector2(values[0], values[1]);
        return changed;
    }

    /// <summary>Drag fields for the components of a vector.</summary>
    public static bool DragFloat3(string label, ref Vector3 value, float speed = 1, float min = 0, float max = 0, string format = DefaultFloatFormat)
    {
        Span<float> values = stackalloc float[ThreeComponents];
        (values[0], values[1], values[2]) = (value.X, value.Y, value.Z);
        var changed = DragFloatN(label, values, speed, min, max, format);
        value = new Vector3(values[0], values[1], values[2]);
        return changed;
    }

    /// <summary>Drag fields for the components of a vector.</summary>
    public static bool DragFloat4(string label, ref Vector4 value, float speed = 1, float min = 0, float max = 0, string format = DefaultFloatFormat)
    {
        Span<float> values = stackalloc float[FourComponents];
        (values[0], values[1], values[2], values[ThreeComponents]) = (value.X, value.Y, value.Z, value.W);
        var changed = DragFloatN(label, values, speed, min, max, format);
        value = new Vector4(values[0], values[1], values[2], values[ThreeComponents]);
        return changed;
    }

    /// <summary>Drag fields for any number of floats on one line.</summary>
    public static bool DragFloatN(string label, Span<float> values, float speed = 1, float min = 0, float max = 0, string format = DefaultFloatFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        if (!BeginMultiComponent(label, values.Length, out var widths))
            return false;
        var changed = false;
        for (var index = 0; index < values.Length; ++index)
        {
            BeginComponent(index, widths);
            double scalar = values[index];
            if (DragScalar(string.Empty, ref scalar, speed, min, max, format, flags, false))
            {
                values[index] = (float)scalar;
                changed = true;
            }

            PopID();
        }

        EndMultiComponent(label);
        return changed;
    }

    /// <summary>A field that changes the integer while the mouse is dragged.</summary>
    public static bool DragInt(string label, ref int value, float speed = 1, int min = 0, int max = 0, string format = DefaultIntFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        double scalar = value;
        var changed = DragScalar(label, ref scalar, speed, min, max, format, flags, true);
        if (changed)
            value = (int)scalar;
        return changed;
    }

    /// <summary>Drag fields for two integers.</summary>
    public static bool DragInt2(string label, Span<int> values, float speed = 1, int min = 0, int max = 0, string format = DefaultIntFormat) => DragIntN(label, values[..2], speed, min, max, format);

    /// <summary>Drag fields for three integers.</summary>
    public static bool DragInt3(string label, Span<int> values, float speed = 1, int min = 0, int max = 0, string format = DefaultIntFormat) => DragIntN(label, values[..ThreeComponents], speed, min, max, format);

    /// <summary>Drag fields for four integers.</summary>
    public static bool DragInt4(string label, Span<int> values, float speed = 1, int min = 0, int max = 0, string format = DefaultIntFormat) => DragIntN(label, values[..FourComponents], speed, min, max, format);

    /// <summary>Drag fields for any number of integers on one line.</summary>
    public static bool DragIntN(string label, Span<int> values, float speed = 1, int min = 0, int max = 0, string format = DefaultIntFormat, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        if (!BeginMultiComponent(label, values.Length, out var widths))
            return false;
        var changed = false;
        for (var index = 0; index < values.Length; ++index)
        {
            BeginComponent(index, widths);
            double scalar = values[index];
            if (DragScalar(string.Empty, ref scalar, speed, min, max, format, flags, true))
            {
                values[index] = (int)scalar;
                changed = true;
            }

            PopID();
        }

        EndMultiComponent(label);
        return changed;
    }

    internal static bool DragScalar(string label, ref double value, float speed, double min, double max, string format, GuiSliderFlags flags, bool isInteger)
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
        var hovered = ItemHoverable(frame, id);
        if (hovered && IsMouseClicked(GuiMouseButton.Left))
        {
            if ((flags & GuiSliderFlags.NoInput) == 0 && (context.IO.KeyCtrl || IsMouseDoubleClicked(GuiMouseButton.Left)))
                StartTempInput(context, id);
            SetActiveID(id, window);
            FocusWindow(window);
            SetFocusID(id, window);
            context.DragAccumulator = 0;
        }
        else if (context.NavActivateId == id)
        {
            if ((flags & GuiSliderFlags.NoInput) == 0 && IsNavActivatedForInput(context, id))
                StartTempInput(context, id);
            else
                SetActiveIdFromNav(context, id, window, NavDirMask(false));
            context.DragAccumulator = 0;
        }

        var changed = DragBehavior(context, id, ref value, speed, min, max, format, flags, isInteger);
        if (changed)
            MarkItemEdited(id);
        if (hovered || context.ActiveId == id)
            context.MouseCursor = GuiMouseCursor.ResizeEW;
        RenderFrame(frame.Min, frame.Max, GetColorU32(context.ActiveId == id ? GuiCol.FrameBgActive : hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg), true, style.FrameRounding);
        Span<char> buffer = stackalloc char[FormatBufferSize];
        var written = GuiFormat.Format(buffer, format, value);
        RenderTextClipped(frame.Min, frame.Max, buffer[..written], CalcTextSize(buffer[..written]), new Vector2(Half), frame);
        if (labelSize.X > 0)
            RenderText(new Vector2(frame.Max.X + style.ItemInnerSpacing.X, frame.Min.Y + style.FramePadding.Y), text, false);
        return changed;
    }

    private const int DragNavMaxPrecision = 6;

    /// <summary>Moves the value of the active drag with the mouse, or with the arrows after navigation activated it: by <paramref name="speed"/> per pixel, faster with Shift and slower with Alt.</summary>
    private static bool DragBehavior(GuiContext context, uint id, ref double value, float speed, double min, double max, string format, GuiSliderFlags flags, bool isInteger)
    {
        if (context.ActiveId != id)
            return false;
        var io = context.IO;
        float delta;
        if (context.ActiveIdSource is GuiInputSource.Keyboard or GuiInputSource.Gamepad)
        {
            if (context.NavActivatePressedId == id && !context.ActiveIdJustActivated)
            {
                ClearActiveID();
                return false;
            }

            KeepAliveID(id);
            var step = float.Max(speed, isInteger ? 1 : (float)double.Pow(10, -int.Min(GuiFormat.GetPrecision(format), DragNavMaxPrecision)));
            delta = GetNavTweakPressedAmount(context, false) * GetNavTweakFactor(context) * step;
        }
        else
        {
            if (!io.MouseDown[0])
            {
                ClearActiveID();
                return false;
            }

            var factor = (flags & GuiSliderFlags.NoSpeedTweaks) != 0 ? 1 : io.KeyShift ? DragFastFactor : io.KeyAlt ? DragSlowFactor : 1;
            delta = io.MouseDelta.X * speed * factor;
        }

        if (delta == 0)
            return false;
        context.DragAccumulator += delta;
        var target = value + context.DragAccumulator;
        target = isInteger ? double.Round(target) : (flags & GuiSliderFlags.NoRoundToFormat) != 0 ? target : GuiFormat.RoundToFormat(format, target);
        var ranged = min < max || (min == max && (flags & GuiSliderFlags.ClampZeroRange) != 0);
        if (ranged && (flags & GuiSliderFlags.WrapAround) != 0 && min < max)
        {
            var span = max - min + (isInteger ? 1 : 0);
            target = min + ((((target - min) % span) + span) % span);
        }
        else if (ranged)
        {
            target = double.Clamp(target, min, max);
        }

        context.DragAccumulator -= (float)(target - value);
        if (ranged && (flags & GuiSliderFlags.WrapAround) != 0)
            context.DragAccumulator = 0;
        if (target == value)
            return false;
        value = target;
        return true;
    }

    /// <summary>Drag fields for a range, a minimum and a maximum that cannot cross.</summary>
    public static bool DragFloatRange2(string label, ref float currentMin, ref float currentMax, float speed = 1, float min = 0, float max = 0, string format = DefaultFloatFormat,
        string? formatMax = null, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        double low = currentMin, high = currentMax;
        var changed = DragRange2(label, ref low, ref high, speed, min, max, format, formatMax ?? format, flags, false);
        (currentMin, currentMax) = ((float)low, (float)high);
        return changed;
    }

    /// <summary>Drag fields for an integer range, a minimum and a maximum that cannot cross.</summary>
    public static bool DragIntRange2(string label, ref int currentMin, ref int currentMax, float speed = 1, int min = 0, int max = 0, string format = DefaultIntFormat,
        string? formatMax = null, GuiSliderFlags flags = GuiSliderFlags.None)
    {
        double low = currentMin, high = currentMax;
        var changed = DragRange2(label, ref low, ref high, speed, min, max, format, formatMax ?? format, flags, true);
        (currentMin, currentMax) = ((int)low, (int)high);
        return changed;
    }

    private static bool DragRange2(string label, ref double low, ref double high, float speed, double min, double max, string format, string formatMax, GuiSliderFlags flags, bool isInteger)
    {
        if (!BeginMultiComponent(label, 2, out var widths))
            return false;
        var unbounded = min >= max;
        BeginComponent(0, widths);
        var changed = DragScalar(string.Empty, ref low, speed, unbounded ? double.MinValue : min, unbounded ? high : double.Min(max, high), format, flags | GuiSliderFlags.ClampZeroRange, isInteger);
        PopID();
        BeginComponent(1, widths);
        changed |= DragScalar(string.Empty, ref high, speed, unbounded ? low : double.Max(min, low), unbounded ? double.MaxValue : max, formatMax, flags | GuiSliderFlags.ClampZeroRange, isInteger);
        PopID();
        EndMultiComponent(label);
        return changed;
    }

    /// <summary>Turns the drag or slider with the id into a text field from the next frame on, to type its value.</summary>
    private static void StartTempInput(GuiContext context, uint id)
    {
        context.TempInputId = id;
        context.TempInputFocusPending = true;
    }

    /// <summary>The text field that a drag or slider turns into for typing its value; it turns back when it loses the focus.</summary>
    private static bool TempInputScalar(GuiContext context, string label, uint id, ref double value, string format, GuiSliderFlags flags, bool isInteger, double min, double max)
    {
        if (context.TempInputFocusPending)
        {
            context.FocusRequestId = id;
            context.TempInputFocusPending = false;
            ClearActiveID();
        }

        Span<char> buffer = stackalloc char[FormatBufferSize];
        var written = GuiFormat.FormatNumberOnly(buffer, format, value);
        var changed = InputTextCore(label, default, buffer[..written], FormatBufferSize, default, GuiInputTextFlags.CharsScientific | GuiInputTextFlags.AutoSelectAll, false, out _)
            && ApplyParsedValue(context, ref value, isInteger);
        if (changed && (flags & GuiSliderFlags.ClampOnInput) != 0 && min < max)
            value = double.Clamp(value, min, max);
        if (context.ActiveId != id && context.FocusRequestId != id)
            context.TempInputId = 0;
        if (changed)
            MarkItemEdited(id);
        return changed;
    }

    private static bool BeginMultiComponent(string label, int count, out (float One, float Last, int Count) widths)
    {
        var context = Context;
        widths = default;
        if (context.CurrentWindow!.SkipItems || count <= 0)
            return false;
        var spacing = context.Style.ItemInnerSpacing.X;
        var full = CalcItemWidth();
        context.NextItemData.HasWidth = false;
        var one = float.Max(1, float.Floor((full - (spacing * (count - 1))) / count));
        var last = float.Max(1, float.Floor(full - ((one + spacing) * (count - 1))));
        widths = (one, last, count);
        BeginGroup();
        PushID(label);
        return true;
    }

    private static void BeginComponent(int index, (float One, float Last, int Count) widths)
    {
        if (index > 0)
            SameLine(0, Context.Style.ItemInnerSpacing.X);
        PushID(index);
        SetNextItemWidth(index == widths.Count - 1 ? widths.Last : widths.One);
    }

    private static void EndMultiComponent(string label)
    {
        PopID();
        var text = FindRenderedText(label);
        if (!text.IsEmpty)
        {
            SameLine(0, Context.Style.ItemInnerSpacing.X);
            AlignTextToFramePadding();
            TextUnformatted(text);
        }

        EndGroup();
    }
}
