// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float DefaultWindowOffset = 60;
    private const float DefaultWindowCascade = 20;

    /// <summary>Begins a window; returns false when it is collapsed or hidden, and then the items can be skipped. Always call <see cref="End"/>.</summary>
    public static bool Begin(string name, GuiWindowFlags flags = GuiWindowFlags.None)
    {
        var open = true;
        return BeginCore(name, HashLabel(name, 0), false, ref open, flags);
    }

    /// <summary>Begins a window with a close button that sets <paramref name="open"/> to false; returns false when it is collapsed or hidden. Always call <see cref="End"/>.</summary>
    public static bool Begin(string name, ref bool open, GuiWindowFlags flags = GuiWindowFlags.None) => BeginCore(name, HashLabel(name, 0), true, ref open, flags);

    /// <summary>Ends the window of the last <see cref="Begin(string, GuiWindowFlags)"/>.</summary>
    public static void End()
    {
        var context = Context;
        if (context.CurrentWindowStack.Count <= 1)
        {
            context.IO.Warn("Gui.End() was called more often than Gui.Begin().");
            return;
        }

        EndCore(context);
    }

    internal static void EndCore(GuiContext context)
    {
        var window = context.CurrentWindow!;
        if (window.DC.MenuBarAppending)
            EndMenuBar();
        RenderNavCursor(context, window);
        window.DrawList.PopClipRect();
        var start = window.DC.CursorStartPos;
        var max = window.DC.CursorMaxPos;
        window.ContentSizeIdeal = new Vector2(float.Ceiling(float.Max(0, max.X - start.X)), float.Ceiling(float.Max(0, max.Y - start.Y)));
        if (window.ContentSizeExplicit.X > 0 || window.ContentSizeExplicit.Y > 0)
            window.ContentSizeIdeal = new Vector2(window.ContentSizeExplicit.X > 0 ? window.ContentSizeExplicit.X : window.ContentSizeIdeal.X, window.ContentSizeExplicit.Y > 0 ? window.ContentSizeExplicit.Y : window.ContentSizeIdeal.Y);
        window.ContentSize = window.ContentSizeIdeal;
        context.CurrentWindowStack.RemoveLast();
        PopFocusScope(context);
        if ((window.Flags & GuiWindowFlags.Popup) != 0 && !context.BeginPopupStack.IsEmpty)
            context.BeginPopupStack.RemoveLast();
        (context.LastItemId, context.LastItemRect, context.LastItemStatus, context.LastItemAllowOverlap) = window.ParentLastItem;
        SetCurrentWindow(context, context.CurrentWindowStack.IsEmpty ? null : context.CurrentWindowStack.Last());
    }

    internal static bool BeginCore(string name, uint id, bool hasCloseButton, ref bool open, GuiWindowFlags flags)
    {
        var context = Context;
        var parent = context.CurrentWindow;
        var window = context.FindWindowById(id) ?? CreateWindow(context, name, id);
        var firstBegin = window.LastFrameActive != context.FrameCount;
        window.ParentLastItem = (context.LastItemId, context.LastItemRect, context.LastItemStatus, context.LastItemAllowOverlap);
        if (!firstBegin)
        {
            context.CurrentWindowStack.Add(window);
            PushFocusScope(context, window.ID);
            SetCurrentWindow(context, window);
            window.BeginCount++;
            window.DrawList.PushClipRect(window.InnerClipRect.Min, window.InnerClipRect.Max);
            context.NextWindowData.Clear();
            return !window.SkipItems;
        }

        window.Appearing = window.LastFrameActive < context.FrameCount - 1;
        window.LastFrameActive = context.FrameCount;
        window.HitTestHole = default;
        var next = context.NextWindowData;
        context.NextWindowData.Clear();
        BeginDocking(context, window, ref flags, next);
        if (window.DockIsActive)
            (next.PosCond, next.SizeCond, next.CollapsedCond, next.HasSizeConstraint) = (GuiCond.None, GuiCond.None, GuiCond.None, false);
        window.Flags = flags;
        var isChild = (flags & GuiWindowFlags.ChildWindow) != 0;
        window.ParentWindowInBeginStack = parent;
        window.ParentWindow = isChild ? parent : null;
        window.RootWindow = isChild && parent is not null ? parent.RootWindow : window;
        if ((flags & GuiWindowFlags.Popup) != 0)
        {
            ref var popup = ref context.OpenPopupStack[context.BeginPopupStack.Count];
            window.Appearing |= popup.Window != window;
            popup.Window = window;
            window.PopupId = popup.PopupId;
            context.BeginPopupStack.Add(popup);
        }

        if (window.Appearing)
        {
            window.SetWindowPosAllowFlags |= GuiCond.Appearing;
            window.SetWindowSizeAllowFlags |= GuiCond.Appearing;
            window.SetWindowCollapsedAllowFlags |= GuiCond.Appearing;
        }

        window.Active = true;
        window.HasCloseButton = hasCloseButton;
        window.BeginCount = 1;
        window.BeginOrderWithinFrame = context.BeginOrder++;
        window.IDStack.Clear();
        window.IDStack.Add(window.ID);
        window.ChildWindows.Clear();
        if (isChild && parent is not null)
            parent.ChildWindows.Add(window);
        context.CurrentWindowStack.Add(window);
        PushFocusScope(context, window.ID);
        SetCurrentWindow(context, window);
        var (posSet, sizeSetX, sizeSetY) = ApplyNextWindowData(context, window, next);
        if (window.Appearing && (flags & (GuiWindowFlags.Popup | GuiWindowFlags.Tooltip)) != 0 && (flags & GuiWindowFlags.AlwaysAutoResize) != 0)
            window.HiddenFrames = int.Max(window.HiddenFrames, 1);
        if (window.Appearing && !window.DockIsActive && (flags & GuiWindowFlags.NoFocusOnAppearing) == 0 && (flags & (GuiWindowFlags.ChildWindow | GuiWindowFlags.Tooltip)) == 0)
        {
            FocusWindow(window);
            NavInitWindow(context, window, false);
        }
        SetupWindow(context, window, parent, posSet, sizeSetX, sizeSetY, next);
        EndDockingSetup(context, window, ref open);
        RenderWindow(context, window, ref open);
        window.WriteAccessed = false;
        window.SetWindowPosAllowFlags &= ~GuiCond.FirstUseEver;
        window.SetWindowSizeAllowFlags &= ~GuiCond.FirstUseEver;
        window.SetWindowCollapsedAllowFlags &= ~GuiCond.FirstUseEver;
        return !window.SkipItems;
    }

    internal static void SetCurrentWindow(GuiContext context, GuiWindow? window)
    {
        context.CurrentWindow = window;
        UpdateFontSize(context);
    }

    private static GuiWindow CreateWindow(GuiContext context, string name, uint id)
    {
        var window = new GuiWindow(context, name, id);
        var cascade = DefaultWindowOffset + ((context.Windows.Count % DefaultWindowCascade) * DefaultWindowCascade);
        window.Pos = new Vector2(cascade, cascade);
        window.HiddenFrames = 1;
        window.CreatedFrame = context.FrameCount;
        window.AutoFitFramesX = 2;
        window.AutoFitFramesY = 2;
        context.Windows.Insert(0, window);
        context.WindowsById[id] = window;
        if (context.SettingsWindows.TryGetValue(id, out var settings))
            ApplyWindowSettings(context, window, settings);
        return window;
    }

    private static (bool PosSet, bool SizeSetX, bool SizeSetY) ApplyNextWindowData(GuiContext context, GuiWindow window, in GuiNextWindowData next)
    {
        var posSet = false;
        var (sizeSetX, sizeSetY) = (false, false);
        if (next.PosCond != GuiCond.None && IsConditionAllowed(window.SetWindowPosAllowFlags, next.PosCond, window.Appearing))
        {
            posSet = true;
            window.SetWindowPosAllowFlags &= ~(GuiCond.Once | GuiCond.FirstUseEver | GuiCond.Appearing);
        }

        if (next.SizeCond != GuiCond.None && IsConditionAllowed(window.SetWindowSizeAllowFlags, next.SizeCond, window.Appearing))
        {
            window.SetWindowSizeAllowFlags &= ~(GuiCond.Once | GuiCond.FirstUseEver | GuiCond.Appearing);
            if (next.SizeVal.X > 0)
            {
                (window.SizeFull.X, window.AutoFitFramesX, sizeSetX) = (float.Floor(next.SizeVal.X), 0, true);
            }

            if (next.SizeVal.Y > 0)
            {
                (window.SizeFull.Y, window.AutoFitFramesY, sizeSetY) = (float.Floor(next.SizeVal.Y), 0, true);
            }

            if (sizeSetX && sizeSetY && window.CreatedFrame == context.FrameCount)
                window.HiddenFrames = 0;
        }

        if (next.CollapsedCond != GuiCond.None && IsConditionAllowed(window.SetWindowCollapsedAllowFlags, next.CollapsedCond, window.Appearing))
        {
            window.SetWindowCollapsedAllowFlags &= ~(GuiCond.Once | GuiCond.FirstUseEver | GuiCond.Appearing);
            window.Collapsed = next.CollapsedVal;
        }

        window.ContentSizeExplicit = next.HasContentSize ? next.ContentSizeVal : Vector2.Zero;
        if (next.ScrollCond != GuiCond.None)
        {
            if (next.ScrollVal.X >= 0)
                window.ScrollTarget.X = next.ScrollVal.X;
            if (next.ScrollVal.Y >= 0)
                window.ScrollTarget.Y = next.ScrollVal.Y;
            window.ScrollTargetCenterRatio = Vector2.Zero;
        }

        if (next.HasFocus)
            FocusWindow(window);
        window.BgAlpha = next.HasBgAlpha ? next.BgAlphaVal : -1;
        return (posSet, sizeSetX, sizeSetY);
    }

    private static bool IsConditionAllowed(GuiCond allowed, GuiCond condition, bool appearing) =>
        condition == GuiCond.Always || ((allowed & condition) != 0 && (condition != GuiCond.Appearing || appearing));
}
