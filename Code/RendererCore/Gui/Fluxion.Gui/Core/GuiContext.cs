// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// All state of one immediate mode UI: its input and output, its style, its windows and the draw data of its frames. Create contexts with
/// <see cref="Gui.CreateContext"/>; the functions of <see cref="Gui"/> work on the current context. Several contexts may share a font atlas.
/// </summary>
public sealed partial class GuiContext : IDisposable
{
    internal const int FramerateSamples = 60;
    internal const int ColorHexLength = 9;

    internal GuiContext(GuiFontAtlas? sharedFontAtlas)
    {
        FontAtlas = sharedFontAtlas ?? new GuiFontAtlas();
        OwnsFontAtlas = sharedFontAtlas is null;
        BackgroundDrawList = new GuiDrawList(DrawListSharedData, "##Background");
        ForegroundDrawList = new GuiDrawList(DrawListSharedData, "##Foreground");
        ModalDimDrawList = new GuiDrawList(DrawListSharedData, "##ModalDim");
        NavWindowingDimDrawList = new GuiDrawList(DrawListSharedData, "##NavWindowingDim");
        Array.Fill(KeysDownDuration, -1);
        Array.Fill(KeysDownDurationPrev, -1);
        Array.Fill(MouseDownDuration, -1);
        Array.Fill(MouseDownDurationPrev, -1);
        Array.Fill(MouseClickedTime, double.MinValue);
    }

    /// <summary>The input and output.</summary>
    public GuiIO IO { get; } = new();

    /// <summary>The style.</summary>
    public GuiStyle Style { get; } = new();

    /// <summary>The fonts.</summary>
    public GuiFontAtlas FontAtlas { get; }

    /// <summary>The number of frames that began.</summary>
    public int FrameCount { get; internal set; }

    /// <summary>The time in seconds since the context was created, summed from <see cref="GuiIO.DeltaTime"/>.</summary>
    public double Time { get; internal set; }

    /// <summary>True between <see cref="Gui.NewFrame"/> and <see cref="Gui.EndFrame"/>.</summary>
    public bool WithinFrameScope { get; internal set; }

    /// <summary>The draw data of the last <see cref="Gui.Render"/>.</summary>
    public GuiDrawData DrawData { get; } = new();

    /// <summary>The mouse cursor the UI asks for in this frame.</summary>
    public GuiMouseCursor MouseCursor { get; internal set; }

    /// <summary>The number of windows that were ever begun.</summary>
    public int WindowCount => Windows.Count;

    private bool _disposed;

    internal bool OwnsFontAtlas { get; }

    internal GuiDrawListSharedData DrawListSharedData { get; } = new();

    internal GuiDrawList BackgroundDrawList { get; }

    internal GuiDrawList ForegroundDrawList { get; }

    internal GuiDrawList ModalDimDrawList { get; }

    internal GuiDrawList NavWindowingDimDrawList { get; }

    internal GuiList<GuiWindow> Windows { get; } = new();

    internal GuiMap<uint, GuiWindow> WindowsById { get; } = new();

    internal GuiList<GuiWindow> CurrentWindowStack { get; } = new();

    internal GuiList<GuiStyleMod> ColorStack { get; } = new();

    internal GuiList<GuiStyleMod> StyleVarStack { get; } = new();

    internal GuiList<GuiGroupData> GroupStack { get; } = new();

    internal GuiList<GuiPopupData> OpenPopupStack { get; } = new();

    internal GuiList<GuiPopupData> BeginPopupStack { get; } = new();

    internal GuiList<char> TextScratch { get; } = new();

    internal GuiList<string> ListBoxLabels { get; } = new();

    internal GuiList<GuiTable> TablePool { get; } = new();

    internal GuiMap<uint, GuiTableState> TableStates { get; } = new();

    internal GuiMap<uint, GuiWindowSettings> SettingsWindows { get; } = new();

    internal GuiMap<uint, GuiTableSettings> SettingsTables { get; } = new();

    internal GuiMap<uint, GuiDockNode> DockNodes { get; } = new();

