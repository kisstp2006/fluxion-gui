// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What the SetNextWindow functions set for the next <see cref="Gui.Begin(string, GuiWindowFlags)"/>.</summary>
internal struct GuiNextWindowData
{
    public GuiCond PosCond;
    public GuiCond SizeCond;
    public GuiCond CollapsedCond;
    public GuiCond ScrollCond;
    public Vector2 PosVal;
    public Vector2 PosPivotVal;
    public Vector2 SizeVal;
    public Vector2 ContentSizeVal;
    public Vector2 ScrollVal;
    public bool HasContentSize;
    public bool CollapsedVal;
    public bool HasFocus;
    public bool HasSizeConstraint;
    public Vector2 SizeConstraintMin;
    public Vector2 SizeConstraintMax;
    public float BgAlphaVal;
    public bool HasBgAlpha;
    public GuiCond DockCond;
    public uint DockId;

    public void Clear() => this = default;
}
