// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What a multi-select list keeps from frame to frame, by the id of the list.</summary>
internal sealed class GuiMultiSelectState
{
    public GuiWindow? Window;
    public uint Id;
    public int LastFrameActive;
    public int LastSelectionSize;

    /// <summary>Whether the item a range starts from is selected: <see cref="Gui.RangeStateUnknown"/>, 0 or 1.</summary>
    public int RangeSelected = Gui.RangeStateUnknown;

    /// <summary>Whether the item with the keyboard focus is selected: <see cref="Gui.RangeStateUnknown"/>, 0 or 1.</summary>
    public int NavIdSelected = Gui.RangeStateUnknown;

    public long RangeSrcItem = Gui.SelectionUserDataInvalid;
    public long NavIdItem = Gui.SelectionUserDataInvalid;
}

/// <summary>What a multi-select list needs between its Begin and End, kept and used again in every frame.</summary>
internal sealed class GuiMultiSelectTempData
{
    public readonly GuiMultiSelectIO IO = new();
    public GuiMultiSelectState? Storage;
    public uint FocusScopeId;
    public GuiMultiSelectFlags Flags;
    public Vector2 ScopeRectMin;
    public Vector2 BackupCursorMaxPos;
    public long LastSubmittedItem;
    public uint BoxSelectId;
    public GuiKey KeyMods;

    /// <summary>What the items do with a select all or clear of Begin: <see cref="Gui.RangeStateUnknown"/> for nothing, 0 to clear, 1 to select.</summary>
    public int LoopRequestSetAll;
    public bool IsEndIO;
    public bool IsFocused;
    public bool IsKeyboardSetRange;
    public bool NavIdPassedBy;
    public bool RangeSrcPassedBy;
    public bool RangeDstPassedBy;

    public void Clear()
    {
        IO.Requests.Clear();
        IO.RangeSrcReset = false;
        Storage = null;
        (FocusScopeId, Flags, ScopeRectMin, BackupCursorMaxPos, LastSubmittedItem, BoxSelectId, KeyMods) =
            (0, GuiMultiSelectFlags.None, Vector2.Zero, Vector2.Zero, Gui.SelectionUserDataInvalid, 0, GuiKey.None);
        LoopRequestSetAll = Gui.RangeStateUnknown;
        (IsEndIO, IsFocused, IsKeyboardSetRange, NavIdPassedBy, RangeSrcPassedBy, RangeDstPassedBy) = (false, false, false, false, false, false);
    }
}

/// <summary>The one box-select that can be active: where it started, in the coordinates of the scrolled contents, and its rectangles.</summary>
internal sealed class GuiBoxSelectState
{
    public uint Id;
    public bool IsActive;
    public bool IsStarting;
    public bool IsStartedFromVoid;
    public bool IsStartedSetNavIdOnce;
    public bool RequestClear;
    public GuiKey KeyMods;
    public Vector2 StartPosRel;
    public Vector2 EndPosRel;
    public Vector2 ScrollAccum;
    public GuiWindow? Window;
    public bool UnclipMode;
    public GuiRect UnclipRect;
    public GuiRect RectPrevious;
    public GuiRect RectCurrent;
}
