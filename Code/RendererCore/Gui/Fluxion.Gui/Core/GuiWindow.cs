// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>A window, child window, popup or tooltip with its persistent state, its layout state and its draw list.</summary>
internal sealed class GuiWindow : IDisposable
{
    private readonly GuiContext _context;

    public GuiWindow(GuiContext context, string name, uint id)
    {
        _context = context;
        Name = name;
        ID = id;
        MoveId = Gui.HashString("#MOVE", id);
        CloseId = Gui.HashString("#CLOSE", id);
        CollapseId = Gui.HashString("#COLLAPSE", id);
        ResizeId = Gui.HashString("#RESIZE", id);
        ScrollXId = Gui.HashString("#SCROLLX", id);
        ScrollYId = Gui.HashString("#SCROLLY", id);
        DrawList = new GuiDrawList(context.DrawListSharedData, name);
        RootWindow = this;
        TabId = Gui.HashString("#TAB", id);
    }

    public string Name { get; }

    public uint ID { get; }

    public uint MoveId { get; }

    public uint CloseId { get; }

    public uint CollapseId { get; }

    public uint ResizeId { get; }

    public uint ScrollXId { get; }

    public uint ScrollYId { get; }

    public GuiDrawList DrawList { get; }

    public GuiWindowTempData DC { get; } = new();

    public GuiList<uint> IDStack { get; } = new();

    public GuiList<GuiWindow> ChildWindows { get; } = new();

    public GuiMap<uint, int> StateStorage { get; } = new();

    public GuiWindowFlags Flags;
    public Vector2 Pos;
    public Vector2 Size;
    public Vector2 SizeFull;
    public Vector2 ContentSize;
    public Vector2 ContentSizeIdeal;
    public Vector2 WindowPadding;
    public float WindowRounding;
    public float WindowBorderSize;
    public Vector2 Scroll;
    public Vector2 ScrollMax;
    public Vector2 ScrollTarget = new Vector2(float.NaN);
    public Vector2 ScrollTargetCenterRatio;
    public bool ScrollbarX;
    public bool ScrollbarY;
    public bool Active;
    public bool WasActive;

    /// <summary>The item of each navigation layer that had the focus last, given back the focus when the window gets it again.</summary>
    internal readonly uint[] NavLastIds = new uint[(int)GuiNavLayer.Count];

    /// <summary>Where the item of <see cref="NavLastIds"/> is, relative to <see cref="GuiWindowTempData.CursorStartPos"/>.</summary>
    internal readonly GuiRect[] NavRectRel = new GuiRect[(int)GuiNavLayer.Count];

    /// <summary>A bit for each navigation layer that had items in the last frame, and the bits of this frame.</summary>
    internal int NavLayersActiveMask;
    internal int NavLayersActiveMaskNext;

