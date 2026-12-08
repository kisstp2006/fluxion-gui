// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float ItemWidthFraction = 0.65f;
    private const float AutoItemWidthInFonts = 16;
    private const float MinVisibleWindowPart = 16;
    private const float MinChildSize = 4;

    private static void SetupWindow(GuiContext context, GuiWindow window, GuiWindow? parent, bool posSet, bool sizeSetX, bool sizeSetY, in GuiNextWindowData next)
    {
        var style = context.Style;
        var flags = window.Flags;
        var isChild = (flags & GuiWindowFlags.ChildWindow) != 0;
        var isPopup = (flags & GuiWindowFlags.Popup) != 0;
        var isTooltip = (flags & GuiWindowFlags.Tooltip) != 0;
        window.TitleBarHeight = (flags & GuiWindowFlags.NoTitleBar) != 0 ? 0 : context.FontSize + (style.FramePadding.Y * 2);
        window.MenuBarHeight = (flags & GuiWindowFlags.MenuBar) != 0 ? context.FontSize + (style.FramePadding.Y * 2) : 0;
        window.WindowRounding = isChild ? style.ChildRounding : (isPopup || isTooltip) && (flags & GuiWindowFlags.Modal) == 0 ? style.PopupRounding : style.WindowRounding;
        window.WindowBorderSize = isChild ? (window.ChildHasBorder ? style.ChildBorderSize : 0) : (isPopup || isTooltip) && (flags & GuiWindowFlags.Modal) == 0 ? style.PopupBorderSize : style.WindowBorderSize;
        window.WindowPadding = style.WindowPadding;
        if (window.DockIsActive)
            (window.WindowRounding, window.WindowBorderSize) = (0, 0);
        if (isChild && !isPopup && window.WindowBorderSize == 0 && (flags & GuiWindowFlags.AlwaysUseWindowPadding) == 0)
            window.WindowPadding = new Vector2(0, (flags & GuiWindowFlags.MenuBar) != 0 ? style.WindowPadding.Y : 0);
        if ((flags & GuiWindowFlags.NoTitleBar) != 0)
        {
            window.Collapsed = false;
        }
        else if ((flags & GuiWindowFlags.NoCollapse) == 0 && context.HoveredWindow == window && context.HoveredIdPreviousFrame == 0 && context.MouseDoubleClicked[0]
            && new GuiRect(window.Pos, window.Pos + new Vector2(window.SizeFull.X, window.TitleBarHeight)).Contains(context.IO.MousePos))
        {
            window.WantCollapseToggle = true;
        }

        if (window.WantCollapseToggle)
        {
            window.Collapsed = !window.Collapsed;
            window.WantCollapseToggle = false;
            MarkIniSettingsDirty(window);
        }

        UpdateWindowSize(context, window, sizeSetX, sizeSetY, next);
        UpdateScrollbarVisibility(context, window);
        UpdateWindowPosition(context, window, parent, posSet, next);
        if (!window.Collapsed && !isChild && (flags & (GuiWindowFlags.NoResize | GuiWindowFlags.AlwaysAutoResize)) == 0 && !window.Hidden)
            UpdateManualResize(context, window);
        window.Size = window.Collapsed && !isChild ? new Vector2(window.SizeFull.X, window.TitleBarHeight) : window.SizeFull;
        window.Hidden = window.HiddenFrames > 0;
        if (window.HiddenFrames > 0)
            window.HiddenFrames--;
        ComputeWindowRects(context, window, parent);
        SetupWindowLayout(context, window);
    }

    private static void UpdateWindowSize(GuiContext context, GuiWindow window, bool sizeSetX, bool sizeSetY, in GuiNextWindowData next)
    {
        var style = context.Style;
        var flags = window.Flags;
        var autoFit = CalcWindowAutoFitSize(context, window);
        if (!window.Collapsed && !window.DockIsActive)
        {
            if ((flags & GuiWindowFlags.AlwaysAutoResize) != 0)
            {
                if (!sizeSetX)
                    window.SizeFull.X = autoFit.X;
                if (!sizeSetY)
                    window.SizeFull.Y = autoFit.Y;
            }
            else
            {
                if (window.AutoFitFramesX > 0 && !sizeSetX)
                    window.SizeFull.X = autoFit.X;
                if (window.AutoFitFramesY > 0 && !sizeSetY)
                    window.SizeFull.Y = autoFit.Y;
            }
        }

        window.AutoFitFramesX = int.Max(0, window.AutoFitFramesX - 1);
        window.AutoFitFramesY = int.Max(0, window.AutoFitFramesY - 1);
        if (next.HasSizeConstraint)
            window.SizeFull = Vector2.Clamp(window.SizeFull, next.SizeConstraintMin, next.SizeConstraintMax);
        if ((flags & (GuiWindowFlags.ChildWindow | GuiWindowFlags.AlwaysAutoResize)) == 0)
            window.SizeFull = Vector2.Max(window.SizeFull, style.WindowMinSize);
        window.SizeFull = new Vector2(float.Floor(float.Max(window.SizeFull.X, 1)), float.Floor(float.Max(window.SizeFull.Y, window.TitleBarHeight + window.MenuBarHeight + 1)));
    }

    private static Vector2 CalcWindowAutoFitSize(GuiContext context, GuiWindow window)
    {
        var style = context.Style;
        var decoration = window.TitleBarHeight + window.MenuBarHeight;
        var content = window.ContentSizeIdeal;
        var size = content + (window.WindowPadding * 2) + new Vector2(0, decoration);
        if ((window.Flags & GuiWindowFlags.ChildWindow) != 0)
            return size;
        var titleWidth = window.TitleBarHeight > 0 ? CalcTextSize(window.Name).X + (window.TitleBarHeight * (window.HasCloseButton ? 2 : 1)) + (style.FramePadding.X * 2) : 0;
        size.X = float.Max(size.X, titleWidth);
        var display = context.IO.DisplaySize;
        if (display.X > 0 && display.Y > 0)
        {
            var available = display - (style.DisplaySafeAreaPadding * 2);
            var needScrollbarY = size.Y > available.Y && (window.Flags & GuiWindowFlags.NoScrollbar) == 0;
            size = Vector2.Min(size, available);
            if (needScrollbarY)
                size.X = float.Min(size.X + style.ScrollbarSize, available.X);
        }

        if ((window.Flags & GuiWindowFlags.AlwaysAutoResize) == 0)
            size = Vector2.Max(size, style.WindowMinSize);
        return size;
    }

    private static void UpdateScrollbarVisibility(GuiContext context, GuiWindow window)
    {
        var style = context.Style;
        var flags = window.Flags;
        if (window.Collapsed)
        {
            (window.ScrollbarX, window.ScrollbarY) = (false, false);
            return;
        }

        var available = window.SizeFull - new Vector2(0, window.TitleBarHeight + window.MenuBarHeight);
        var needed = window.ContentSize + (window.WindowPadding * 2);
        window.ScrollbarY = (flags & GuiWindowFlags.AlwaysVerticalScrollbar) != 0 || ((flags & GuiWindowFlags.NoScrollbar) == 0 && needed.Y > available.Y);
        window.ScrollbarX = (flags & GuiWindowFlags.AlwaysHorizontalScrollbar) != 0
            || ((flags & GuiWindowFlags.NoScrollbar) == 0 && (flags & GuiWindowFlags.HorizontalScrollbar) != 0 && needed.X > available.X - (window.ScrollbarY ? style.ScrollbarSize : 0));
        if (window.ScrollbarX && !window.ScrollbarY)
            window.ScrollbarY = (flags & GuiWindowFlags.NoScrollbar) == 0 && needed.Y > available.Y - style.ScrollbarSize;
    }

    private static void UpdateWindowPosition(GuiContext context, GuiWindow window, GuiWindow? parent, bool posSet, in GuiNextWindowData next)
    {
        var style = context.Style;
        var flags = window.Flags;
        if (posSet)
            window.Pos = next.PosVal - (next.PosPivotVal * window.SizeFull);
        else if ((flags & GuiWindowFlags.ChildWindow) != 0 && parent is not null)
            window.Pos = parent.DC.CursorPos;
        else if ((flags & GuiWindowFlags.Popup) != 0 && window.Appearing && context.BeginPopupStack.Count > 0)
            window.Pos = context.BeginPopupStack.Last().OpenPopupPos;
        var display = context.IO.DisplaySize;
        if ((flags & GuiWindowFlags.ChildWindow) == 0 && !window.DockIsActive && display.X > 0 && display.Y > 0)
        {
            var size = window.Collapsed ? new Vector2(window.SizeFull.X, window.TitleBarHeight) : window.SizeFull;
            if ((flags & (GuiWindowFlags.Popup | GuiWindowFlags.Tooltip)) != 0)
            {
                var padding = style.DisplaySafeAreaPadding;
                var max = display - padding - size;
                window.Pos = new Vector2(float.Max(float.Min(window.Pos.X, max.X), padding.X), float.Max(float.Min(window.Pos.Y, max.Y), padding.Y));
            }
            else
            {
                var clampedX = float.Clamp(window.Pos.X, MinVisibleWindowPart - size.X, float.Max(MinVisibleWindowPart - size.X, display.X - MinVisibleWindowPart));
                var clampedY = float.Clamp(window.Pos.Y, 0, float.Max(0, display.Y - MinVisibleWindowPart));
                window.Pos = new Vector2(clampedX, clampedY);
            }
        }

        window.Pos = new Vector2(float.Floor(window.Pos.X), float.Floor(window.Pos.Y));
    }

    private static void ComputeWindowRects(GuiContext context, GuiWindow window, GuiWindow? parent)
    {
        var style = context.Style;
        var decoration = window.TitleBarHeight + window.MenuBarHeight;
        var scrollbars = new Vector2(window.ScrollbarY ? style.ScrollbarSize : 0, window.ScrollbarX ? style.ScrollbarSize : 0);
        var host = (window.Flags & GuiWindowFlags.ChildWindow) != 0 && parent is not null ? parent.ClipRect : new GuiRect(Vector2.Zero, context.IO.DisplaySize);
        window.OuterRectClipped = new GuiRect(window.Pos, window.Pos + window.Size);
        window.OuterRectClipped.ClipWith(host);
        window.TitleBarRect = new GuiRect(window.Pos, new Vector2(window.Pos.X + window.SizeFull.X, window.Pos.Y + window.TitleBarHeight));
        window.MenuBarRect = new GuiRect(window.Pos.X, window.Pos.Y + window.TitleBarHeight, window.Pos.X + window.SizeFull.X, window.Pos.Y + decoration);
        window.InnerRect = new GuiRect(window.Pos.X, window.Pos.Y + decoration, window.Pos.X + window.Size.X - scrollbars.X, window.Pos.Y + window.Size.Y - scrollbars.Y);
        var border = window.WindowBorderSize;
        var paddingX = float.Max(float.Floor(window.WindowPadding.X * Half), border);
        window.InnerClipRect = new GuiRect(float.Floor(window.InnerRect.Min.X + paddingX), float.Floor(window.InnerRect.Min.Y + (decoration > 0 ? 0 : border)),
            float.Floor(window.InnerRect.Max.X - paddingX), float.Floor(window.InnerRect.Max.Y - border));
        window.InnerClipRect.ClipWithFull(host);
        var contentSize = window.ContentSize + (window.WindowPadding * 2);
        window.ScrollMax = new Vector2(float.Max(0, contentSize.X - window.InnerRect.Width), float.Max(0, contentSize.Y - window.InnerRect.Height));
        ApplyScrollTarget(window);
        window.Scroll = new Vector2(float.Round(float.Clamp(window.Scroll.X, 0, window.ScrollMax.X)), float.Round(float.Clamp(window.Scroll.Y, 0, window.ScrollMax.Y)));
        var workMin = new Vector2(float.Floor(window.Pos.X - window.Scroll.X + window.WindowPadding.X), float.Floor(window.Pos.Y - window.Scroll.Y + decoration + window.WindowPadding.Y));
        var workSize = new Vector2(window.Size.X - (window.WindowPadding.X * 2) - scrollbars.X, window.Size.Y - decoration - (window.WindowPadding.Y * 2) - scrollbars.Y);
        if (window.ScrollbarX)
            workSize.X = float.Max(workSize.X, window.ContentSize.X);
        window.WorkRect = new GuiRect(workMin, workMin + Vector2.Max(workSize, Vector2.Zero));
        window.SkipItems = (window.Collapsed && window.AutoFitFramesX <= 0 && window.AutoFitFramesY <= 0)
            || ((window.Flags & GuiWindowFlags.ChildWindow) != 0 && window.OuterRectClipped.IsInverted && !window.Hidden);
        if ((window.Flags & GuiWindowFlags.ChildWindow) != 0 && parent is not null && (parent.SkipItems || parent.Hidden))
            (window.Hidden, window.SkipItems) = (true, true);
    }

    private static void SetupWindowLayout(GuiContext context, GuiWindow window)
    {
        var style = context.Style;
        var dc = window.DC;
        dc.Reset();
        window.NavLayersActiveMask = window.NavLayersActiveMaskNext;
        window.NavLayersActiveMaskNext = 0;
        dc.Indent = window.WindowPadding.X - window.Scroll.X;
        dc.CursorStartPos = new Vector2(float.Floor(window.Pos.X + dc.Indent), float.Floor(window.Pos.Y + window.TitleBarHeight + window.MenuBarHeight + window.WindowPadding.Y - window.Scroll.Y));
        dc.CursorPos = dc.CursorStartPos;
        dc.CursorPosPrevLine = dc.CursorPos;
        dc.CursorMaxPos = dc.CursorStartPos;
        dc.MenuBarOffset = new Vector2(float.Max(window.WindowPadding.X, style.ItemSpacing.X), 0);
        (window.MenuLabelWidthPrevious, window.MenuShortcutWidthPrevious, window.MenuLabelWidth, window.MenuShortcutWidth) = (window.MenuLabelWidth, window.MenuShortcutWidth, 0, 0);
        var autoWidth = (window.Flags & (GuiWindowFlags.AlwaysAutoResize | GuiWindowFlags.Tooltip)) != 0 || window.Size.X <= 0;
        window.ItemWidthDefault = autoWidth ? float.Floor(context.FontSize * AutoItemWidthInFonts) : float.Floor(window.Size.X * ItemWidthFraction);
        dc.ItemWidth = window.ItemWidthDefault;
    }

    private static void ApplyScrollTarget(GuiWindow window)
    {
        if (!float.IsNaN(window.ScrollTarget.X))
            window.Scroll.X = window.ScrollTarget.X - (window.ScrollTargetCenterRatio.X * window.InnerRect.Width);
        if (!float.IsNaN(window.ScrollTarget.Y))
            window.Scroll.Y = window.ScrollTarget.Y - (window.ScrollTargetCenterRatio.Y * window.InnerRect.Height);
        window.ScrollTarget = new Vector2(float.NaN);
    }

    private static Vector2 CalcChildSize(Vector2 size)
    {
        var available = GetContentRegionAvail();
        if (size.X <= 0)
            size.X = float.Max(available.X + size.X, MinChildSize);
        if (size.Y <= 0)
            size.Y = float.Max(available.Y + size.Y, MinChildSize);
        return new Vector2(float.Floor(size.X), float.Floor(size.Y));
    }
}
