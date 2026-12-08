// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Switching windows with Ctrl+Tab, or by holding the gamepad's left face button and pressing the bumpers: the chosen window is drawn on top of
/// a dimmed display and gets the focus when the keys are released. A tap of Alt, or of the face button, moves between a window's contents and its
/// menu bar and title bar buttons.
/// </summary>
public static partial class Gui
{
    private const float NavWindowingHighlightDelay = 0.2f;
    private const float NavWindowingListDelay = 0.15f;
    private const float NavWindowingHighlightFadeIn = 0.05f;
    private const float NavWindowingFadeOutSpeed = 10;
    private const float NavWindowingHighlightThickness = 3;
    private const float NavWindowingListMinFraction = 0.2f;
    private const string NavWindowingListName = "###NavWindowingList";
    private const string MainMenuBarListLabel = "(Main menu bar)";
    private const string UntitledListLabel = "(Untitled)";
    private const GuiWindowFlags NavWindowingListFlags = GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoFocusOnAppearing | GuiWindowFlags.NoResize | GuiWindowFlags.NoMove
        | GuiWindowFlags.NoInputs | GuiWindowFlags.AlwaysAutoResize | GuiWindowFlags.NoSavedSettings;

    private static readonly GuiKey[] s_altKeys = [GuiKey.LeftAlt, GuiKey.RightAlt];

    private static void NavUpdateWindowing(GuiContext context, bool keyboard, bool gamepad)
    {
        var io = context.IO;
        GuiWindow? applyFocus = null;
        var applyToggleLayer = false;
        if (context.NavWindowingTarget is null)
            context.NavWindowingHighlightAlpha = float.Max(context.NavWindowingHighlightAlpha - (io.DeltaTime * NavWindowingFadeOutSpeed), 0);
        else
            context.NavWindowingTimer += io.DeltaTime;
        var allowWindowing = context.NavWindow is null || (context.NavWindow.Flags & GuiWindowFlags.NoNavFocus) == 0;
        var tabPressed = io.KeyCtrl && IsKeyPressed(GuiKey.Tab);
        var startWithKeyboard = allowWindowing && context.NavWindowingTarget is null && tabPressed;
        var startWithGamepad = allowWindowing && gamepad && context.NavWindowingTarget is null && IsKeyPressed(GuiKey.GamepadFaceLeft, false);
        if ((startWithKeyboard || startWithGamepad) && (context.NavWindow ?? FindWindowNavFocusable(context, context.Windows.Count - 1, -1, -1)) is { } start)
        {
            context.NavWindowingTarget = start.RootWindow;
            context.NavWindowingTimer = 0;
            context.NavWindowingHighlightAlpha = 0;
            context.NavWindowingToggleLayer = startWithGamepad;
            context.NavInputSource = startWithKeyboard ? GuiInputSource.Keyboard : GuiInputSource.Gamepad;
        }

        if (context.NavWindowingTarget is not null && context.NavInputSource == GuiInputSource.Gamepad)
        {
            context.NavWindowingHighlightAlpha = float.Max(context.NavWindowingHighlightAlpha, float.Clamp((context.NavWindowingTimer - NavWindowingHighlightDelay) / NavWindowingHighlightFadeIn, 0, 1));
            var change = (IsKeyPressed(GuiKey.GamepadL1) ? 1 : 0) - (IsKeyPressed(GuiKey.GamepadR1) ? 1 : 0);
            if (change != 0)
            {
                NavUpdateWindowingTarget(context, change);
                context.NavWindowingHighlightAlpha = 1;
            }

            if (!IsKeyDown(GuiKey.GamepadFaceLeft))
            {
                context.NavWindowingToggleLayer &= context.NavWindowingHighlightAlpha < 1;
                if (context.NavWindowingToggleLayer && context.NavWindow is not null)
                    applyToggleLayer = true;
                else if (!context.NavWindowingToggleLayer)
                    applyFocus = context.NavWindowingTarget;
                context.NavWindowingTarget = null;
            }
        }

        if (context.NavWindowingTarget is not null && context.NavInputSource == GuiInputSource.Keyboard)
        {
            context.NavWindowingHighlightAlpha = float.Max(context.NavWindowingHighlightAlpha, float.Clamp((context.NavWindowingTimer - NavWindowingHighlightDelay) / NavWindowingHighlightFadeIn, 0, 1));
            if (tabPressed)
                NavUpdateWindowingTarget(context, io.KeyShift ? 1 : -1);
            else if (!io.KeyCtrl)
                applyFocus = context.NavWindowingTarget;
        }

        applyToggleLayer |= NavUpdateAltToggle(context, keyboard);
        if (applyFocus is not null && (context.NavWindow is null || applyFocus != context.NavWindow.RootWindow))
        {
            ClearActiveID();
            SetNavCursorVisibleAfterMove(context);
            ClosePopupsOverWindow(context, applyFocus);
            FocusWindow(applyFocus);
            if (applyFocus.NavLastIds[(int)GuiNavLayer.Main] == 0)
                NavInitWindow(context, applyFocus, false);
            if (applyFocus.NavLayersActiveMaskNext == 1 << (int)GuiNavLayer.Menu)
                context.NavLayer = GuiNavLayer.Menu;
        }

        if (applyFocus is not null)
            context.NavWindowingTarget = null;
        if (applyToggleLayer)
            NavApplyToggleLayer(context);
    }

