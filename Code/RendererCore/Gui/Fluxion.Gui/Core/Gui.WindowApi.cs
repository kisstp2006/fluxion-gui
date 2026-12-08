// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>Places the next window; <paramref name="pivot"/> 0.5 centers it on the position.</summary>
    public static void SetNextWindowPos(Vector2 pos, GuiCond cond = GuiCond.Always, Vector2 pivot = default)
    {
        ref var next = ref Context.NextWindowData;
        (next.PosVal, next.PosPivotVal, next.PosCond) = (pos, pivot, cond == GuiCond.None ? GuiCond.Always : cond);
    }

    /// <summary>Sizes the next window; a component of 0 keeps it fitting the content.</summary>
    public static void SetNextWindowSize(Vector2 size, GuiCond cond = GuiCond.Always)
    {
        ref var next = ref Context.NextWindowData;
        (next.SizeVal, next.SizeCond) = (size, cond == GuiCond.None ? GuiCond.Always : cond);
    }

    /// <summary>Limits the size of the next window.</summary>
    public static void SetNextWindowSizeConstraints(Vector2 sizeMin, Vector2 sizeMax)
    {
        ref var next = ref Context.NextWindowData;
        (next.HasSizeConstraint, next.SizeConstraintMin, next.SizeConstraintMax) = (true, sizeMin, sizeMax);
    }

    /// <summary>Sets the size of the content of the next window, without padding, for the scrollbars.</summary>
    public static void SetNextWindowContentSize(Vector2 size)
    {
        ref var next = ref Context.NextWindowData;
        (next.HasContentSize, next.ContentSizeVal) = (true, size);
    }

    /// <summary>Collapses or expands the next window.</summary>
    public static void SetNextWindowCollapsed(bool collapsed, GuiCond cond = GuiCond.Always)
    {
        ref var next = ref Context.NextWindowData;
        (next.CollapsedVal, next.CollapsedCond) = (collapsed, cond == GuiCond.None ? GuiCond.Always : cond);
    }

    /// <summary>Scrolls the next window; a component below 0 keeps it.</summary>
    public static void SetNextWindowScroll(Vector2 scroll)
    {
        ref var next = ref Context.NextWindowData;
        (next.ScrollVal, next.ScrollCond) = (scroll, GuiCond.Always);
    }

    /// <summary>Overrides the opacity of the background of the next window.</summary>
    public static void SetNextWindowBgAlpha(float alpha)
    {
        ref var next = ref Context.NextWindowData;
        (next.HasBgAlpha, next.BgAlphaVal) = (true, alpha);
    }

    /// <summary>Moves the current window; prefer <see cref="SetNextWindowPos"/>.</summary>
    public static void SetWindowPos(Vector2 pos, GuiCond cond = GuiCond.Always)
    {
        var window = CurrentWindow;
        if (!IsConditionAllowed(window.SetWindowPosAllowFlags, cond == GuiCond.None ? GuiCond.Always : cond, window.Appearing))
            return;
        var offset = new Vector2(float.Floor(pos.X), float.Floor(pos.Y)) - window.Pos;
        window.Pos += offset;
        window.DC.CursorPos += offset;
        window.DC.CursorMaxPos += offset;
        window.DC.CursorStartPos += offset;
    }

    /// <summary>Resizes the current window from the next frame on; prefer <see cref="SetNextWindowSize"/>.</summary>
    public static void SetWindowSize(Vector2 size, GuiCond cond = GuiCond.Always)
    {
        var window = CurrentWindow;
        if (!IsConditionAllowed(window.SetWindowSizeAllowFlags, cond == GuiCond.None ? GuiCond.Always : cond, window.Appearing))
            return;
        if (size.X > 0)
            (window.SizeFull.X, window.AutoFitFramesX) = (float.Floor(size.X), 0);
        if (size.Y > 0)
            (window.SizeFull.Y, window.AutoFitFramesY) = (float.Floor(size.Y), 0);
    }

    /// <summary>Collapses or expands the current window from the next frame on.</summary>
    public static void SetWindowCollapsed(bool collapsed, GuiCond cond = GuiCond.Always)
    {
        var window = CurrentWindow;
        if (IsConditionAllowed(window.SetWindowCollapsedAllowFlags, cond == GuiCond.None ? GuiCond.Always : cond, window.Appearing))
            window.Collapsed = collapsed;
    }

    /// <summary>The position of the current window on the display.</summary>
    public static Vector2 GetWindowPos() => CurrentWindow.Pos;

    /// <summary>The size of the current window.</summary>
    public static Vector2 GetWindowSize() => CurrentWindow.Size;

    /// <summary>The width of the current window.</summary>
    public static float GetWindowWidth() => CurrentWindow.Size.X;

    /// <summary>The height of the current window.</summary>
    public static float GetWindowHeight() => CurrentWindow.Size.Y;

    /// <summary>The draw list of the current window, for custom drawing.</summary>
    public static GuiDrawList GetWindowDrawList() => CurrentWindow.DrawList;

    /// <summary>A draw list that is drawn behind all windows.</summary>
    public static GuiDrawList GetBackgroundDrawList() => Context.BackgroundDrawList;

    /// <summary>A draw list that is drawn in front of all windows.</summary>
    public static GuiDrawList GetForegroundDrawList() => Context.ForegroundDrawList;

    /// <summary>True in the frame the current window appears after it was hidden.</summary>
    public static bool IsWindowAppearing() => CurrentWindow.Appearing;

    /// <summary>True when the current window is collapsed.</summary>
    public static bool IsWindowCollapsed() => CurrentWindow.Collapsed;

    /// <summary>The horizontal scroll position of the current window.</summary>
    public static float GetScrollX() => CurrentWindow.Scroll.X;

    /// <summary>The vertical scroll position of the current window.</summary>
    public static float GetScrollY() => CurrentWindow.Scroll.Y;

    /// <summary>The largest horizontal scroll position.</summary>
    public static float GetScrollMaxX() => CurrentWindow.ScrollMax.X;

    /// <summary>The largest vertical scroll position.</summary>
    public static float GetScrollMaxY() => CurrentWindow.ScrollMax.Y;

    /// <summary>Scrolls the current window horizontally in the next frame.</summary>
    public static void SetScrollX(float scrollX) => SetScrollX(CurrentWindow, scrollX);

    /// <summary>Scrolls the current window vertically in the next frame.</summary>
    public static void SetScrollY(float scrollY) => SetScrollY(CurrentWindow, scrollY);

    /// <summary>Scrolls so that the last item is at <paramref name="centerYRatio"/> of the height: 0 top, 0.5 center, 1 bottom.</summary>
    public static void SetScrollHereY(float centerYRatio = Half)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        var spacing = context.Style.ItemSpacing.Y;
        var target = float.Lerp(context.LastItemRect.Min.Y - spacing, context.LastItemRect.Max.Y + spacing, centerYRatio);
        SetScrollFromPosY(target - window.Pos.Y, centerYRatio);
    }

    /// <summary>Scrolls so that the position relative to the window is at <paramref name="centerYRatio"/> of the height.</summary>
    public static void SetScrollFromPosY(float localY, float centerYRatio = Half)
    {
        var window = CurrentWindow;
        var decoration = window.TitleBarHeight + window.MenuBarHeight;
        window.ScrollTarget.Y = float.Floor(localY - decoration + window.Scroll.Y);
        window.ScrollTargetCenterRatio.Y = centerYRatio;
    }

    internal static void SetScrollX(GuiWindow window, float scrollX)
    {
        window.ScrollTarget.X = scrollX;
        window.ScrollTargetCenterRatio.X = 0;
    }

    internal static void SetScrollY(GuiWindow window, float scrollY)
    {
        window.ScrollTarget.Y = scrollY;
        window.ScrollTargetCenterRatio.Y = 0;
    }
}
