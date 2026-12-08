// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>The selection user data of no item.</summary>
    public const long SelectionUserDataInvalid = -1;

    /// <summary>A yes-or-no state that is not known yet, stored as -1, 0 or 1.</summary>
    internal const int RangeStateUnknown = -1;

    internal const GuiItemFlags ItemFlagHasSelectionUserData = (GuiItemFlags)(1 << 20);
    internal const GuiItemFlags ItemFlagIsMultiSelect = (GuiItemFlags)(1 << 21);

    private const int LoopRequestClear = 0;
    private const int LoopRequestSelectAll = 1;
    private const GuiMultiSelectFlags BoxSelectAny = GuiMultiSelectFlags.BoxSelect1d | GuiMultiSelectFlags.BoxSelect2d;
    private const float BoxSelectScrollSpeedInFonts = 35;
    private const float BoxSelectFastDistanceInFonts = 5;
    private const float BoxSelectMaxSpeedFactor = 4;
    private const float BoxSelectFillAlpha = 0.3f;

    /// <summary>
    /// Starts a list whose items can be selected together: click, Ctrl+click and Shift+click, the arrows with Shift and Ctrl, Ctrl+A and, with the
    /// flags, Escape, a click on an empty place and box-select. Give each item its index with <see cref="SetNextItemSelectionUserData"/>; apply the
    /// requests of the result before the items and the requests of <see cref="EndMultiSelect"/> after them, for example with
    /// <see cref="GuiSelectionBasicStorage.ApplyRequests"/>. <paramref name="selectionSize"/>, when known, lets Escape pass on an empty selection;
    /// <paramref name="itemsCount"/> is what select all selects.
    /// </summary>
    public static GuiMultiSelectIO BeginMultiSelect(GuiMultiSelectFlags flags, int selectionSize = -1, int itemsCount = -1)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (++context.MultiSelectTempDataStacked > context.MultiSelectTempData.Count)
            context.MultiSelectTempData.Add(new GuiMultiSelectTempData());
        var multiSelect = context.MultiSelectTempData[context.MultiSelectTempDataStacked - 1];
        context.CurrentMultiSelect = multiSelect;
        if ((flags & (GuiMultiSelectFlags.ScopeWindow | GuiMultiSelectFlags.ScopeRect)) == 0)
            flags |= GuiMultiSelectFlags.ScopeWindow;
        if ((flags & GuiMultiSelectFlags.SingleSelect) != 0)
            flags &= ~BoxSelectAny;
        if ((flags & GuiMultiSelectFlags.BoxSelect2d) != 0)
            flags &= ~GuiMultiSelectFlags.BoxSelect1d;

        var id = window.IDStack.Last();
        multiSelect.Clear();
        multiSelect.FocusScopeId = id;
        multiSelect.Flags = flags;
        multiSelect.IsFocused = id == context.NavFocusScopeId;
        multiSelect.BackupCursorMaxPos = window.DC.CursorMaxPos;
        multiSelect.ScopeRectMin = window.DC.CursorMaxPos = window.DC.CursorPos;
        PushFocusScope(context, id);
        if ((flags & GuiMultiSelectFlags.ScopeWindow) != 0)
        {
            window.NavLayersActiveMask |= 1 << (int)GuiNavLayer.Main;
            window.NavLayersActiveMaskNext |= 1 << (int)GuiNavLayer.Main;
        }

        multiSelect.KeyMods = context.NavJustMovedToId != 0 ? (context.NavJustMovedToIsTabbing ? GuiKey.None : context.NavJustMovedToKeyMods) : context.IO.KeyMods;
        if ((flags & GuiMultiSelectFlags.NoRangeSelect) != 0)
            multiSelect.KeyMods &= ~GuiKey.ModShift;

        ref var storageSlot = ref context.MultiSelectStorage.FindOrAdd(id, out var existed);
        if (!existed)
            storageSlot = new GuiMultiSelectState();
        var storage = storageSlot;
        (storage.Id, storage.LastFrameActive, storage.LastSelectionSize, storage.Window) = (id, context.FrameCount, selectionSize, window);
        multiSelect.Storage = storage;

        var io = multiSelect.IO;
        io.RangeSrcItem = storage.RangeSrcItem;
        io.NavIdItem = storage.NavIdItem;
        io.NavIdSelected = storage.NavIdSelected == 1;
        io.ItemsCount = itemsCount;

        var autoClear = (multiSelect.KeyMods & (GuiKey.ModCtrl | GuiKey.ModShift)) == 0 && (flags & (GuiMultiSelectFlags.NoAutoClear | GuiMultiSelectFlags.NoAutoSelect)) == 0;
        var requestClear = false;
        var requestSelectAll = false;
        if (context.NavJustMovedToId != 0 && context.NavJustMovedToFocusScopeId == id && context.NavJustMovedToHasSelectionData)
        {
            multiSelect.IsKeyboardSetRange = (multiSelect.KeyMods & GuiKey.ModShift) != 0;
            requestClear = autoClear;
        }
        else if (context.NavJustMovedFromFocusScopeId == id)
        {
            requestClear = autoClear;
        }

        var box = context.BoxSelectState;
        if ((flags & BoxSelectAny) != 0)
        {
            multiSelect.BoxSelectId = window.GetID("##BoxSelect");
            if (BeginBoxSelect(context, CalcMultiSelectScopeRect(multiSelect, window), window, multiSelect.BoxSelectId, flags))
                requestClear |= box.RequestClear;
        }

        if (multiSelect.IsFocused)
        {
            if ((flags & GuiMultiSelectFlags.ClearOnEscape) != 0 && (selectionSize != 0 || box.IsActive)
                && Shortcut(context, GuiKey.Escape, GuiInputFlags.None, box.IsActive ? box.Id : 0))
            {
                requestClear = true;
                if (box.IsActive)
                    BoxSelectDeactivateDrag(context, box);
            }

            if ((flags & (GuiMultiSelectFlags.SingleSelect | GuiMultiSelectFlags.NoSelectAll)) == 0 && Shortcut(context, GuiKey.ModCtrl | GuiKey.A, GuiInputFlags.None, 0))
                requestSelectAll = true;
        }

        if (requestClear || requestSelectAll)
        {
            MultiSelectAddSetAll(multiSelect, requestSelectAll);
            if (!requestSelectAll)
                storage.LastSelectionSize = 0;
        }

        multiSelect.LoopRequestSetAll = requestSelectAll ? LoopRequestSelectAll : requestClear ? LoopRequestClear : RangeStateUnknown;
        multiSelect.LastSubmittedItem = SelectionUserDataInvalid;
        return io;
    }

    /// <summary>Ends the list of <see cref="BeginMultiSelect"/>; returns the requests the items made, to apply to the selection.</summary>
    public static GuiMultiSelectIO EndMultiSelect()
    {
        var context = Context;
        var multiSelect = context.CurrentMultiSelect ?? throw new InvalidOperationException("Gui.EndMultiSelect() was called without Gui.BeginMultiSelect().");
        var storage = multiSelect.Storage!;
        var window = context.CurrentWindow!;
        var flags = multiSelect.Flags;
        var scopeRect = CalcMultiSelectScopeRect(multiSelect, window);
        var box = context.BoxSelectState;
        if (multiSelect.IsFocused)
        {
            if (multiSelect.IO.RangeSrcReset || (!multiSelect.RangeSrcPassedBy && multiSelect.IO.RangeSrcItem != SelectionUserDataInvalid))
                storage.RangeSrcItem = SelectionUserDataInvalid;
            if (!multiSelect.NavIdPassedBy && storage.NavIdItem != SelectionUserDataInvalid)
                (storage.NavIdItem, storage.NavIdSelected) = (SelectionUserDataInvalid, RangeStateUnknown);
            if ((flags & BoxSelectAny) != 0 && box.IsActive && box.Id == multiSelect.BoxSelectId)
                EndBoxSelect(context, window, scopeRect, flags);
        }

        if (!multiSelect.IsEndIO)
            multiSelect.IO.Requests.Clear();

        var io = context.IO;
        var scopeHovered = IsWindowHovered() && window.InnerRect.Contains(io.MousePos);
        if (scopeHovered && (flags & GuiMultiSelectFlags.ScopeRect) != 0)
            scopeHovered = scopeRect.Contains(io.MousePos);
        if (scopeHovered && context.HoveredId == 0 && context.ActiveId == 0)
        {
            if ((flags & BoxSelectAny) != 0 && !box.IsActive && !box.IsStarting && IsSingleClick(context))
            {
                BoxSelectPreStartDrag(context, window, multiSelect.BoxSelectId, SelectionUserDataInvalid);
                FocusWindow(window);
                SetHoveredID(multiSelect.BoxSelectId);
                if ((flags & GuiMultiSelectFlags.ScopeRect) != 0)
                {
                    SetNavID(context, window, 0, GuiNavLayer.Main, RectAbsToRel(window, new GuiRect(io.MousePos, io.MousePos)));
                    context.NavFocusScopeId = multiSelect.FocusScopeId;
                }
            }

            if ((flags & GuiMultiSelectFlags.ClearOnClickVoid) != 0 && IsMouseReleased(GuiMouseButton.Left) && !IsMouseDragPastThreshold(context, GuiMouseButton.Left)
                && io.KeyMods == GuiKey.None)
            {
                MultiSelectAddSetAll(multiSelect, false);
            }
        }

        window.DC.CursorMaxPos = Vector2.Max(multiSelect.BackupCursorMaxPos, window.DC.CursorMaxPos);
        PopFocusScope(context);
        (multiSelect.FocusScopeId, multiSelect.Flags) = (0, GuiMultiSelectFlags.None);
        context.CurrentMultiSelect = --context.MultiSelectTempDataStacked > 0 ? context.MultiSelectTempData[context.MultiSelectTempDataStacked - 1] : null;
        return multiSelect.IO;
    }

    /// <summary>
    /// Gives the next item its selection user data, usually its index, inside <see cref="BeginMultiSelect"/>; a <see cref="Selectable(ReadOnlySpan{char}, bool, GuiSelectableFlags, Vector2)"/>
    /// or a tree node then takes part in the selection.
    /// </summary>
    public static void SetNextItemSelectionUserData(long selectionUserData)
    {
        var context = Context;
        ref var next = ref context.NextItemData;
        next.SelectionUserData = selectionUserData;
        next.ItemFlags |= ItemFlagHasSelectionUserData;
        if (context.CurrentMultiSelect is not { } multiSelect)
            return;
        next.ItemFlags |= ItemFlagIsMultiSelect;
        if (multiSelect.IO.RangeSrcItem == selectionUserData)
            multiSelect.RangeSrcPassedBy = true;
    }

    /// <summary>True when the selection of the last item changed in this frame, inside <see cref="BeginMultiSelect"/>.</summary>
    public static bool IsItemToggledSelection() => (Context.LastItemStatus & GuiItemStatusFlags.ToggledSelection) != 0;

    /// <summary>A list clipper skipped the items from <paramref name="start"/> to before <paramref name="end"/>; a range may start among them.</summary>
    internal static void ListClipperSkipItems(int start, int end)
    {
        if (Context.CurrentMultiSelect is { } multiSelect && multiSelect.IO.RangeSrcItem >= start && multiSelect.IO.RangeSrcItem < end)
            multiSelect.RangeSrcPassedBy = true;
    }

    internal static void PushFocusScope(GuiContext context, uint id) => context.FocusScopeStack.Add(id);

    internal static void PopFocusScope(GuiContext context) => context.FocusScopeStack.RemoveLast();

    /// <summary>Before the button of a selectable item: applies the select all, clear and Shift range of Begin, and sets when a click selects.</summary>
    internal static void MultiSelectItemHeader(GuiContext context, uint id, ref bool selected, ref GuiButtonFlags buttonFlags)
    {
        var multiSelect = context.CurrentMultiSelect!;
        if (multiSelect.IsFocused)
        {
            var storage = multiSelect.Storage!;
            var itemData = context.NextItemData.SelectionUserData;
            if (multiSelect.LoopRequestSetAll != RangeStateUnknown)
                selected = multiSelect.LoopRequestSetAll == LoopRequestSelectAll;
            if (multiSelect.IsKeyboardSetRange)
            {
                var isRangeDestination = !multiSelect.RangeDstPassedBy && context.NavJustMovedToId == id;
                if (isRangeDestination)
                {
                    multiSelect.RangeDstPassedBy = true;
                    if (storage.RangeSrcItem == SelectionUserDataInvalid)
                        (storage.RangeSrcItem, storage.RangeSelected) = (itemData, selected ? 1 : 0);
                }

                if (storage.RangeSrcItem == itemData || isRangeDestination || multiSelect.RangeSrcPassedBy != multiSelect.RangeDstPassedBy)
                    selected = storage.RangeSelected != 0;
                else if ((multiSelect.KeyMods & GuiKey.ModCtrl) == 0 && (multiSelect.Flags & GuiMultiSelectFlags.NoAutoClear) == 0)
                    selected = false;
            }
        }

        buttonFlags |= ButtonFlagNoHoveredOnFocus;
        var pressedWhileHeld = context.ActiveId == id && context.ActiveIdHasBeenPressedBefore;
        if ((!selected || pressedWhileHeld) && (multiSelect.Flags & GuiMultiSelectFlags.SelectOnClickRelease) == 0)
            buttonFlags = (buttonFlags | GuiButtonFlags.PressedOnClick) & ~GuiButtonFlags.PressedOnRelease;
        else
            buttonFlags &= ~GuiButtonFlags.PressedOnRelease;
    }

    /// <summary>
    /// After the button of a selectable item: selects as the arrows move, toggles with box-select, selects on a right click, and turns a press with
    /// Ctrl or Shift into the requests of <see cref="EndMultiSelect"/>.
    /// </summary>
    internal static void MultiSelectItemFooter(GuiContext context, GuiWindow window, uint id, ref bool selected, ref bool pressed)
    {
        var multiSelect = context.CurrentMultiSelect!;
        var storage = multiSelect.Storage!;
        if (pressed)
            multiSelect.IsFocused = true;
        var hovered = (context.LastItemStatus & GuiItemStatusFlags.HoveredRect) != 0 && IsItemHovered(GuiHoveredFlags.AllowWhenBlockedByPopup);
        if (!multiSelect.IsFocused && !hovered)
            return;

        var itemData = context.NextItemData.SelectionUserData;
        var flags = multiSelect.Flags;
        var singleSelect = (flags & GuiMultiSelectFlags.SingleSelect) != 0;
        var autoSelect = (flags & GuiMultiSelectFlags.NoAutoSelect) == 0;
        var ctrl = (multiSelect.KeyMods & GuiKey.ModCtrl) != 0;
        var shift = (multiSelect.KeyMods & GuiKey.ModShift) != 0;
        var applyToRangeSource = context.NavId == id && storage.RangeSrcItem == SelectionUserDataInvalid;
        if (!multiSelect.IsEndIO)
        {
            multiSelect.IO.Requests.Clear();
            multiSelect.IsEndIO = true;
        }

        if (context.NavJustMovedToId == id)
        {
            if (autoSelect && ctrl && shift)
                pressed = true;
            else if (autoSelect && !ctrl)
                selected = pressed = true;
            else if (!autoSelect && shift)
                pressed = true;
            else if (!autoSelect && !ctrl)
                applyToRangeSource = true;
        }

        if (applyToRangeSource)
            (storage.RangeSrcItem, storage.RangeSelected) = (itemData, selected ? 1 : 0);

        var box = context.BoxSelectState;
        if (multiSelect.BoxSelectId != 0 && box.IsActive && box.Id == multiSelect.BoxSelectId)
        {
            var overlapsCurrent = box.RectCurrent.Overlaps(context.LastItemRect);
            var overlapsPrevious = box.RectPrevious.Overlaps(context.LastItemRect);
            if ((overlapsCurrent && !overlapsPrevious && !selected) || (overlapsPrevious && !overlapsCurrent))
            {
                if (storage.LastSelectionSize <= 0 && box.IsStartedSetNavIdOnce)
                {
                    pressed = true;
                    box.IsStartedSetNavIdOnce = false;
                }
                else
                {
                    selected = !selected;
                    MultiSelectAddSetRange(multiSelect, selected, 1, itemData, itemData);
                }

                storage.LastSelectionSize = int.Max(storage.LastSelectionSize + 1, 1);
            }
        }

        if (hovered && IsMouseClicked(GuiMouseButton.Right) && autoSelect)
        {
            if (context.ActiveId != 0 && context.ActiveId != id)
                ClearActiveID();
            SetFocusID(id, window);
            if (!pressed && !selected)
                (pressed, ctrl, shift) = (true, false, false);
        }

        var enterPressed = pressed && context.NavActivateId == id && (context.NavActivateFlags & GuiActivateFlags.PreferInput) != 0;
        if (pressed && (!enterPressed || !selected))
            MultiSelectApplyPress(context, window, multiSelect, storage, itemData, ref selected, ctrl, shift, singleSelect, id);

        if (storage.RangeSrcItem == itemData)
            storage.RangeSelected = selected ? 1 : 0;
        if (context.NavId == id)
            (storage.NavIdItem, storage.NavIdSelected) = (itemData, selected ? 1 : 0);
        if (storage.NavIdItem == itemData)
            multiSelect.NavIdPassedBy = true;
        multiSelect.LastSubmittedItem = itemData;
    }

    /// <summary>
    /// A press without modifiers clears and selects the item; Ctrl toggles it; Shift selects the range from the range source, and with Ctrl copies
    /// the state of the source to the range.
    /// </summary>
    private static void MultiSelectApplyPress(GuiContext context, GuiWindow window, GuiMultiSelectTempData multiSelect, GuiMultiSelectState storage, long itemData,
        ref bool selected, bool ctrl, bool shift, bool singleSelect, uint id)
    {
        var flags = multiSelect.Flags;
        var autoSelect = (flags & GuiMultiSelectFlags.NoAutoSelect) == 0;
        var inputSource = context.NavJustMovedToId == id || context.NavActivateId == id ? context.NavInputSource : GuiInputSource.Mouse;
        var box = context.BoxSelectState;
        if ((flags & BoxSelectAny) != 0 && !selected && !box.IsActive && !box.IsStarting && inputSource == GuiInputSource.Mouse && IsSingleClick(context))
            BoxSelectPreStartDrag(context, window, multiSelect.BoxSelectId, itemData);

        if ((flags & GuiMultiSelectFlags.NoAutoClear) == 0)
        {
            bool requestClear;
            if (singleSelect)
                requestClear = true;
            else if ((inputSource == GuiInputSource.Mouse || context.NavActivateId == id) && !ctrl)
                requestClear = (flags & GuiMultiSelectFlags.NoAutoClearOnReselect) == 0 || !selected;
            else
                requestClear = (inputSource is GuiInputSource.Keyboard or GuiInputSource.Gamepad) && shift && !ctrl;
            if (requestClear)
                MultiSelectAddSetAll(multiSelect, false);
        }

        bool rangeSelected;
        int rangeDirection;
        if (shift && !singleSelect)
        {
            if (storage.RangeSrcItem == SelectionUserDataInvalid)
                storage.RangeSrcItem = itemData;
            var sourceKnown = storage.RangeSelected != RangeStateUnknown;
            if (autoSelect)
                rangeSelected = !ctrl || !sourceKnown || storage.RangeSelected != 0;
            else
                rangeSelected = multiSelect.IsKeyboardSetRange ? !sourceKnown || storage.RangeSelected != 0 : !selected;
            rangeDirection = multiSelect.RangeSrcPassedBy ? 1 : -1;
        }
        else
        {
            selected = autoSelect ? !ctrl || !selected : !selected;
            storage.RangeSrcItem = itemData;
            (rangeSelected, rangeDirection) = (selected, 1);
        }

        MultiSelectAddSetRange(multiSelect, rangeSelected, rangeDirection, storage.RangeSrcItem, itemData);
    }

    private static void MultiSelectAddSetAll(GuiMultiSelectTempData multiSelect, bool selected)
    {
        var requests = multiSelect.IO.Requests;
        requests.Clear();
        requests.Add(new GuiSelectionRequest
        {
            Type = GuiSelectionRequestType.SetAll,
            Selected = selected,
            RangeFirstItem = SelectionUserDataInvalid,
            RangeLastItem = SelectionUserDataInvalid,
        });
    }

    /// <summary>Adds a range request; a single item right after the last range of the same state extends it.</summary>
    private static void MultiSelectAddSetRange(GuiMultiSelectTempData multiSelect, bool selected, int direction, long firstItem, long lastItem)
    {
        var requests = multiSelect.IO.Requests;
        if (requests.Count > 0 && firstItem == lastItem && (multiSelect.Flags & GuiMultiSelectFlags.NoRangeSelect) == 0)
        {
            ref var previous = ref requests.Last();
            if (previous.Type == GuiSelectionRequestType.SetRange && previous.RangeLastItem == multiSelect.LastSubmittedItem && previous.Selected == selected)
            {
                previous.RangeLastItem = lastItem;
                return;
            }
        }

        requests.Add(new GuiSelectionRequest
        {
            Type = GuiSelectionRequestType.SetRange,
            Selected = selected,
            RangeDirection = direction,
            RangeFirstItem = direction > 0 ? firstItem : lastItem,
            RangeLastItem = direction > 0 ? lastItem : firstItem,
        });
    }

    /// <summary>Where box-select and a click on an empty place count: the window, or the items between Begin and End.</summary>
    private static GuiRect CalcMultiSelectScopeRect(GuiMultiSelectTempData multiSelect, GuiWindow window) => (multiSelect.Flags & GuiMultiSelectFlags.ScopeRect) != 0
        ? new GuiRect(multiSelect.ScopeRectMin, Vector2.Max(window.DC.CursorMaxPos, multiSelect.ScopeRectMin))
        : window.InnerClipRect;

    private static bool IsSingleClick(GuiContext context) => context.MouseClicked[(int)GuiMouseButton.Left] && !context.MouseDoubleClicked[(int)GuiMouseButton.Left];

    /// <summary>True when the mouse moved further than the drag threshold since the button went down, also after it was released.</summary>
    private static bool IsMouseDragPastThreshold(GuiContext context, GuiMouseButton button)
    {
        var threshold = context.IO.MouseDragThreshold;
        return context.MouseDragMaxDistanceSqr[(int)button] >= threshold * threshold;
    }

    private static void BoxSelectPreStartDrag(GuiContext context, GuiWindow window, uint id, long clickedItem)
    {
        var box = context.BoxSelectState;
        box.Id = id;
        box.IsStarting = true;
        box.IsStartedFromVoid = clickedItem == SelectionUserDataInvalid;
        box.IsStartedSetNavIdOnce = box.IsStartedFromVoid;
        box.KeyMods = context.IO.KeyMods;
        box.StartPosRel = box.EndPosRel = context.IO.MousePos - window.DC.CursorStartPos;
        box.ScrollAccum = Vector2.Zero;
    }

    private static void BoxSelectActivateDrag(GuiContext context, GuiBoxSelectState box, GuiWindow window)
    {
        box.IsActive = true;
        box.Window = window;
        box.IsStarting = false;
        SetActiveID(box.Id, window);
        context.ActiveIdUsingNavDirMask = (1 << NavDirCount) - 1;
        if (box.IsStartedFromVoid && (box.KeyMods & (GuiKey.ModCtrl | GuiKey.ModShift)) == 0)
            box.RequestClear = true;
    }

    private static void BoxSelectDeactivateDrag(GuiContext context, GuiBoxSelectState box)
    {
        box.IsActive = box.IsStarting = false;
        if (context.ActiveId == box.Id)
            ClearActiveID();
        box.Id = 0;
    }

    /// <summary>Starts or stops the box of a list and works out its rectangles for this frame; true while it is active.</summary>
    private static bool BeginBoxSelect(GuiContext context, GuiRect scopeRect, GuiWindow window, uint boxSelectId, GuiMultiSelectFlags flags)
    {
        var box = context.BoxSelectState;
        KeepAliveID(boxSelectId);
        if (box.Id != boxSelectId)
            return false;
        box.UnclipMode = false;
        box.RequestClear = false;
        if (box.IsStarting && IsMouseDragPastThreshold(context, GuiMouseButton.Left))
            BoxSelectActivateDrag(context, box, window);
        else if ((box.IsStarting || box.IsActive) && !context.IO.MouseDown[(int)GuiMouseButton.Left])
            BoxSelectDeactivateDrag(context, box);
        if (!box.IsActive)
            return false;

        var start = window.DC.CursorStartPos + box.StartPosRel;
        var previousEnd = window.DC.CursorStartPos + box.EndPosRel;
        var currentEnd = context.IO.MousePos;
        if ((flags & GuiMultiSelectFlags.ScopeWindow) != 0)
            currentEnd = Vector2.Clamp(currentEnd, scopeRect.Min, Vector2.Max(scopeRect.Min, scopeRect.Max));
        box.RectPrevious = new GuiRect(Vector2.Min(start, previousEnd), Vector2.Max(start, previousEnd));
        box.RectCurrent = new GuiRect(Vector2.Min(start, currentEnd), Vector2.Max(start, currentEnd));
        if ((flags & GuiMultiSelectFlags.BoxSelect2d) != 0 && (box.RectPrevious.Min.X != box.RectCurrent.Min.X || box.RectPrevious.Max.X != box.RectCurrent.Max.X))
        {
            box.UnclipMode = true;
            box.UnclipRect = box.RectPrevious;
            box.UnclipRect.Add(box.RectCurrent);
        }

        return true;
    }

    /// <summary>Draws the box and scrolls the window while the mouse is near its edge.</summary>
    private static void EndBoxSelect(GuiContext context, GuiWindow window, GuiRect scopeRect, GuiMultiSelectFlags flags)
    {
        var box = context.BoxSelectState;
        var mouse = context.IO.MousePos;
        box.UnclipMode = false;
        box.EndPosRel = Vector2.Clamp(mouse, scopeRect.Min, Vector2.Max(scopeRect.Min, scopeRect.Max)) - window.DC.CursorStartPos;
        var rect = box.RectCurrent;
        rect.ClipWith(scopeRect);
        window.DrawList.AddRectFilled(rect.Min, rect.Max, GetColorU32(GuiCol.SeparatorHovered, BoxSelectFillAlpha));
        window.DrawList.AddRect(rect.Min, rect.Max, GetColorU32(GuiCol.NavCursor));
        if ((flags & GuiMultiSelectFlags.ScopeWindow) == 0 || (flags & GuiMultiSelectFlags.BoxSelectNoScroll) != 0)
            return;
        var scrollRect = scopeRect;
        scrollRect.Expand(-context.FontSize);
        if (scrollRect.Contains(mouse))
            return;
        var scrollX = BoxSelectScrollAxis(context, mouse.X, scrollRect.Min.X, scrollRect.Max.X, window.Scroll.X, window.ScrollMax.X, ref box.ScrollAccum.X);
        if (scrollX != window.Scroll.X)
            SetScrollX(window, scrollX);
        var scrollY = BoxSelectScrollAxis(context, mouse.Y, scrollRect.Min.Y, scrollRect.Max.Y, window.Scroll.Y, window.ScrollMax.Y, ref box.ScrollAccum.Y);
        if (scrollY != window.Scroll.Y)
            SetScrollY(window, scrollY);
    }

    /// <summary>The scroll on one axis while the box is dragged past the edge: faster the further the mouse is, gathered over frames into whole pixels.</summary>
    private static float BoxSelectScrollAxis(GuiContext context, float mouse, float min, float max, float scroll, float scrollMax, ref float accumulated)
    {
        var distance = mouse > max ? mouse - max : mouse < min ? mouse - min : 0;
        if (distance == 0 || (distance < 0 && scroll <= 0) || (distance > 0 && scroll >= scrollMax))
            return scroll;
        var fontSize = context.FontSize;
        var fastDistance = fontSize * BoxSelectFastDistanceInFonts;
        var speedBlend = fastDistance > fontSize ? float.Clamp((float.Abs(distance) - fontSize) / (fastDistance - fontSize), 0, 1) : 0;
        var speedFactor = 1 + (speedBlend * (BoxSelectMaxSpeedFactor - 1));
        accumulated += fontSize * BoxSelectScrollSpeedInFonts * speedFactor * float.Sign(distance) * context.IO.DeltaTime;
        var wholePixels = float.Truncate(accumulated);
        if (wholePixels == 0)
            return scroll;
        accumulated -= wholePixels;
        return scroll + wholePixels;
    }
}
