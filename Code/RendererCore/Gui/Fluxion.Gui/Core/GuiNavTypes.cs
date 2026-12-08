// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The layers of a window that navigation moves in: its contents, and its menu bar and title bar buttons.</summary>
internal enum GuiNavLayer
{
    Main,
    Menu,
    Count,
}

/// <summary>How an item was activated by navigation.</summary>
[System.Flags]
internal enum GuiActivateFlags
{
    None = 0,

    /// <summary>Enter or the gamepad's input button: text fields, drags and sliders start typing.</summary>
    PreferInput = 1 << 0,

    /// <summary>Space or the gamepad's activate button: drags and sliders are moved with the arrows.</summary>
    PreferTweak = 1 << 1,

    /// <summary>Tab moved to the item.</summary>
    FromTabbing = 1 << 2,

    /// <summary>A shortcut of <see cref="Gui.SetNextItemShortcut"/> activated the item.</summary>
    FromShortcut = 1 << 3,

    /// <summary><see cref="Gui.SetKeyboardFocusHere"/> moved to the item.</summary>
    FromFocusApi = 1 << 4,
}

/// <summary>Where the input that made an item active came from.</summary>
internal enum GuiInputSource
{
    None,
    Mouse,
    Keyboard,
    Gamepad,
}

/// <summary>What a navigation move request does.</summary>
[System.Flags]
internal enum GuiNavMoveFlags
{
    None = 0,

    /// <summary>Tab or Shift+Tab: the next or previous item in submission order.</summary>
    Tabbing = 1 << 0,

    /// <summary>The current item may be the result, for page moves.</summary>
    AllowCurrentNavId = 1 << 1,

    /// <summary>Page Up or Page Down.</summary>
    PageMove = 1 << 2,

    /// <summary>A request handed on from a child menu to its menu bar or wrapped around a popup, which is not handed on again.</summary>
    Forwarded = 1 << 3,

    /// <summary>Home or End: the window scrolls to its top or bottom edge with the result.</summary>
    ScrollToEdgeY = 1 << 4,
}

/// <summary>An item that navigation found: its window and place, and how close it was to where navigation started.</summary>
internal struct GuiNavItemData
{
    public GuiWindow? Window;
    public uint Id;
    public GuiNavLayer Layer;
    public GuiRect Rect;
    public GuiRect RectRel;
    public GuiItemFlags Flags;
    public uint FocusScopeId;
    public long SelectionUserData;
    public float DistBox;
    public float DistCenter;
    public float DistAxial;

    public void Clear() => this = new GuiNavItemData
    {
        SelectionUserData = Gui.SelectionUserDataInvalid,
        DistBox = float.MaxValue,
        DistCenter = float.MaxValue,
        DistAxial = float.MaxValue,
    };
}
