// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Keyboard and gamepad navigation: the arrows or the d-pad move the focus to the closest item in that direction, Tab moves in the order of the
/// items, Space and Enter use the focused item, Escape goes back. Requests made in <see cref="NewFrame"/> are scored while the items are declared,
/// and the result is applied at the start of the next frame.
/// </summary>
public static partial class Gui
{
    private const float NavScoreInsetLow = 0.2f;
    private const float NavScoreInsetHigh = 0.8f;
    private const float NavOffAxisWeight = 1000;
    private const float NavCursorDistance = 3;
    private const float NavScrollSpeedInFonts = 100;
    private const float NavGamepadClampInFonts = 0.5f;
    private const float NavTweakStep = 0.01f;
    private const float NavTweakSlowFactor = 0.1f;
    private const float NavTweakFastFactor = 10;
    private const double NavTweakIntegerRange = 100;
    private const int NavDirCount = 4;

    private static readonly GuiKey[] s_navArrowKeys = [GuiKey.LeftArrow, GuiKey.RightArrow, GuiKey.UpArrow, GuiKey.DownArrow];
    private static readonly GuiKey[] s_navDpadKeys = [GuiKey.GamepadDpadLeft, GuiKey.GamepadDpadRight, GuiKey.GamepadDpadUp, GuiKey.GamepadDpadDown];
    private static readonly GuiKey[] s_navKeyboardKeys = [GuiKey.LeftArrow, GuiKey.RightArrow, GuiKey.UpArrow, GuiKey.DownArrow, GuiKey.Space, GuiKey.Enter, GuiKey.KeypadEnter,
        GuiKey.Escape, GuiKey.Tab, GuiKey.PageUp, GuiKey.PageDown, GuiKey.Home, GuiKey.End];

    /// <summary>Makes the last item the one that gets the keyboard focus when its window appears; call it right after the item.</summary>
    public static void SetItemDefaultFocus()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (!window.Appearing || context.NavWindow != window || context.LastItemId == 0 || context.NavLayer != window.DC.NavLayerCurrent
            || (!context.NavInitRequest && context.NavInitResult.Id == 0))
        {
            return;
        }

