// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>The layout state of a window while its items are submitted; reset by every first <see cref="Gui.Begin(string, GuiWindowFlags)"/> of a frame.</summary>
internal sealed class GuiWindowTempData
{
    public Vector2 CursorPos;
    public Vector2 CursorPosPrevLine;
    public Vector2 CursorStartPos;
    public Vector2 CursorMaxPos;
    public Vector2 CurrLineSize;
    public Vector2 PrevLineSize;
    public float CurrLineTextBaseOffset;
    public float PrevLineTextBaseOffset;
    public bool IsSameLine;
    public float Indent;
    public float ColumnsOffset;
    public float GroupOffset;
    public int TreeDepth;
    public uint TreeHasStackDataDepthMask;
    public GuiNavLayer NavLayerCurrent;
    public GuiLayoutType LayoutType;
    public bool MenuBarAppending;
    public Vector2 MenuBarOffset;
    public float ItemWidth;
    public float TextWrapPos = -1;
    public GuiList<float> ItemWidthStack { get; } = new();
    public GuiList<float> TextWrapPosStack { get; } = new();

    public void Reset()
    {
        (CurrLineSize, PrevLineSize, CurrLineTextBaseOffset, PrevLineTextBaseOffset, IsSameLine) = (Vector2.Zero, Vector2.Zero, 0, 0, false);
        (ColumnsOffset, GroupOffset, TreeDepth, LayoutType, MenuBarAppending, MenuBarOffset, TextWrapPos) = (0, 0, 0, GuiLayoutType.Vertical, false, Vector2.Zero, -1);
        TreeHasStackDataDepthMask = 0;
        NavLayerCurrent = GuiNavLayer.Main;
        ItemWidthStack.Clear();
        TextWrapPosStack.Clear();
    }
}
