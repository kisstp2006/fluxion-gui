// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float LargeDistance = 256000;

    /// <summary>The modifiers of a held key after they changed, which match no chord, so that the key stops repeating as a chord.</summary>
    private const GuiKey ModifiersChangedWhileHeld = (GuiKey)(-1);

    /// <summary>True while the key is held.</summary>
    public static bool IsKeyDown(GuiKey key) => Context.IO.IsKeyDown(key);

    /// <summary>True when the key went down in this frame; with <paramref name="repeat"/> also when a held key repeats.</summary>
    public static bool IsKeyPressed(GuiKey key, bool repeat = true)
    {
        var context = Context;
        if (key <= GuiKey.None || key >= GuiKey.Count)
            return false;
        var duration = context.KeysDownDuration[(int)key];
        if (duration == 0)
            return true;
        return repeat && duration > 0 && IsRepeating(duration, context.KeysDownDurationPrev[(int)key], context.IO.KeyRepeatDelay, context.IO.KeyRepeatRate);
    }

    /// <summary>True when the key was released in this frame.</summary>
    public static bool IsKeyReleased(GuiKey key)
    {
        var context = Context;
        return key > GuiKey.None && key < GuiKey.Count && context.KeysDownDurationPrev[(int)key] >= 0 && !context.IO.IsKeyDown(key);
    }

    /// <summary>True while the mouse button is held.</summary>
    public static bool IsMouseDown(GuiMouseButton button) => Context.IO.MouseDown[(int)button];

    /// <summary>True when the mouse button went down in this frame; with <paramref name="repeat"/> also while it repeats.</summary>
    public static bool IsMouseClicked(GuiMouseButton button, bool repeat = false)
    {
        var context = Context;
        var index = (int)button;
        if (context.MouseClicked[index])
            return true;
        var duration = context.MouseDownDuration[index];
        return repeat && duration > 0 && IsRepeating(duration, context.MouseDownDurationPrev[index], context.IO.KeyRepeatDelay, context.IO.KeyRepeatRate);
    }

    /// <summary>True when the mouse button was released in this frame.</summary>
    public static bool IsMouseReleased(GuiMouseButton button) => Context.MouseReleased[(int)button];

    /// <summary>True when the mouse button was clicked twice quickly in this frame.</summary>
    public static bool IsMouseDoubleClicked(GuiMouseButton button) => Context.MouseDoubleClicked[(int)button];

    /// <summary>True while the button is held and the mouse moved further than <paramref name="lockThreshold"/>, or the drag threshold when it is negative.</summary>
    public static bool IsMouseDragging(GuiMouseButton button, float lockThreshold = -1)
    {
        var context = Context;
        if (!context.IO.MouseDown[(int)button])
            return false;
        if (lockThreshold < 0)
            lockThreshold = context.IO.MouseDragThreshold;
        return context.MouseDragMaxDistanceSqr[(int)button] >= lockThreshold * lockThreshold;
    }

    /// <summary>The distance the mouse moved since the button went down, while it is held and dragging.</summary>
    public static Vector2 GetMouseDragDelta(GuiMouseButton button = GuiMouseButton.Left, float lockThreshold = -1)
    {
        var context = Context;
        if (!IsMouseDragging(button, lockThreshold) || !IsMousePosValid(context.IO.MousePos))
            return Vector2.Zero;
        return context.IO.MousePos - context.MouseClickedPos[(int)button];
    }

    /// <summary>Makes the next <see cref="GetMouseDragDelta"/> measure from the current position.</summary>
    public static void ResetMouseDragDelta(GuiMouseButton button = GuiMouseButton.Left) => Context.MouseClickedPos[(int)button] = Context.IO.MousePos;

    /// <summary>The position of the mouse.</summary>
    public static Vector2 GetMousePos() => Context.IO.MousePos;

    /// <summary>The position of the mouse when the button went down.</summary>
    public static Vector2 GetMousePosOnOpeningCurrentPopup()
    {
        var context = Context;
        return context.BeginPopupStack.IsEmpty ? context.IO.MousePos : context.BeginPopupStack.Last().OpenMousePos;
    }

    /// <summary>True when the mouse is inside the rectangle and, with <paramref name="clip"/>, inside the clip rectangle of the current window.</summary>
    public static bool IsMouseHoveringRect(Vector2 min, Vector2 max, bool clip = true)
    {
        var context = Context;
        var rect = new GuiRect(min, max);
        if (clip && context.CurrentWindow is { } window)
            rect.ClipWith(window.ClipRect);
        return rect.Contains(context.IO.MousePos);
    }

    /// <summary>True when the position is a valid mouse position.</summary>
    public static bool IsMousePosValid(Vector2? position = null)
    {
        var pos = position ?? Context.IO.MousePos;
        return pos.X >= -LargeDistance && pos.Y >= -LargeDistance && float.IsFinite(pos.X) && float.IsFinite(pos.Y);
    }

    private static bool IsRepeating(float duration, float previous, float delay, float rate)
    {
        if (duration < delay)
            return false;
        var count = (int)((duration - delay) / rate);
        var previousCount = previous < delay ? -1 : (int)((previous - delay) / rate);
        return count > previousCount;
    }

    private static void UpdateInputs(GuiContext context)
    {
        var io = context.IO;
        if (IsMousePosValid(io.MousePos))
            io.MousePos = new Vector2(float.Floor(io.MousePos.X), float.Floor(io.MousePos.Y));
        io.MouseDelta = IsMousePosValid(io.MousePos) && IsMousePosValid(context.MousePosPrev) ? io.MousePos - context.MousePosPrev : Vector2.Zero;
        context.MousePosPrev = io.MousePos;
        for (var index = 0; index < io.MouseDown.Length; ++index)
        {
            var down = io.MouseDown[index];
            context.MouseClicked[index] = down && context.MouseDownDuration[index] < 0;
            context.MouseReleased[index] = !down && context.MouseDownDuration[index] >= 0;
            context.MouseDownDurationPrev[index] = context.MouseDownDuration[index];
            context.MouseDownDuration[index] = down ? (context.MouseDownDuration[index] < 0 ? 0 : context.MouseDownDuration[index] + io.DeltaTime) : -1;
            context.MouseDoubleClicked[index] = false;
            if (context.MouseClicked[index])
            {
                var distance = (io.MousePos - context.MouseClickedPos[index]).LengthSquared();
                if (context.Time - context.MouseClickedTime[index] < io.MouseDoubleClickTime && distance < io.MouseDoubleClickMaxDist * io.MouseDoubleClickMaxDist)
                {
                    context.MouseDoubleClicked[index] = true;
                    context.MouseClickedTime[index] = double.MinValue;
                }
                else
                {
                    context.MouseClickedTime[index] = context.Time;
                }

                context.MouseClickedPos[index] = io.MousePos;
                context.MouseDragMaxDistanceSqr[index] = 0;
            }
            else if (down && IsMousePosValid(io.MousePos))
            {
                context.MouseDragMaxDistanceSqr[index] = float.Max(context.MouseDragMaxDistanceSqr[index], (io.MousePos - context.MouseClickedPos[index]).LengthSquared());
            }
        }

        var modifiers = io.KeyMods;
        var modifiersChanged = modifiers != context.KeyModsPrevious;
        context.KeyModsPrevious = modifiers;
        for (var key = 0; key < context.KeysDownDuration.Length; ++key)
        {
            var down = IsKeyDownForDuration(io, (GuiKey)key);
            context.KeysDownDurationPrev[key] = context.KeysDownDuration[key];
            if (down && context.KeysDownDuration[key] < 0)
                context.KeysDownModifiers[key] = modifiers;
            else if (modifiersChanged)
                context.KeysDownModifiers[key] = ModifiersChangedWhileHeld;
            context.KeysDownDuration[key] = down ? (context.KeysDownDuration[key] < 0 ? 0 : context.KeysDownDuration[key] + io.DeltaTime) : -1;
        }
    }

    /// <summary>A key as a chord reads it: the mouse buttons and the wheel are keys too, and a modifier is held when either of its keys is.</summary>
    private static bool IsKeyDownForDuration(GuiIO io, GuiKey key) => key switch
    {
        < GuiKey.MouseLeft => io.IsKeyDown(key),
        <= GuiKey.MouseX2 => io.MouseDown[key - GuiKey.MouseLeft],
        GuiKey.MouseWheelX => io.MouseWheelH != 0,
        GuiKey.MouseWheelY => io.MouseWheel != 0,
        GuiKey.ReservedForModCtrl => io.KeyCtrl,
        GuiKey.ReservedForModShift => io.KeyShift,
        GuiKey.ReservedForModAlt => io.KeyAlt,
        GuiKey.ReservedForModSuper => io.KeySuper,
        _ => io.IsKeyDown(key),
    };
}