    /// <summary>A press and release of Alt alone toggles the menu layer; typing, other modifiers, other keys or a click in between cancel it.</summary>
    private static bool NavUpdateAltToggle(GuiContext context, bool keyboard)
    {
        var io = context.IO;
        var startedNow = false;
        if (keyboard && (context.NavWindow is null || (context.NavWindow.Flags & GuiWindowFlags.NoNavInputs) == 0))
        {
            foreach (var key in s_altKeys)
            {
                if (context.KeysDownDuration[(int)key] != 0)
                    continue;
                (startedNow, context.NavWindowingToggleLayer, context.NavWindowingToggleKey, context.NavInputSource) = (true, true, key, GuiInputSource.Keyboard);
                break;
            }
        }

        if (!context.NavWindowingToggleLayer || context.NavInputSource != GuiInputSource.Keyboard)
            return false;
        if (!io.InputQueueCharacters.IsEmpty || io.KeyCtrl || io.KeyShift || io.KeySuper || (!startedNow && AnyOtherKeyPressed(context)))
            context.NavWindowingToggleLayer = false;
        for (var button = 0; button < context.MouseClicked.Length; ++button)
            context.NavWindowingToggleLayer &= !context.MouseClicked[button];
        var apply = context.NavWindowingToggleLayer && IsKeyReleased(context.NavWindowingToggleKey) && (context.ActiveId == 0 || context.ActiveIdAllowOverlap);
        if (!IsKeyDown(context.NavWindowingToggleKey))
            context.NavWindowingToggleLayer = false;
        return apply;
    }

    private static bool AnyOtherKeyPressed(GuiContext context)
    {
        for (var key = GuiKey.None + 1; key < GuiKey.Count; ++key)
        {
            if (context.KeysDownDuration[(int)key] == 0 && !key.IsModifier())
                return true;
        }

        return false;
    }

    /// <summary>
    /// Moves between the contents and the menu layer of the focused window, going up from child windows without a menu layer; a window without
    /// one goes to the main menu bar.
    /// </summary>
    private static void NavApplyToggleLayer(GuiContext context)
    {
        ClearActiveID();
        var window = context.NavWindow;
        while (window is { ParentWindow: { } parent } && (window.NavLayersActiveMask & (1 << (int)GuiNavLayer.Menu)) == 0
            && (window.Flags & (GuiWindowFlags.ChildWindow | GuiWindowFlags.Popup | GuiWindowFlags.ChildMenu)) == GuiWindowFlags.ChildWindow)
        {
            window = parent;
        }

        if (window is not null && window != context.NavWindow)
            FocusWindow(window);
        var hasMenuLayer = window is not null && (window.NavLayersActiveMask & (1 << (int)GuiNavLayer.Menu)) != 0;
        if (!hasMenuLayer && context.NavLayer == GuiNavLayer.Main && context.MainMenuBarFrame >= context.FrameCount - 1 && context.FindWindowById(s_mainMenuBarId) is { } mainMenuBar)
        {
            FocusWindow(mainMenuBar);
            mainMenuBar.NavLastIds[(int)GuiNavLayer.Menu] = 0;
            NavRestoreLayer(context, GuiNavLayer.Menu);
            SetNavCursorVisibleAfterMove(context);
            return;
        }

        if (context.NavWindow is not { } focused)
            return;
        var layer = hasMenuLayer && context.NavLayer == GuiNavLayer.Main ? GuiNavLayer.Menu : GuiNavLayer.Main;
        if (layer == context.NavLayer)
            return;
        if (layer == GuiNavLayer.Menu)
            focused.NavLastIds[(int)GuiNavLayer.Menu] = 0;
        NavRestoreLayer(context, layer);
        SetNavCursorVisibleAfterMove(context);
    }

