// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>A tab of a tab bar, kept between frames.</summary>
internal struct GuiTabItem
{
    public uint Id;
    public GuiTabItemFlags Flags;
    public string Label;
    public int LastFrameVisible;
    public int LastFrameSelected;
    public float Offset;
    public float Width;
    public float ContentWidth;
    public int IndexDuringLayout;
    public bool WantClose;
    public bool IsButton;

    /// <summary>0 for tabs at the left, 1 for the others and 2 for tabs at the right.</summary>
    public readonly int Section => (Flags & GuiTabItemFlags.Leading) != 0 ? 0 : (Flags & GuiTabItemFlags.Trailing) != 0 ? 2 : 1;
}

/// <summary>A tab bar, kept between frames: its tabs, which one is selected, its scrolling and the reorder that dragging asked for.</summary>
internal sealed class GuiTabBar : IDisposable
{
    public uint Id;
    public GuiTabBarFlags Flags;
    public GuiList<GuiTabItem> Tabs { get; } = new();
    public uint SelectedTabId;
    public uint NextSelectedTabId;
    public uint VisibleTabId;
    public int CurrFrameVisible = -1;
    public int PrevFrameVisible = -1;
    public GuiRect BarRect;
    public float CurrTabsContentsHeight;
    public float PrevTabsContentsHeight;
    public float WidthAllTabs;
    public float OffsetNextTab;
    public float ScrollingAnim;
    public float ScrollingTarget;
    public float ScrollingRectMinX;
    public float ScrollingRectMaxX;
    public uint ReorderRequestTabId;
    public int ReorderRequestOffset;
    public bool WantLayout;
    public bool VisibleTabWasSubmitted;
    public bool ScrollToSelected;
    public int TabsActiveCount;
    public int LastTabItemIdx = -1;
    public int BeginCount;
    public float ItemSpacingY;
    public float ContentStartY;

    public int FindTab(uint id)
    {
        var tabs = Tabs.AsSpan();
        for (var index = 0; index < tabs.Length; ++index)
        {
            if (tabs[index].Id == id)
                return index;
        }

        return -1;
    }

    public void Dispose() => Tabs.Dispose();
}