        context.NavInitRequest = false;
        NavApplyItemToResult(window, context.LastItemId, context.LastItemRect, context.LastItemFlags, ref context.NavInitResult);
        if (!window.ClipRect.Contains(context.LastItemRect))
            ScrollToRect(context, window, context.LastItemRect);
    }

    /// <summary>Shows or hides the rectangle around the item with the keyboard focus.</summary>
    public static void SetNavCursorVisible(bool visible) => Context.NavCursorVisible = visible;

    /// <summary>True when an item has the keyboard focus and its rectangle shows.</summary>
    public static bool IsAnyItemFocused()
    {
        var context = Context;
        return context.NavId != 0 && context.NavCursorVisible;
    }

    /// <summary>Turns an option of <see cref="GuiItemFlags"/> on or off for the items that follow, until <see cref="PopItemFlag"/>.</summary>
    public static void PushItemFlag(GuiItemFlags option, bool enabled)
    {
        var context = Context;
        context.ItemFlagsStack.Add(context.ItemFlagsCurrent);
        context.ItemFlagsCurrent = enabled ? context.ItemFlagsCurrent | option : context.ItemFlagsCurrent & ~option;
    }

    /// <summary>Undoes the last <see cref="PushItemFlag"/>.</summary>
    public static void PopItemFlag()
    {
        var context = Context;
        if (context.ItemFlagsStack.IsEmpty)
        {
            context.IO.Warn("Gui.PopItemFlag() was called more often than Gui.PushItemFlag().");
            return;
        }

        context.ItemFlagsCurrent = context.ItemFlagsStack.Last();
        context.ItemFlagsStack.RemoveLast();
    }

    /// <summary>Lets Tab stop at the items that follow, or not, until <see cref="PopTabStop"/>.</summary>
    public static void PushTabStop(bool tabStop) => PushItemFlag(GuiItemFlags.NoTabStop, !tabStop);

    /// <summary>Undoes the last <see cref="PushTabStop"/>.</summary>
    public static void PopTabStop() => PopItemFlag();

    internal static bool IsNavKeyboardActive(GuiIO io) => (io.ConfigFlags & GuiConfigFlags.NavEnableKeyboard) != 0;

    internal static bool IsNavGamepadActive(GuiIO io) => (io.ConfigFlags & GuiConfigFlags.NavEnableGamepad) != 0 && (io.BackendFlags & GuiBackendFlags.HasGamepad) != 0;

    /// <summary>Applies the navigation results of the last frame and turns the keys pressed in this frame into requests.</summary>
    private static void NavUpdate(GuiContext context)
    {
        var io = context.IO;
        var keyboard = IsNavKeyboardActive(io);
        var gamepad = IsNavGamepadActive(io);
        NavUpdateInputSource(context, keyboard, gamepad);
        context.NavIdIsAlive = false;
        context.NavJustMovedToId = 0;
        context.NavJustMovedToFocusScopeId = context.NavJustMovedFromFocusScopeId = 0;
        if (context.NavInitResult.Id != 0)
            NavInitRequestApplyResult(context);
        context.NavInitRequest = false;
        context.NavInitRequestFromMove = false;
        context.NavInitResult.Clear();
        if (context.NavMoveSubmitted)
            NavMoveRequestApplyResult(context, keyboard);
        context.NavMoveSubmitted = false;
        context.NavMoveScoringItems = false;
        context.NavTabbingCounter = 0;
        NavUpdateWindowing(context, keyboard, gamepad);
        io.NavActive = (keyboard || gamepad) && context.NavWindow is { } focused && (focused.Flags & GuiWindowFlags.NoNavInputs) == 0;
        io.NavVisible = (io.NavActive && context.NavId != 0 && context.NavCursorVisible) || context.NavWindowingTarget is not null;
        NavUpdateCancelRequest(context, keyboard, gamepad);
        NavUpdateActivation(context, keyboard, gamepad);
        NavUpdateCreateMoveRequest(context, keyboard, gamepad);
        if (context.NavMoveDir == GuiDir.None)
            NavUpdateCreateTabbingRequest(context, keyboard);
        NavUpdateScrolling(context, gamepad);
    }

    /// <summary>Remembers whether the keyboard or the gamepad was used last; the mouse hides the navigation cursor when it clicks.</summary>
    private static void NavUpdateInputSource(GuiContext context, bool keyboard, bool gamepad)
    {
        var io = context.IO;
        if (io.MouseDelta.X != 0 || io.MouseDelta.Y != 0)
            context.NavHighlightItemUnderNav = false;
        for (var button = 0; button < context.MouseClicked.Length; ++button)
        {
            if (!context.MouseClicked[button])
                continue;
            context.NavHighlightItemUnderNav = false;
            context.NavCursorVisible = false;
        }

        if (keyboard)
        {
            foreach (var key in s_navKeyboardKeys)
            {
                if (context.KeysDownDuration[(int)key] == 0)
                    context.NavInputSource = GuiInputSource.Keyboard;
            }
        }

        if (gamepad)
        {
            for (var key = GuiKey.GamepadStart; key <= GuiKey.GamepadRStickDown; ++key)
            {
                if (context.KeysDownDuration[(int)key] == 0)
                    context.NavInputSource = GuiInputSource.Gamepad;
            }
        }
    }

    private static void NavInitRequestApplyResult(GuiContext context)
    {
        ref var result = ref context.NavInitResult;
        if (context.NavWindow is not { } window || result.Window != window)
            return;
        if (context.NavId != result.Id)
            SetNavJustMovedTo(context, result, GuiKey.None, false);
        SetNavID(context, window, result.Id, result.Layer, result.RectRel);
        context.NavFocusScopeId = result.FocusScopeId;
        context.NavIdIsAlive = true;
        if (context.NavInitRequestFromMove)
            SetNavCursorVisibleAfterMove(context);
    }

    private static void NavMoveRequestApplyResult(GuiContext context, bool keyboard)
    {
        var tabbing = (context.NavMoveFlags & GuiNavMoveFlags.Tabbing) != 0;
        var result = context.NavMoveResult;
        if (tabbing && result.Id == 0 && (context.NavTabbingCounter == 1 || context.NavTabbingDir == 0) && context.NavTabbingFirst.Id != 0)
            result = context.NavTabbingFirst;
        if (result.Id == 0 || result.Window is not { } window)
        {
            if (context.NavId != 0 && !tabbing)
                SetNavCursorVisibleAfterMove(context);
            return;
        }

        if (result.Layer == GuiNavLayer.Main)
        {
            ScrollToRect(context, window, result.Rect);
            if ((context.NavMoveFlags & GuiNavMoveFlags.ScrollToEdgeY) != 0)
                SetScrollY(window, context.NavMoveDir == GuiDir.Up ? window.ScrollMax.Y : 0);
        }

        context.NavWindow = window;
        if (context.ActiveId != result.Id)
            ClearActiveID();
        if (context.NavId != result.Id || (context.NavMoveFlags & GuiNavMoveFlags.PageMove) != 0)
            SetNavJustMovedTo(context, result, context.NavMoveKeyMods, tabbing);
        SetNavID(context, window, result.Id, result.Layer, result.RectRel);
        context.NavFocusScopeId = result.FocusScopeId;
        if (tabbing && (result.Flags & GuiItemFlags.Inputable) != 0)
        {
            context.NavNextActivateId = result.Id;
            context.NavNextActivateFlags = GuiActivateFlags.PreferInput | GuiActivateFlags.FromTabbing;
        }

        if (!tabbing || keyboard)
            SetNavCursorVisibleAfterMove(context);
    }

    /// <summary>Escape or the gamepad's cancel button: stops the active item, leaves the menu layer or a child window, closes a popup, or drops the focus.</summary>
    private static void NavUpdateCancelRequest(GuiContext context, bool keyboard, bool gamepad)
    {
        var escape = IsKeyPressed(GuiKey.Escape, false) && !IsKeyOwnedByShortcut(context, GuiKey.Escape);
        var cancel = (keyboard && escape) || (gamepad && IsKeyPressed(GuiKey.GamepadFaceRight, false));
        if (!cancel && !escape)
            return;
        if (context.ActiveId != 0)
        {
            if (cancel && !context.ActiveIdUsingKeyboard)
            {
                ClearActiveID();
                ConsumeCancelKeys(context);
            }

            return;
        }

        var focused = context.NavWindow;
        if (cancel && focused is not null && context.NavLayer != GuiNavLayer.Main)
        {
            NavRestoreLayer(context, GuiNavLayer.Main);
            SetNavCursorVisibleAfterMove(context);
        }
        else if (cancel && focused is not null && (focused.Flags & (GuiWindowFlags.ChildWindow | GuiWindowFlags.Popup)) == GuiWindowFlags.ChildWindow && focused.ParentWindow is { } parent)
        {
            FocusWindow(parent);
            SetNavID(context, parent, focused.ID, GuiNavLayer.Main, RectAbsToRel(parent, new GuiRect(focused.Pos, focused.Pos + focused.Size)));
            SetNavCursorVisibleAfterMove(context);
        }
        else if (!context.OpenPopupStack.IsEmpty && context.OpenPopupStack.Last().Window is { } popup && (popup.Flags & GuiWindowFlags.Modal) == 0)
        {
            ClosePopupToLevel(context.OpenPopupStack.Count - 1, true);
        }
        else if (cancel)
        {
            if (focused is not null && ((focused.Flags & GuiWindowFlags.Popup) != 0 || (focused.Flags & GuiWindowFlags.ChildWindow) == 0))
                focused.NavLastIds[(int)GuiNavLayer.Main] = 0;
            context.NavId = 0;
        }
        else
        {
            return;
        }

        ConsumeCancelKeys(context);
    }

    /// <summary>Makes Escape and the gamepad's cancel button read as not pressed for the rest of the frame, once navigation used them.</summary>
    private static void ConsumeCancelKeys(GuiContext context)
    {
        if (context.KeysDownDuration[(int)GuiKey.Escape] == 0)
            context.KeysDownDuration[(int)GuiKey.Escape] = float.Epsilon;
        if (context.KeysDownDuration[(int)GuiKey.GamepadFaceRight] == 0)
            context.KeysDownDuration[(int)GuiKey.GamepadFaceRight] = float.Epsilon;
    }

    /// <summary>Space or the gamepad's activate button use the focused item; Enter or the gamepad's input button start typing into it.</summary>
    private static void NavUpdateActivation(GuiContext context, bool keyboard, bool gamepad)
    {
        context.NavActivateId = 0;
        context.NavActivateDownId = 0;
        context.NavActivatePressedId = 0;
        context.NavActivateFlags = GuiActivateFlags.None;
        if (context.NavId != 0 && context.NavCursorVisible && context.NavWindowingTarget is null && context.NavWindow is { } window && (window.Flags & GuiWindowFlags.NoNavInputs) == 0)
        {
            var activateDown = (keyboard && IsKeyDown(GuiKey.Space) && !IsKeyOwnedByShortcut(context, GuiKey.Space)) || (gamepad && IsKeyDown(GuiKey.GamepadFaceDown));
            var activatePressed = activateDown && ((keyboard && IsKeyPressed(GuiKey.Space, false)) || (gamepad && IsKeyPressed(GuiKey.GamepadFaceDown, false)));
            var inputDown = (keyboard && (IsKeyDown(GuiKey.Enter) || IsKeyDown(GuiKey.KeypadEnter))) || (gamepad && IsKeyDown(GuiKey.GamepadFaceUp));
            var inputPressed = inputDown && ((keyboard && (IsKeyPressed(GuiKey.Enter, false) || IsKeyPressed(GuiKey.KeypadEnter, false))) || (gamepad && IsKeyPressed(GuiKey.GamepadFaceUp, false)));
            var free = context.ActiveId == 0 || context.ActiveId == context.NavId;
            if (context.ActiveId == 0 && activatePressed)
                (context.NavActivateId, context.NavActivateFlags) = (context.NavId, GuiActivateFlags.PreferTweak);
            if (free && inputPressed)
                (context.NavActivateId, context.NavActivateFlags) = (context.NavId, GuiActivateFlags.PreferInput);
            if (free && (activateDown || inputDown))
                context.NavActivateDownId = context.NavId;
            if (free && (activatePressed || inputPressed))
                context.NavActivatePressedId = context.NavId;
        }

        if (context.NavNextActivateId != 0)
        {
            context.NavActivateId = context.NavActivateDownId = context.NavActivatePressedId = context.NavNextActivateId;
            context.NavActivateFlags = context.NavNextActivateFlags;
        }

        context.NavNextActivateId = 0;
    }

    private static void NavUpdateCreateMoveRequest(GuiContext context, bool keyboard, bool gamepad)
    {
        context.NavMoveDir = GuiDir.None;
        context.NavMoveFlags = GuiNavMoveFlags.None;
        context.NavScoringRectReady = false;
        var window = context.NavWindow;
        if (window is null || context.NavWindowingTarget is not null || (window.Flags & GuiWindowFlags.NoNavInputs) != 0)
        {
            context.NavMoveForwardDir = GuiDir.None;
            return;
        }

        var rectRel = context.NavId != 0 ? window.NavRectRel[(int)context.NavLayer] : default;
        if (context.NavMoveForwardDir != GuiDir.None)
        {
            context.NavMoveDir = context.NavMoveForwardDir;
            context.NavMoveFlags = GuiNavMoveFlags.Forwarded;
            if (context.NavMoveForwardHasRect)
                rectRel = context.NavMoveForwardRectRel;
            context.NavMoveForwardDir = GuiDir.None;
            context.NavMoveForwardHasRect = false;
        }
        else
        {
            context.NavMoveDir = ReadNavDirection(context, keyboard, gamepad);
            if (context.NavMoveDir == GuiDir.None && keyboard && context.ActiveId == 0 && context.NavLayer == GuiNavLayer.Main)
                ReadNavPageKeys(context, window, ref rectRel);
        }

        if (context.NavMoveDir == GuiDir.None)
            return;
        context.NavMoveSubmitted = true;
        context.NavMoveScoringItems = true;
        context.NavMoveKeyMods = context.IO.KeyMods;
        context.NavMoveResult.Clear();
        context.NavScoringRectRel = rectRel;
        if (context.NavId != 0)
            return;
        context.NavInitRequest = true;
        context.NavInitRequestFromMove = true;
        context.NavInitResult.Clear();
        context.NavCursorVisible = true;
    }

    private static GuiDir ReadNavDirection(GuiContext context, bool keyboard, bool gamepad)
    {
        for (var direction = 0; direction < NavDirCount; ++direction)
        {
            if ((context.ActiveIdUsingNavDirMask & (1 << direction)) != 0)
                continue;
            if (((keyboard && IsKeyPressed(s_navArrowKeys[direction])) || (gamepad && IsKeyPressed(s_navDpadKeys[direction])))
                && !IsKeyOwnedByShortcut(context, s_navArrowKeys[direction]))
            {
                return (GuiDir)direction;
            }
        }

        return GuiDir.None;
    }

    /// <summary>
    /// Page Up and Page Down score from a rectangle a page away, toward the current item, so they land on the last item of the page; Home and End
    /// score from the top or the bottom edge of the contents and scroll there.
    /// </summary>
    private static void ReadNavPageKeys(GuiContext context, GuiWindow window, ref GuiRect rectRel)
    {
        if ((window.NavLayersActiveMask & (1 << (int)GuiNavLayer.Main)) == 0)
            return;
        var page = float.Max(0, window.InnerRect.Height - context.FontSize + context.Style.ItemSpacing.Y);
        if (IsKeyPressed(GuiKey.PageUp))
            (context.NavMoveDir, context.NavMoveFlags, rectRel) = (GuiDir.Down, GuiNavMoveFlags.AllowCurrentNavId | GuiNavMoveFlags.PageMove, Translated(rectRel, -page));
        else if (IsKeyPressed(GuiKey.PageDown))
            (context.NavMoveDir, context.NavMoveFlags, rectRel) = (GuiDir.Up, GuiNavMoveFlags.AllowCurrentNavId | GuiNavMoveFlags.PageMove, Translated(rectRel, page));
        else if (IsKeyPressed(GuiKey.Home))
            (context.NavMoveDir, context.NavMoveFlags, rectRel) = (GuiDir.Down, GuiNavMoveFlags.AllowCurrentNavId | GuiNavMoveFlags.ScrollToEdgeY, AtHeight(rectRel, 0));
        else if (IsKeyPressed(GuiKey.End))
            (context.NavMoveDir, context.NavMoveFlags, rectRel) = (GuiDir.Up, GuiNavMoveFlags.AllowCurrentNavId | GuiNavMoveFlags.ScrollToEdgeY, AtHeight(rectRel, window.ContentSize.Y));

        static GuiRect Translated(GuiRect rect, float offsetY) => new(rect.Min.X, rect.Min.Y + offsetY, rect.Max.X, rect.Max.Y + offsetY);

        static GuiRect AtHeight(GuiRect rect, float y) => new(rect.Min.X, y, rect.Max.X, y);
    }

    /// <summary>Tab and Shift+Tab move in the order of the items; without keyboard navigation they only stop at text fields, drags and sliders.</summary>
    private static void NavUpdateCreateTabbingRequest(GuiContext context, bool keyboard)
    {
        var io = context.IO;
        var window = context.NavWindow;
        if (window is null || context.NavWindowingTarget is not null || (window.Flags & GuiWindowFlags.NoNavInputs) != 0)
            return;
        if (!IsKeyPressed(GuiKey.Tab) || io.KeyCtrl || io.KeyAlt || context.ActiveIdUsingTab)
            return;
        var stayOnCurrent = keyboard ? !context.NavCursorVisible && context.ActiveId == 0 : context.ActiveId == 0;
        context.NavTabbingDir = io.KeyShift ? -1 : stayOnCurrent ? 0 : 1;
        context.NavMoveSubmitted = true;
        context.NavMoveScoringItems = true;
        context.NavMoveFlags = GuiNavMoveFlags.Tabbing;
        context.NavMoveKeyMods = io.KeyMods;
        context.NavMoveResult.Clear();
        context.NavTabbingFirst.Clear();
        context.NavTabbingCounter = -1;
    }

    /// <summary>Scrolls windows without items with the arrows, and any window with the gamepad's left stick.</summary>
    private static void NavUpdateScrolling(GuiContext context, bool gamepad)
    {
        if (context.NavWindow is not { } window || (window.Flags & GuiWindowFlags.NoNavInputs) != 0 || context.NavWindowingTarget is not null)
            return;
        var speed = float.Round(context.FontSize * NavScrollSpeedInFonts * context.IO.DeltaTime);
        var direction = context.NavMoveDir;
        if (window.NavLayersActiveMask == 0 && direction != GuiDir.None && (context.NavMoveFlags & GuiNavMoveFlags.Tabbing) == 0)
        {
            var sign = direction is GuiDir.Left or GuiDir.Up ? -1 : 1;
            if (direction is GuiDir.Left or GuiDir.Right)
                SetScrollX(window, float.Floor(window.Scroll.X + (sign * speed)));
            else
                SetScrollY(window, float.Floor(window.Scroll.Y + (sign * speed)));
            NavMoveRequestCancel(context);
        }

        if (!gamepad)
            return;
        var io = context.IO;
        var stickX = io.GetKeyAnalog(GuiKey.GamepadLStickRight) - io.GetKeyAnalog(GuiKey.GamepadLStickLeft);
        var stickY = io.GetKeyAnalog(GuiKey.GamepadLStickDown) - io.GetKeyAnalog(GuiKey.GamepadLStickUp);
        var factor = IsKeyDown(GuiKey.GamepadL1) ? NavTweakSlowFactor : IsKeyDown(GuiKey.GamepadR1) ? NavTweakFastFactor : 1;
        if (stickX != 0 && window.ScrollbarX)
            SetScrollX(window, float.Floor(window.Scroll.X + (stickX * speed * factor)));
        if (stickY != 0)
            SetScrollY(window, float.Floor(window.Scroll.Y + (stickY * speed * factor)));
    }

    /// <summary>
    /// Called by <see cref="ItemAdd"/> for every item of the focused window: picks the first item of an init request, scores the item for a move
    /// or a Tab, and remembers where the focused item is.
    /// </summary>
    private static void NavProcessItem(GuiContext context, GuiWindow window, uint id, GuiRect rect, GuiItemFlags flags)
    {
        var layer = window.DC.NavLayerCurrent;
        var enabled = context.DisabledStackSize == 0;
        if (context.NavInitRequest && context.NavLayer == layer && enabled)
        {
            var preferred = (flags & GuiItemFlags.NoNavDefaultFocus) == 0;
            if (preferred || context.NavInitResult.Id == 0)
                NavApplyItemToResult(window, id, rect, flags, ref context.NavInitResult);
            if (preferred)
                context.NavInitRequest = false;
        }

        if (context.NavMoveScoringItems && enabled && context.NavLayer == layer)
        {
            if ((context.NavMoveFlags & GuiNavMoveFlags.Tabbing) != 0)
                NavProcessItemForTabbing(context, window, id, rect, flags);
            else if ((context.NavId != id || (context.NavMoveFlags & GuiNavMoveFlags.AllowCurrentNavId) != 0) && NavScoreItem(context, window, id, rect))
                NavApplyItemToResult(window, id, rect, flags, ref context.NavMoveResult);
        }

        if (context.NavId != id)
            return;
        context.NavLayer = layer;
        context.NavIdIsAlive = true;
        window.NavRectRel[(int)layer] = RectAbsToRel(window, rect);
    }

    /// <summary>Tab: the item after the focused one, wrapping to the first. Shift+Tab: the last item before it, or the last item of all.</summary>
    private static void NavProcessItemForTabbing(GuiContext context, GuiWindow window, uint id, GuiRect rect, GuiItemFlags flags)
    {
        var canStop = (flags & GuiItemFlags.NoTabStop) == 0 && (IsNavKeyboardActive(context.IO) || (flags & GuiItemFlags.Inputable) != 0);
        switch (context.NavTabbingDir)
        {
            case > 0:
                if (canStop && context.NavTabbingFirst.Id == 0)
                    NavApplyItemToResult(window, id, rect, flags, ref context.NavTabbingFirst);
                if (canStop && context.NavTabbingCounter > 0 && --context.NavTabbingCounter == 0)
                {
                    NavApplyItemToResult(window, id, rect, flags, ref context.NavMoveResult);
                    context.NavMoveScoringItems = false;
                }
                else if (context.NavId == id)
                {
                    context.NavTabbingCounter = 1;
                }

                break;
            case < 0:
                if (context.NavId == id)
                {
                    if (context.NavMoveResult.Id != 0)
                        context.NavMoveScoringItems = false;
                }
                else if (canStop)
                {
                    NavApplyItemToResult(window, id, rect, flags, ref context.NavMoveResult);
                }

                break;
            default:
                if (canStop && context.NavId == id)
                {
                    NavApplyItemToResult(window, id, rect, flags, ref context.NavMoveResult);
                    context.NavMoveScoringItems = false;
                }

                if (canStop && context.NavTabbingFirst.Id == 0)
                    NavApplyItemToResult(window, id, rect, flags, ref context.NavTabbingFirst);
                break;
        }
    }

    /// <summary>
    /// Scores an item for a directional move: the distance between the boxes, with the vertical extents narrowed so that touching rows still count
    /// as apart; the distance between the centers breaks ties. Only items in the quadrant of the move direction count.
    /// </summary>
    private static bool NavScoreItem(GuiContext context, GuiWindow window, uint id, GuiRect candidate)
    {
        if (!context.NavScoringRectReady)
            NavPrepareScoringRect(context, window);
        var current = context.NavScoringRect;
        var direction = context.NavMoveDir;
        var clip = window.ClipRect;
        if (direction is GuiDir.Left or GuiDir.Right)
        {
            candidate.Min.Y = float.Clamp(candidate.Min.Y, clip.Min.Y, clip.Max.Y);
            candidate.Max.Y = float.Clamp(candidate.Max.Y, clip.Min.Y, clip.Max.Y);
        }
        else
        {
            candidate.Min.X = float.Clamp(candidate.Min.X, clip.Min.X, clip.Max.X);
            candidate.Max.X = float.Clamp(candidate.Max.X, clip.Min.X, clip.Max.X);
        }

        var boxX = DistanceBetweenIntervals(candidate.Min.X, candidate.Max.X, current.Min.X, current.Max.X);
        var boxY = DistanceBetweenIntervals(float.Lerp(candidate.Min.Y, candidate.Max.Y, NavScoreInsetLow), float.Lerp(candidate.Min.Y, candidate.Max.Y, NavScoreInsetHigh),
            float.Lerp(current.Min.Y, current.Max.Y, NavScoreInsetLow), float.Lerp(current.Min.Y, current.Max.Y, NavScoreInsetHigh));
        if (boxY != 0 && boxX != 0)
            boxX = (boxX / NavOffAxisWeight) + (boxX > 0 ? 1 : -1);
        var distanceBox = float.Abs(boxX) + float.Abs(boxY);
        var centerX = candidate.Min.X + candidate.Max.X - (current.Min.X + current.Max.X);
        var centerY = candidate.Min.Y + candidate.Max.Y - (current.Min.Y + current.Max.Y);
        var distanceCenter = float.Abs(centerX) + float.Abs(centerY);
        var (axialX, axialY, distanceAxial) = (0f, 0f, 0f);
        GuiDir quadrant;
        if (boxX != 0 || boxY != 0)
            (axialX, axialY, distanceAxial, quadrant) = (boxX, boxY, distanceBox, QuadrantOf(boxX, boxY));
        else if (centerX != 0 || centerY != 0)
            (axialX, axialY, distanceAxial, quadrant) = (centerX, centerY, distanceCenter, QuadrantOf(centerX, centerY));
        else
            quadrant = id < context.NavId ? GuiDir.Left : GuiDir.Right;

        ref var result = ref context.NavMoveResult;
        var best = false;
        if (quadrant == direction)
        {
            if (distanceBox < result.DistBox)
            {
                (result.DistBox, result.DistCenter) = (distanceBox, distanceCenter);
                return true;
            }

            if (distanceBox == result.DistBox)
            {
                if (distanceCenter < result.DistCenter)
                    (result.DistCenter, best) = (distanceCenter, true);
                else if (distanceCenter == result.DistCenter && (direction is GuiDir.Up or GuiDir.Down ? boxY : boxX) < 0)
                    best = true;
            }
        }

        var axialMatch = (direction == GuiDir.Left && axialX < 0) || (direction == GuiDir.Right && axialX > 0) || (direction == GuiDir.Up && axialY < 0) || (direction == GuiDir.Down && axialY > 0);
        if (result.DistBox == float.MaxValue && distanceAxial < result.DistAxial && axialMatch && context.NavLayer == GuiNavLayer.Menu && (window.Flags & GuiWindowFlags.ChildMenu) == 0)
            (result.DistAxial, best) = (distanceAxial, true);
        return best;
    }

    private static float DistanceBetweenIntervals(float candidateMin, float candidateMax, float currentMin, float currentMax) =>
        candidateMax < currentMin ? candidateMax - currentMin : currentMax < candidateMin ? candidateMin - currentMax : 0;

    private static GuiDir QuadrantOf(float deltaX, float deltaY) =>
        float.Abs(deltaX) > float.Abs(deltaY) ? (deltaX > 0 ? GuiDir.Right : GuiDir.Left) : (deltaY > 0 ? GuiDir.Down : GuiDir.Up);

    /// <summary>
    /// The rectangle moves are scored from: the left edge of the focused item, in this frame's scroll position; with the gamepad an item scrolled
    /// out of view is brought back into the visible part first.
    /// </summary>
    private static void NavPrepareScoringRect(GuiContext context, GuiWindow window)
    {
        var rect = RectRelToAbs(window, context.NavScoringRectRel);
        if (context.NavInputSource == GuiInputSource.Gamepad && context.NavLayer == GuiNavLayer.Main && !window.InnerRect.Contains(rect))
        {
            var inner = window.InnerRect;
            var padX = float.Min(inner.Width, context.FontSize * NavGamepadClampInFonts);
            var padY = float.Min(inner.Height, context.FontSize * NavGamepadClampInFonts);
            rect.Min = Vector2.Clamp(rect.Min, inner.Min + new Vector2(padX, padY), Vector2.Max(inner.Min + new Vector2(padX, padY), inner.Max - new Vector2(padX, padY)));
            rect.Max = Vector2.Clamp(rect.Max, rect.Min, Vector2.Max(rect.Min, inner.Max - new Vector2(padX, padY)));
        }

        rect.Min.X = float.Min(rect.Min.X + 1, rect.Max.X);
        rect.Max.X = rect.Min.X;
        context.NavScoringRect = rect;
        context.NavScoringRectReady = true;
    }

    private static void NavApplyItemToResult(GuiWindow window, uint id, GuiRect rect, GuiItemFlags flags, ref GuiNavItemData result)
    {
        result.Window = window;
        result.Id = id;
        result.Layer = window.DC.NavLayerCurrent;
        result.Rect = rect;
        result.RectRel = RectAbsToRel(window, rect);
        result.Flags = flags;
        var context = Context;
        result.FocusScopeId = context.CurrentFocusScopeId;
        result.SelectionUserData = (flags & ItemFlagHasSelectionUserData) != 0 ? context.NextItemData.SelectionUserData : SelectionUserDataInvalid;
    }

    /// <summary>
    /// Wraps a move that found nothing in a popup around to its other edge, in the next frame; <see cref="EndFrame"/> calls it once the items of the
    /// focused window were all scored.
    /// </summary>
    private static void NavEndFrame(GuiContext context)
    {
        if (context.FocusRequestId == uint.MaxValue)
            context.FocusRequestId = 0;
        if (!NavMoveRequestButNoResultYet(context) || (context.NavMoveFlags & GuiNavMoveFlags.Forwarded) != 0 || context.NavWindow is not { } window
            || (window.Flags & GuiWindowFlags.Popup) == 0 || context.NavMoveDir is not (GuiDir.Up or GuiDir.Down))
        {
            return;
        }

        var rect = window.NavRectRel[(int)context.NavLayer];
        var edge = context.NavMoveDir == GuiDir.Down ? -1 : window.ContentSize.Y + 1;
        NavMoveRequestForward(context, context.NavMoveDir);
        context.NavMoveForwardHasRect = true;
        context.NavMoveForwardRectRel = new GuiRect(rect.Min.X, edge, rect.Max.X, edge);
    }

    internal static bool NavMoveRequestButNoResultYet(GuiContext context) => context.NavMoveScoringItems && context.NavMoveResult.Id == 0;

    internal static void NavMoveRequestCancel(GuiContext context)
    {
        context.NavMoveSubmitted = false;
        context.NavMoveScoringItems = false;
    }

    /// <summary>Drops the move of this frame and makes it again in the next frame, for example from a menu bar after a child menu found nothing.</summary>
    internal static void NavMoveRequestForward(GuiContext context, GuiDir direction)
    {
        NavMoveRequestCancel(context);
        context.NavMoveForwardDir = direction;
        context.NavMoveForwardHasRect = false;
    }

    /// <summary>Remembers where navigation moved to in this frame, with the modifiers held, for the selection of a multi-select list.</summary>
    private static void SetNavJustMovedTo(GuiContext context, in GuiNavItemData result, GuiKey keyMods, bool tabbing)
    {
        context.NavJustMovedFromFocusScopeId = context.NavFocusScopeId;
        context.NavJustMovedToId = result.Id;
        context.NavJustMovedToFocusScopeId = result.FocusScopeId;
        context.NavJustMovedToKeyMods = keyMods;
        context.NavJustMovedToIsTabbing = tabbing;
        context.NavJustMovedToHasSelectionData = (result.Flags & ItemFlagHasSelectionUserData) != 0;
    }

    internal static void SetNavID(GuiContext context, GuiWindow window, uint id, GuiNavLayer layer, GuiRect rectRel)
    {
        context.NavFocusScopeId = window.ID;
        context.NavId = id;
        context.NavLayer = layer;
        window.NavLastIds[(int)layer] = id;
        window.NavRectRel[(int)layer] = rectRel;
    }

    /// <summary>Gives the item the keyboard focus, as a click does; the item must be the last one of <paramref name="window"/> for its place to be known.</summary>
    internal static void SetFocusID(uint id, GuiWindow window)
    {
        var context = Context;
        context.NavWindow = window;
        var layer = window.DC.NavLayerCurrent;
        context.NavFocusScopeId = context.CurrentFocusScopeId;
        context.NavId = id;
        context.NavLayer = layer;
        window.NavLastIds[(int)layer] = id;
        if (context.LastItemId == id)
            window.NavRectRel[(int)layer] = RectAbsToRel(window, context.LastItemRect);
        context.NavHighlightItemUnderNav = context.ActiveIdSource is GuiInputSource.Keyboard or GuiInputSource.Gamepad;
    }

    private static void SetNavCursorVisibleAfterMove(GuiContext context)
    {
        context.NavCursorVisible = true;
        context.NavHighlightItemUnderNav = true;
    }

    /// <summary>Starts picking the first item of a window that got the focus, unless it should get back the item it had.</summary>
    internal static void NavInitWindow(GuiContext context, GuiWindow window, bool forceReinit)
    {
        if ((window.Flags & GuiWindowFlags.NoNavInputs) != 0)
        {
            context.NavId = 0;
            return;
        }

        if (window == window.RootWindow || (window.Flags & GuiWindowFlags.Popup) != 0 || window.NavLastIds[(int)GuiNavLayer.Main] == 0 || forceReinit)
        {
            SetNavID(context, window, 0, context.NavLayer, default);
            context.NavInitRequest = true;
            context.NavInitRequestFromMove = false;
            context.NavInitResult.Clear();
            return;
        }

        context.NavId = window.NavLastIds[(int)GuiNavLayer.Main];
    }

    private static void NavRestoreLayer(GuiContext context, GuiNavLayer layer)
    {
        var window = context.NavWindow!;
        if (window.NavLastIds[(int)layer] != 0)
        {
            SetNavID(context, window, window.NavLastIds[(int)layer], layer, window.NavRectRel[(int)layer]);
            return;
        }

        context.NavLayer = layer;
        NavInitWindow(context, window, true);
    }

    /// <summary>Scrolls the window so that the rectangle is in view, with item spacing around it.</summary>
    internal static void ScrollToRect(GuiContext context, GuiWindow window, GuiRect rect)
    {
        var spacing = context.Style.ItemSpacing;
        var visible = new GuiRect(window.InnerRect.Min - Vector2.One, window.InnerRect.Max + Vector2.One);
        var fitsX = rect.Width + (spacing.X * 2) <= visible.Width;
        var fitsY = rect.Height + (spacing.Y * 2) <= visible.Height;
        if (window.ScrollbarX && (rect.Min.X < visible.Min.X || rect.Max.X > visible.Max.X))
        {
            var leftEdge = rect.Min.X < visible.Min.X || !fitsX;
            window.ScrollTarget.X = float.Floor((leftEdge ? rect.Min.X - spacing.X : rect.Max.X + spacing.X) - window.Pos.X + window.Scroll.X);
            window.ScrollTargetCenterRatio.X = leftEdge ? 0 : 1;
        }

        if (rect.Min.Y < visible.Min.Y || rect.Max.Y > visible.Max.Y)
        {
            var topEdge = rect.Min.Y < visible.Min.Y || !fitsY;
            var decoration = window.TitleBarHeight + window.MenuBarHeight;
            window.ScrollTarget.Y = float.Floor((topEdge ? rect.Min.Y - spacing.Y : rect.Max.Y + spacing.Y) - window.Pos.Y - decoration + window.Scroll.Y);
            window.ScrollTargetCenterRatio.Y = topEdge ? 0 : 1;
        }
    }

    private static GuiRect RectAbsToRel(GuiWindow window, GuiRect rect)
    {
        var offset = window.DC.CursorStartPos;
        return new GuiRect(rect.Min - offset, rect.Max - offset);
    }

    private static GuiRect RectRelToAbs(GuiWindow window, GuiRect rect)
    {
        var offset = window.DC.CursorStartPos;
        return new GuiRect(rect.Min + offset, rect.Max + offset);
    }

    /// <summary>Draws the rectangle around the focused item, after the other contents of its window.</summary>
    private static void RenderNavCursor(GuiContext context, GuiWindow window)
    {
        if (context.NavCursorWindow != window || context.NavCursorFrame != context.FrameCount || !context.NavCursorVisible || context.NavWindowingTarget is not null)
            return;
        var style = context.Style;
        var thickness = style.NavCursorThickness;
        var rect = context.NavCursorRect;
        var distance = NavCursorDistance + (thickness * Half);
        rect = new GuiRect(rect.Min - new Vector2(distance), rect.Max + new Vector2(distance));
        var drawList = window.DrawList;
        drawList.PushClipRect(rect.Min, rect.Max);
        drawList.AddRect(rect.Min, rect.Max, GetColorU32(GuiCol.NavCursor), style.FrameRounding, GuiDrawFlags.None, thickness);
        drawList.PopClipRect();
    }

    /// <summary>
    /// How far the arrows, or the d-pad, tweak a value along the axis in this frame: +1 or -1 on each press and repeat, 0 when both directions are held.
    /// </summary>
    internal static float GetNavTweakPressedAmount(GuiContext context, bool vertical)
    {
        var gamepad = context.NavInputSource == GuiInputSource.Gamepad;
        var less = gamepad ? (vertical ? GuiKey.GamepadDpadUp : GuiKey.GamepadDpadLeft) : vertical ? GuiKey.UpArrow : GuiKey.LeftArrow;
        var more = gamepad ? (vertical ? GuiKey.GamepadDpadDown : GuiKey.GamepadDpadRight) : vertical ? GuiKey.DownArrow : GuiKey.RightArrow;
        if (IsKeyDown(less) && IsKeyDown(more))
            return 0;
        return (IsKeyPressed(more) ? 1 : 0) - (IsKeyPressed(less) ? 1 : 0);
    }

    /// <summary>The speed factor of navigation tweaks: slower with Ctrl or the left bumper, faster with Shift or the right bumper.</summary>
    internal static float GetNavTweakFactor(GuiContext context)
    {
        var gamepad = context.NavInputSource == GuiInputSource.Gamepad;
        if (gamepad ? IsKeyDown(GuiKey.GamepadL1) : context.IO.KeyCtrl)
            return NavTweakSlowFactor;
        return (gamepad ? IsKeyDown(GuiKey.GamepadR1) : context.IO.KeyShift) ? NavTweakFastFactor : 1;
    }

    /// <summary>True when the item was activated by navigation in this frame and starts as a text field rather than being tweaked.</summary>
    internal static bool IsNavActivatedForInput(GuiContext context, uint id) => context.NavActivateId == id && (context.NavActivateFlags & GuiActivateFlags.PreferInput) != 0;

    /// <summary>Makes the item active as navigation activated it: the input source is kept, and the arrows of <paramref name="dirMask"/> belong to the item.</summary>
    internal static void SetActiveIdFromNav(GuiContext context, uint id, GuiWindow window, int dirMask)
    {
        SetActiveID(id, window);
        context.ActiveIdSource = context.NavInputSource;
        context.ActiveIdUsingNavDirMask = dirMask;
        SetFocusID(id, window);
    }

    /// <summary>The bits of <see cref="GuiContext.ActiveIdUsingNavDirMask"/> for the two directions of an axis.</summary>
    internal static int NavDirMask(bool vertical) => vertical ? (1 << (int)GuiDir.Up) | (1 << (int)GuiDir.Down) : (1 << (int)GuiDir.Left) | (1 << (int)GuiDir.Right);

    /// <summary>The value a slider moves to by one navigation step: 1% of the range, or 1 for an integer with a small range.</summary>
    internal static double NavTweakSliderValue(GuiContext context, double value, double min, double max, float amount, bool isInteger, bool logarithmic)
    {
        var range = max - min;
        if (range == 0)
            return value;
        var factor = GetNavTweakFactor(context);
        if (isInteger && (double.Abs(range) <= NavTweakIntegerRange || factor < 1))
            return double.Clamp(value + (double.Sign(range) * amount * (factor > 1 ? NavTweakFastFactor : 1)), double.Min(min, max), double.Max(min, max));
        var ratio = logarithmic ? double.Log(value / min) / double.Log(max / min) : (value - min) / range;
        ratio = double.Clamp(ratio + (amount * NavTweakStep * factor), 0, 1);
        var target = logarithmic ? min * double.Pow(max / min, ratio) : min + (range * ratio);
        if (!isInteger)
            return target;
        var rounded = double.Round(target);
        return rounded == value ? double.Clamp(value + (double.Sign(range) * double.Sign(amount)), double.Min(min, max), double.Max(min, max)) : rounded;
    }
}
