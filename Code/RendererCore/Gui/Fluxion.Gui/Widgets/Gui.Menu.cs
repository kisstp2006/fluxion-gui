// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const string MainMenuBarName = "##MainMenuBar";
    private const string MenuBarId = "##menubar";
    private const int MainMenuBarStyleVars = 3;
    private const float CheckMarkSizeFraction = 0.866f;
    private const GuiWindowFlags MainMenuBarFlags = GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoResize | GuiWindowFlags.NoMove | GuiWindowFlags.NoScrollbar | GuiWindowFlags.NoSavedSettings
        | GuiWindowFlags.MenuBar | GuiWindowFlags.NoScrollWithMouse | GuiWindowFlags.NoCollapse;

    private const GuiWindowFlags MenuPopupFlags = GuiWindowFlags.ChildMenu | GuiWindowFlags.AlwaysAutoResize | GuiWindowFlags.NoMove | GuiWindowFlags.NoTitleBar
        | GuiWindowFlags.NoSavedSettings;

    private static readonly uint s_mainMenuBarId = HashString(MainMenuBarName, 0);

    /// <summary>Begins a menu bar along the top of the display; returns true when it is visible, then declare menus and call <see cref="EndMainMenuBar"/>.</summary>
    public static bool BeginMainMenuBar()
    {
        var context = Context;
        var insets = context.IO.SafeAreaInsets;
        (context.MainMenuBarFrame, context.MainMenuBarHeight) = (context.FrameCount, GetFrameHeight() + insets.Top);
        SetNextWindowPos(new Vector2(insets.Left, insets.Top));
        SetNextWindowSize(new Vector2(float.Max(context.IO.DisplaySize.X - insets.Left - insets.Right, 0), GetFrameHeight()));
        PushStyleVar(GuiStyleVar.WindowRounding, 0);
        PushStyleVar(GuiStyleVar.WindowMinSize, Vector2.Zero);
        PushStyleVar(GuiStyleVar.WindowBorderSize, 0);
        var open = true;
        var visible = BeginCore(MainMenuBarName, s_mainMenuBarId, false, ref open, MainMenuBarFlags) && BeginMenuBar();
        PopStyleVar(MainMenuBarStyleVars);
        if (visible)
            return true;
        EndCore(context);
        return false;
    }

    /// <summary>Ends the main menu bar of a <see cref="BeginMainMenuBar"/> that returned true.</summary>
    public static void EndMainMenuBar()
    {
        EndMenuBar();
        var context = Context;
        var bar = context.CurrentWindow;
        if (bar == context.NavWindow && context.NavLayer == GuiNavLayer.Main && !context.NavMoveScoringItems && !context.NavInitRequest && context.ActiveId == 0)
            FocusTopMostWindow(context, bar);
        EndCore(context);
    }

    /// <summary>Begins the menu bar of the current window, which needs <see cref="GuiWindowFlags.MenuBar"/>; call <see cref="EndMenuBar"/> only when it returned true.</summary>
    public static bool BeginMenuBar()
    {
        var window = CurrentWindow;
        if (window.SkipItems || (window.Flags & GuiWindowFlags.MenuBar) == 0 || window.DC.MenuBarAppending)
            return false;
        BeginGroup();
        PushID(MenuBarId);
        var bar = window.MenuBarRect;
        var clip = new GuiRect(float.Floor(bar.Min.X + window.WindowBorderSize), bar.Min.Y, float.Floor(bar.Max.X - window.WindowBorderSize), bar.Max.Y);
        clip.ClipWith(window.OuterRectClipped);
        window.BackupClipRect = window.ClipRect;
        window.ClipRect = clip;
        window.DrawList.PushClipRect(clip.Min, clip.Max);
        var dc = window.DC;
        dc.CursorPos = new Vector2(bar.Min.X + dc.MenuBarOffset.X, bar.Min.Y + dc.MenuBarOffset.Y);
        dc.CursorMaxPos = dc.CursorPos;
        dc.CurrLineSize = Vector2.Zero;
        dc.LayoutType = GuiLayoutType.Horizontal;
        dc.IsSameLine = false;
        dc.MenuBarAppending = true;
        dc.NavLayerCurrent = GuiNavLayer.Menu;
        AlignTextToFramePadding();
        return true;
    }

    /// <summary>Ends the menu bar of a <see cref="BeginMenuBar"/> that returned true.</summary>
    public static void EndMenuBar()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (!window.DC.MenuBarAppending)
            return;
        ForwardChildMenuMove(context, window);
        window.DrawList.PopClipRect();
        window.ClipRect = window.BackupClipRect;
        PopID();
        if (!context.GroupStack.IsEmpty)
            context.GroupStack.Last().EmitItem = false;
        EndGroup();
        window.DC.LayoutType = GuiLayoutType.Vertical;
        window.DC.IsSameLine = false;
        window.DC.MenuBarAppending = false;
        window.DC.NavLayerCurrent = GuiNavLayer.Main;
    }

    /// <summary>
    /// Left or Right that found nothing in a menu of this menu bar moves to the next menu of the bar instead: the bar takes the focus back and the
    /// move is made again from its menu in the next frame.
    /// </summary>
    private static void ForwardChildMenuMove(GuiContext context, GuiWindow bar)
    {
        if (!NavMoveRequestButNoResultYet(context) || context.NavMoveDir is not (GuiDir.Left or GuiDir.Right) || (context.NavMoveFlags & GuiNavMoveFlags.Forwarded) != 0
            || context.NavWindow is not { } focused || (focused.Flags & GuiWindowFlags.ChildMenu) == 0)
        {
            return;
        }

        var earliest = focused;
        while (earliest.ParentWindowInBeginStack is { } parent && (parent.Flags & GuiWindowFlags.ChildMenu) != 0)
            earliest = parent;
        if (earliest.ParentWindowInBeginStack != bar)
            return;
        var direction = context.NavMoveDir;
        FocusWindow(bar);
        SetNavID(context, bar, bar.NavLastIds[(int)GuiNavLayer.Menu], GuiNavLayer.Menu, bar.NavRectRel[(int)GuiNavLayer.Menu]);
        NavMoveRequestForward(context, direction);
    }

    /// <summary>Begins a menu in a menu bar or a submenu in a menu; returns true when it is open, then declare its items and call <see cref="EndMenu"/>.</summary>
    public static bool BeginMenu(string label, bool enabled = true)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(label);
        var level = context.BeginPopupStack.Count;
        var menuIsOpen = IsPopupOpenAtLevel(context, id);
        var menusetIsOpen = context.OpenPopupStack.Count > level && context.OpenPopupStack[level].OpenParentId == window.IDStack.Last();
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var position = window.DC.CursorPos;
        var horizontal = window.DC.LayoutType == GuiLayoutType.Horizontal;
        var flags = GuiSelectableFlags.NoHoldingActiveId | GuiSelectableFlags.SelectOnClick | GuiSelectableFlags.DontClosePopups | (enabled ? GuiSelectableFlags.None : GuiSelectableFlags.Disabled);
        Vector2 popupPosition;
        context.ItemIgnorePopupBlock = menusetIsOpen || (window.Flags & GuiWindowFlags.ChildMenu) != 0;
        bool pressed;
        if (horizontal)
        {
            popupPosition = new Vector2(position.X - 1 - float.Floor(style.ItemSpacing.X * Half), position.Y - style.FramePadding.Y + window.MenuBarHeight);
            window.DC.CursorPos.X += float.Floor(style.ItemSpacing.X * Half);
            pressed = Selectable(label, menuIsOpen, flags, new Vector2(labelSize.X, 0));
            window.DC.CursorPos.X += float.Floor(style.ItemSpacing.X * Half);
        }
        else
        {
            popupPosition = new Vector2(window.Pos.X + window.Size.X - window.WindowBorderSize, position.Y - style.WindowPadding.Y);
            var arrow = context.FontSize;
            window.MenuLabelWidth = float.Max(window.MenuLabelWidth, labelSize.X);
            var minWidth = float.Max(window.MenuLabelWidth, window.MenuLabelWidthPrevious) + style.ItemSpacing.X + arrow;
            pressed = Selectable(label, menuIsOpen, flags | GuiSelectableFlags.SpanAvailWidth, new Vector2(minWidth, 0));
            RenderArrow(window.DrawList, new Vector2(float.Max(position.X + minWidth, GetContentRegionMaxAbsolute(window).X) - arrow, position.Y), GetColorU32(GuiCol.Text), GuiDir.Right);
        }

        context.ItemIgnorePopupBlock = false;
        var hovered = enabled && context.HoveredId == id;
        var navFocused = enabled && context.NavId == id && context.NavWindow == window;
        var wantOpen = false;
        var wantClose = false;
        if (!horizontal)
        {
            wantOpen = (hovered || pressed) && !menuIsOpen;
            wantClose = menuIsOpen && !hovered && context.HoveredWindow == window && context.HoveredId != 0 && context.HoveredId != id;
            if (navFocused && context.NavMoveDir == GuiDir.Right && context.NavMoveScoringItems)
            {
                (wantOpen, wantClose) = (!menuIsOpen, false);
                NavMoveRequestCancel(context);
                SetNavCursorVisibleAfterMove(context);
            }
        }
        else if (menuIsOpen && pressed)
        {
            wantClose = true;
        }
        else if (pressed || (hovered && menusetIsOpen && !menuIsOpen) || (navFocused && context.NavJustMovedToId == id && menusetIsOpen && !menuIsOpen))
        {
            wantOpen = true;
        }
        else if (navFocused && context.NavMoveDir == GuiDir.Down && context.NavMoveScoringItems && !menuIsOpen)
        {
            wantOpen = true;
            NavMoveRequestCancel(context);
        }

        if (!enabled)
            wantClose = true;
        if (wantClose && IsPopupOpenAtLevel(context, id))
            ClosePopupToLevel(level, true);
        if (wantOpen && !IsPopupOpenAtLevel(context, id))
            OpenPopupEx(id, GuiPopupFlags.MouseButtonLeft);
        menuIsOpen = IsPopupOpenAtLevel(context, id);
        if (!menuIsOpen)
            return false;
        if (!horizontal && context.FindWindowById(HashString(GetPopupName(context, id), 0)) is { } previous && popupPosition.X + previous.SizeFull.X > context.IO.DisplaySize.X)
            popupPosition.X = float.Max(0, window.Pos.X - previous.SizeFull.X + window.WindowBorderSize);
        SetNextWindowPos(popupPosition);
        return BeginPopupEx(id, MenuPopupFlags);
    }

    /// <summary>Ends the menu of a <see cref="BeginMenu"/> that returned true; Left that found nothing in a submenu closes it.</summary>
    public static void EndMenu()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (context.NavMoveDir == GuiDir.Left && NavMoveRequestButNoResultYet(context) && context.NavWindow == window
            && window.ParentWindowInBeginStack is { DC.LayoutType: GuiLayoutType.Vertical })
        {
            ClosePopupToLevel(context.BeginPopupStack.Count - 1, true);
            NavMoveRequestCancel(context);
        }

        EndPopup();
    }

    /// <summary>A menu item with an optional shortcut text and check mark; returns true when it was clicked, which closes the menus.</summary>
    public static bool MenuItem(string label, string? shortcut = null, bool selected = false, bool enabled = true)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var position = window.DC.CursorPos;
        var flags = GuiSelectableFlags.SelectOnRelease | (enabled ? GuiSelectableFlags.None : GuiSelectableFlags.Disabled);
        var level = context.BeginPopupStack.Count;
        context.ItemIgnorePopupBlock = (context.OpenPopupStack.Count > level && context.OpenPopupStack[level].OpenParentId == window.IDStack.Last()) || (window.Flags & GuiWindowFlags.ChildMenu) != 0;
        bool pressed;
        if (window.DC.LayoutType == GuiLayoutType.Horizontal)
        {
            window.DC.CursorPos.X += float.Floor(style.ItemSpacing.X * Half);
            pressed = Selectable(label, selected, flags, new Vector2(labelSize.X, 0));
            window.DC.CursorPos.X += float.Floor(style.ItemSpacing.X * Half);
            context.ItemIgnorePopupBlock = false;
            return pressed;
        }

        var shortcutWidth = shortcut is null ? 0 : CalcTextSize(shortcut).X;
        window.MenuLabelWidth = float.Max(window.MenuLabelWidth, labelSize.X);
        window.MenuShortcutWidth = float.Max(window.MenuShortcutWidth, shortcutWidth);
        var labelColumn = float.Max(window.MenuLabelWidth, window.MenuLabelWidthPrevious);
        var shortcutColumn = float.Max(window.MenuShortcutWidth, window.MenuShortcutWidthPrevious);
        var spacing = style.ItemSpacing.X;
        var checkWidth = context.FontSize;
        var minWidth = labelColumn + (shortcutColumn > 0 ? spacing + shortcutColumn : 0) + spacing + checkWidth;
        pressed = Selectable(label, false, flags | GuiSelectableFlags.SpanAvailWidth, new Vector2(minWidth, 0));
        context.ItemIgnorePopupBlock = false;
        var right = float.Max(position.X + minWidth, GetContentRegionMaxAbsolute(window).X);
        if (shortcut is not null)
        {
            PushStyleColor(GuiCol.Text, style.Colors[(int)GuiCol.TextDisabled]);
            RenderText(new Vector2(right - checkWidth - spacing - shortcutWidth, position.Y + window.DC.PrevLineTextBaseOffset), shortcut, false);
            PopStyleColor();
        }

        if (selected)
            RenderCheckMark(window.DrawList, new Vector2(right - checkWidth, position.Y + (context.FontSize * (1 - CheckMarkSizeFraction) * Half)), GetColorU32(GuiCol.Text), context.FontSize * CheckMarkSizeFraction);
        return pressed;
    }

    /// <summary>A menu item that toggles <paramref name="selected"/> when it is clicked.</summary>
    public static bool MenuItem(string label, string? shortcut, ref bool selected, bool enabled = true)
    {
        if (!MenuItem(label, shortcut, selected, enabled))
            return false;
        selected = !selected;
        return true;
    }
}