    internal GuiList<GuiDockNode> DockNodeList { get; } = new();

    internal GuiMap<uint, string> PopupNames { get; } = new();

    internal GuiMap<uint, GuiTabBar> TabBars { get; } = new();

    internal GuiList<GuiTabBar> CurrentTabBarStack { get; } = new();

    internal GuiList<int> TabShrinkOrder { get; } = new();

    internal GuiList<(GuiFont Font, float Size)> FontStack { get; } = new();

    internal GuiList<GuiTreeNodeStackData> TreeNodeStack { get; } = new();

    internal GuiList<GuiItemFlags> ItemFlagsStack { get; } = new();

    internal GuiMap<GuiKey, int> KeyRoutingIndex { get; } = new();

    internal GuiList<GuiKeyRoutingData> KeyRoutingTable { get; } = new();

    internal GuiMap<GuiKey, string> KeyChordNames { get; } = new();

    internal GuiList<uint> FocusScopeStack { get; } = new();

    internal uint CurrentFocusScopeId => FocusScopeStack.IsEmpty ? 0 : FocusScopeStack.Last();

    internal GuiList<GuiMultiSelectTempData> MultiSelectTempData { get; } = new();

    internal GuiMap<uint, GuiMultiSelectState> MultiSelectStorage { get; } = new();

    internal GuiBoxSelectState BoxSelectState { get; } = new();

    internal uint[] PackedColors { get; } = new uint[(int)GuiCol.Count];

    internal float[] FramerateHistory { get; } = new float[FramerateSamples];

    internal GuiPayload DragDropPayload { get; } = new();

    internal GuiInputTextState InputTextState { get; } = new();

    internal GuiInputTextCallbackData InputTextCallbackData { get; } = new();

    internal GuiDebugTools DebugTools { get; } = new();

    /// <summary>
    /// Saves the settings to <see cref="GuiIO.IniFilename"/>, stops the context being current and releases the windows, the draw lists and, when
    /// the context created it, the font atlas; <see cref="Gui.DestroyContext"/> does the same.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Gui.ContextDestroying(this);
        foreach (var window in Windows)
            window.Dispose();
        Windows.Dispose();
        WindowsById.Dispose();
        CurrentWindowStack.Dispose();
        ColorStack.Dispose();
        StyleVarStack.Dispose();
        GroupStack.Dispose();
        OpenPopupStack.Dispose();
        BeginPopupStack.Dispose();
        TextScratch.Dispose();
        DebugTools.Dispose();
        ListBoxLabels.Dispose();
        TablePool.Dispose();
        TableStates.Dispose();
        SettingsWindows.Dispose();
        SettingsTables.Dispose();
        foreach (var node in DockNodeList)
            node.Dispose();
        DockNodes.Dispose();
        DockNodeList.Dispose();
        PopupNames.Dispose();
        foreach (var (_, tabBar) in TabBars)
            tabBar.Dispose();
        TabBars.Dispose();
        CurrentTabBarStack.Dispose();
        TabShrinkOrder.Dispose();
        FontStack.Dispose();
        TreeNodeStack.Dispose();
        ItemFlagsStack.Dispose();
        KeyRoutingIndex.Dispose();
        KeyRoutingTable.Dispose();
        KeyChordNames.Dispose();
        FocusScopeStack.Dispose();
        foreach (var multiSelect in MultiSelectTempData)
            multiSelect.IO.Requests.Dispose();
        MultiSelectTempData.Dispose();
        MultiSelectStorage.Dispose();
        InputTextState.Dispose();
        BackgroundDrawList.Dispose();
        ForegroundDrawList.Dispose();
        ModalDimDrawList.Dispose();
        NavWindowingDimDrawList.Dispose();
        DrawData.CmdLists.Dispose();
        IO.InputQueueCharacters.Dispose();
        IO.DisposePreedit();
        if (OwnsFontAtlas)
            FontAtlas.Dispose();
    }

    internal GuiWindow? FindWindowById(uint id) => WindowsById.TryGetValue(id, out var window) ? window : null;
}