    private static void NavUpdateWindowingTarget(GuiContext context, int direction)
    {
        var target = context.NavWindowingTarget!;
        if ((target.Flags & GuiWindowFlags.Modal) != 0)
            return;
        var current = context.Windows.IndexOf(target);
        var next = FindWindowNavFocusable(context, current + direction, int.MinValue, direction)
            ?? FindWindowNavFocusable(context, direction < 0 ? context.Windows.Count - 1 : 0, current, direction);
        if (next is not null)
            context.NavWindowingTarget = next;
        context.NavWindowingToggleLayer = false;
    }

    /// <summary>The first window from <paramref name="start"/> on, in the focus order from back to front, that Ctrl+Tab can focus.</summary>
    private static GuiWindow? FindWindowNavFocusable(GuiContext context, int start, int stop, int direction)
    {
        var windows = context.Windows;
        for (var index = start; index >= 0 && index < windows.Count && index != stop; index += direction)
        {
            if (IsWindowNavFocusable(windows[index]))
                return windows[index];
        }

        return null;
    }

    private static bool IsWindowNavFocusable(GuiWindow window) =>
        (window.Active || window.WasActive) && window.ParentWindow is null && !window.IsDockHost && !window.IsFallbackWindow
        && (window.Flags & (GuiWindowFlags.NoNavFocus | GuiWindowFlags.Popup | GuiWindowFlags.Tooltip | GuiWindowFlags.ChildWindow)) == 0;

    /// <summary>Gives the focus to the front-most window that can take it, other than <paramref name="ignore"/>, or to none.</summary>
    internal static void FocusTopMostWindow(GuiContext context, GuiWindow? ignore)
    {
        for (var index = context.Windows.Count - 1; index >= 0; --index)
        {
            var window = context.Windows[index];
            if (window != ignore && IsWindowNavFocusable(window) && (window.Flags & GuiWindowFlags.NoMouseInputs) == 0)
            {
                FocusWindow(window);
                return;
            }
        }

        FocusWindow(null);
    }

    /// <summary>The list of windows that shows while Ctrl+Tab is held for a moment.</summary>
    private static void NavUpdateWindowingOverlay(GuiContext context)
    {
        context.NavWindowingListWindow = null;
        if (context.NavWindowingTarget is not { } target || context.NavWindowingTimer < NavWindowingListDelay)
            return;
        var display = context.IO.DisplaySize;
        SetNextWindowSizeConstraints(display * NavWindowingListMinFraction, new Vector2(float.MaxValue));
        SetNextWindowPos(display * Half, GuiCond.Always, new Vector2(Half));
        PushStyleVar(GuiStyleVar.WindowPadding, context.Style.WindowPadding * 2);
        Begin(NavWindowingListName, NavWindowingListFlags);
        context.NavWindowingListWindow = context.CurrentWindow;
        for (var index = context.Windows.Count - 1; index >= 0; --index)
        {
            var window = context.Windows[index];
            if (!IsWindowNavFocusable(window))
                continue;
            var label = FindRenderedText(window.Name);
            if (label.IsEmpty)
                label = window.ID == s_mainMenuBarId ? MainMenuBarListLabel : UntitledListLabel;
            PushID((int)window.ID);
            Selectable(label, window == target);
            PopID();
        }

        End();
        PopStyleVar();
    }

    /// <summary>The window Ctrl+Tab chose, which <see cref="Render"/> draws on top of a dimmed display with a frame around it.</summary>
    private static GuiWindow? GetNavWindowingRenderTarget(GuiContext context)
    {
        if (context.NavWindowingTarget is not { } target || context.NavWindowingHighlightAlpha <= 0)
            return null;
        var root = target.RootWindowDockTree;
        var alpha = context.NavWindowingHighlightAlpha;
        var dim = context.NavWindowingDimDrawList;
        dim.AddRectFilled(Vector2.Zero, context.IO.DisplaySize, GuiColor.Pack(context.Style.Colors[(int)GuiCol.NavWindowingDimBg] * new Vector4(1, 1, 1, alpha)));
        var drawList = target.DrawList;
        drawList.PushClipRectFullScreen();
        drawList.AddRect(target.Pos, target.Pos + target.Size, GuiColor.Pack(context.Style.Colors[(int)GuiCol.NavWindowingHighlight] * new Vector4(1, 1, 1, alpha)),
            target.WindowRounding, GuiDrawFlags.None, NavWindowingHighlightThickness);
        drawList.PopClipRect();
        return root;
    }
}