    /// <summary>The last item of the window that began this one, which <see cref="Gui.End"/> makes the last item again.</summary>
    internal (uint Id, GuiRect Rect, GuiItemStatusFlags Status, bool AllowOverlap) ParentLastItem;
    public bool Appearing;
    public bool Hidden;
    public bool SkipItems;
    public bool Collapsed;
    public bool WantCollapseToggle;
    public bool IsFallbackWindow;
    public bool WriteAccessed;
    public bool HasCloseButton;
    public float FontWindowScale = 1;
    public int HiddenFrames;
    public int AutoFitFramesX;
    public int AutoFitFramesY;
    public int BeginCount;
    public int LastFrameActive = -1;
    public int CreatedFrame;
    public int BeginOrderWithinFrame;
    public float BgAlpha = -1;
    public GuiCol ResizeGripColor = GuiCol.ResizeGrip;
    public bool ChildHasBorder;
    public float MenuLabelWidth;
    public float MenuShortcutWidth;
    public float MenuLabelWidthPrevious;
    public float MenuShortcutWidthPrevious;
    public GuiRect BackupClipRect;
    public Vector2 ContentSizeExplicit;
    public float ItemWidthDefault;
    public float TitleBarHeight;
    public float MenuBarHeight;
    public uint PopupId;
    public GuiCond SetWindowPosAllowFlags = GuiCond.Always | GuiCond.Once | GuiCond.FirstUseEver | GuiCond.Appearing;
    public GuiCond SetWindowSizeAllowFlags = GuiCond.Always | GuiCond.Once | GuiCond.FirstUseEver | GuiCond.Appearing;
    public GuiCond SetWindowCollapsedAllowFlags = GuiCond.Always | GuiCond.Once | GuiCond.FirstUseEver | GuiCond.Appearing;
    public GuiRect OuterRectClipped;
    public GuiRect InnerRect;
    public GuiRect InnerClipRect;
    public GuiRect WorkRect;
    public GuiRect ClipRect;
    public GuiRect TitleBarRect;
    public GuiRect MenuBarRect;
    public GuiWindow? ParentWindow;
    public GuiWindow? ParentWindowInBeginStack;
    public GuiWindow RootWindow;
    public uint DockId;
    public int DockOrder = -1;
    public GuiDockNode? DockNode;
    public bool DockIsActive;
    public bool DockTabWantClose;
    public bool IsDockHost;
    public Vector2 SizeUndocked;
    public uint TabId;
    public GuiWindow? DockHostWindow;
    public GuiRect HitTestHole;

    public GuiList<GuiWindow> DockedWindows { get; } = new();

    public GuiWindow RootWindowDockTree => DockIsActive && DockHostWindow is { } host ? host.RootWindowDockTree : RootWindow == this ? this : RootWindow.RootWindowDockTree;

    public uint GetID(ReadOnlySpan<char> label)
    {
        var id = Gui.HashLabel(label, IDStack.IsEmpty ? ID : IDStack.Last());
        if (id == _context.DebugHookIdInfo)
            Gui.DebugHookIdInfo(_context, this, id, GuiIdSource.String, label, 0);
        return id;
    }

    public uint GetID(int value)
    {
        var id = Gui.HashInt(value, IDStack.IsEmpty ? ID : IDStack.Last());
        if (id == _context.DebugHookIdInfo)
            Gui.DebugHookIdInfo(_context, this, id, GuiIdSource.Integer, default, value);
        return id;
    }

    /// <summary>An id for an item without one, from its place in the window; it changes when the item moves.</summary>
    public uint GetIDFromRectangle(GuiRect rect)
    {
        var seed = IDStack.IsEmpty ? ID : IDStack.Last();
        seed = Gui.HashInt((int)(rect.Min.X - Pos.X), seed);
        seed = Gui.HashInt((int)(rect.Min.Y - Pos.Y), seed);
        seed = Gui.HashInt((int)(rect.Max.X - Pos.X), seed);
        var id = Gui.HashInt((int)(rect.Max.Y - Pos.Y), seed);
        if (id == _context.DebugHookIdInfo)
            Gui.DebugHookIdInfo(_context, this, id, GuiIdSource.Rectangle, default, 0);
        return id;
    }

    public int GetStateInt(uint key, int defaultValue) => StateStorage.TryGetValue(key, out var value) ? value : defaultValue;

    public bool IsChildOf(GuiWindow? potentialParent)
    {
        for (var window = this; window is not null; window = window.ParentWindow ?? window.ParentWindowInBeginStack)
        {
            if (window == potentialParent)
                return true;
            if (window.ParentWindow is null && (window.Flags & GuiWindowFlags.Popup) == 0)
                return false;
        }

        return false;
    }

    public void Dispose()
    {
        DrawList.Dispose();
        DC.ItemWidthStack.Dispose();
        DC.TextWrapPosStack.Dispose();
        IDStack.Dispose();
        ChildWindows.Dispose();
        DockedWindows.Dispose();
        StateStorage.Dispose();
    }
}
