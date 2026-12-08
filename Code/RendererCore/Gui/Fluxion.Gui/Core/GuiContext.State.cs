// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public sealed partial class GuiContext
{
    internal GuiWindow? CurrentWindow;
    internal GuiWindow? HoveredWindow;
    internal GuiWindow? NavWindow;
    internal GuiWindow? MovingWindow;
    internal GuiWindow? ActiveIdWindow;
    internal GuiWindow? FallbackWindow;
    internal GuiFont? Font;
    internal float FontSize;
    internal float FontBaseSize;

    internal uint HoveredId;
    internal uint HoveredIdPreviousFrame;

    /// <summary>The id the ID stack tool asks about this frame: the functions that make ids report what made it; 0 when the tool is closed.</summary>
    internal uint DebugHookIdInfo;
    internal bool HoveredIdAllowOverlap;
    internal float HoveredIdTimer;
    internal float HoveredIdTimerPreviousFrame;

    internal uint ActiveId;
    internal uint ActiveIdPreviousFrame;
    internal uint ActiveIdIsAlive;
    internal uint LastActiveId;
    internal bool ActiveIdJustActivated;
    internal bool ActiveIdAllowOverlap;
    internal bool ActiveIdHasBeenEditedThisFrame;
    internal bool ActiveIdHasBeenEditedBefore;
    internal bool ActiveIdPreviousFrameHasBeenEdited;
    internal bool ActiveIdPreviousFrameIsAlive;
    internal bool ActiveIdUsingKeyboard;
    internal bool ActiveIdHasBeenPressedBefore;
    internal int ActiveIdMouseButton;
    internal Vector2 ActiveIdClickOffset;

    internal GuiNextWindowData NextWindowData;
    internal GuiNextItemData NextItemData;

    internal uint LastItemId;
    internal GuiItemStatusFlags LastItemStatus;
    internal GuiRect LastItemRect;
    internal bool LastItemAllowOverlap;
    internal GuiItemFlags LastItemFlags;
    internal GuiKey LastItemShortcut;
    internal GuiItemFlags ItemFlagsCurrent;

    // Keyboard and gamepad navigation.
    internal GuiNavLayer NavLayer;
    internal bool NavCursorVisible;
    internal bool NavIdIsAlive;
    internal GuiInputSource NavInputSource;
    internal uint NavActivateId;
    internal uint NavActivateDownId;
    internal uint NavActivatePressedId;
    internal GuiActivateFlags NavActivateFlags;
    internal uint NavNextActivateId;
    internal GuiActivateFlags NavNextActivateFlags;
    internal uint NavJustMovedToId;
    internal uint NavJustMovedToFocusScopeId;
    internal uint NavJustMovedFromFocusScopeId;
    internal GuiKey NavJustMovedToKeyMods;
    internal bool NavJustMovedToIsTabbing;
    internal bool NavJustMovedToHasSelectionData;
    internal GuiKey NavMoveKeyMods;
    internal uint NavFocusScopeId;
    internal GuiMultiSelectTempData? CurrentMultiSelect;
    internal int MultiSelectTempDataStacked;
    internal GuiDir NavMoveDir = GuiDir.None;
    internal GuiNavMoveFlags NavMoveFlags;
    internal bool NavMoveSubmitted;
    internal bool NavMoveScoringItems;
    internal GuiDir NavMoveForwardDir = GuiDir.None;
    internal bool NavMoveForwardHasRect;
    internal GuiRect NavMoveForwardRectRel;
    internal GuiRect NavScoringRectRel;
    internal bool NavScoringRectReady;
    internal GuiRect NavScoringRect;
    internal int NavTabbingDir;
    internal int NavTabbingCounter;
    internal GuiNavItemData NavMoveResult;
    internal GuiNavItemData NavTabbingFirst;
    internal bool NavInitRequest;
    internal bool NavInitRequestFromMove;
    internal GuiNavItemData NavInitResult;
    internal GuiWindow? NavCursorWindow;
    internal GuiRect NavCursorRect;
    internal int NavCursorFrame = -1;
    internal int ActiveIdUsingNavDirMask;
    internal bool ActiveIdUsingTab;
    internal GuiInputSource ActiveIdSource;
    internal GuiWindow? NavWindowingTarget;
    internal GuiWindow? NavWindowingListWindow;
    internal float NavWindowingTimer;
    internal float NavWindowingHighlightAlpha;
    internal bool NavWindowingToggleLayer;
    internal GuiKey NavWindowingToggleKey;
    internal GuiWindow? FocusRequestWindow;

    internal int DisabledStackSize;
    internal bool ItemIgnorePopupBlock;
    internal float DisabledAlphaBackup;
    internal int ButtonRepeatStackSize;

    internal Vector2 MousePosPrev = new Vector2(float.NaN);
    internal readonly bool[] MouseClicked = new bool[(int)GuiMouseButton.Count];
    internal readonly bool[] MouseReleased = new bool[(int)GuiMouseButton.Count];
    internal readonly bool[] MouseDoubleClicked = new bool[(int)GuiMouseButton.Count];
    internal readonly bool[] MouseDownOwned = new bool[(int)GuiMouseButton.Count];
    internal readonly float[] MouseDownDuration = new float[(int)GuiMouseButton.Count];
    internal readonly float[] MouseDownDurationPrev = new float[(int)GuiMouseButton.Count];
    internal readonly float[] MouseDragMaxDistanceSqr = new float[(int)GuiMouseButton.Count];
    internal readonly Vector2[] MouseClickedPos = new Vector2[(int)GuiMouseButton.Count];
    internal readonly double[] MouseClickedTime = new double[(int)GuiMouseButton.Count];
    internal readonly float[] KeysDownDuration = new float[(int)GuiKey.Count];
    internal readonly float[] KeysDownDurationPrev = new float[(int)GuiKey.Count];
    internal readonly GuiKey[] KeysDownModifiers = new GuiKey[(int)GuiKey.Count];
    internal GuiKey KeyModsPrevious;

    internal int FrameCountEnded = -1;
    internal int FrameCountRendered = -1;
    internal int BeginOrder;

    internal uint HoverDelayId;
    internal uint HoverDelayIdPreviousFrame;
    internal float HoverDelayTimer;
    internal uint HoverDelaySharedId;
    internal float HoverDelaySharedTimer;
    internal uint HoverItemUnlockedStationaryId;
    internal float MouseStationaryTimer;

    internal uint NavId;
    internal bool NavHighlightItemUnderNav;

    internal bool DragDropActive;
    internal bool DragDropWithinSource;
    internal bool DragDropWithinTarget;
    internal GuiDragDropFlags DragDropSourceFlags;
    internal int DragDropSourceFrameCount = -1;
    internal int DragDropMouseButton = -1;
    internal GuiRect DragDropTargetRect;
    internal GuiRect DragDropTargetClipRect;
    internal uint DragDropTargetId;
    internal GuiDragDropFlags DragDropAcceptFlags;
    internal float DragDropAcceptIdCurrRectSurface;
    internal uint DragDropAcceptIdCurr;
    internal uint DragDropAcceptIdPrev;
    internal int DragDropAcceptFrameCount = -1;
    internal uint DragDropHoldJustPressedId;

    internal uint FocusRequestId;

    internal float ScrollbarClickDeltaToGrabCenter;
    internal float DragAccumulator;
    internal uint TempInputId;
    internal GuiPlatformImeData PlatformImeData;
    internal GuiPlatformImeData PlatformImeDataPrevious;
    internal bool TempInputFocusPending;
    internal GuiTable? CurrentTable;
    internal float ComboHeightOverride;
    internal int FramerateIndex;
    internal float FramerateSum;

    internal bool SettingsLoaded;
    internal float SettingsDirtyTimer;
    internal uint DockNodeIdCounter;
    internal int MainMenuBarFrame = -1;
    internal float MainMenuBarHeight;
    internal GuiDockTarget DockTarget;
    internal GuiWindow? DockUndockWindow;
    internal Vector2 DockUndockOffset;

    internal Vector4 ColorPickerLastColor;
    internal float ColorPickerLastHue;
    internal float ColorPickerLastSaturation;
    internal Vector4 ColorPickerReference;
    internal bool ColorPickerDragHue;
    internal GuiColorEditFlags ColorPickerOptions = GuiColorEditFlags.PickerHueBar;
    internal readonly char[] ColorPickerHex = new char[ColorHexLength];
}
