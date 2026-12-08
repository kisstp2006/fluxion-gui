// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>
    /// A line that can be selected, highlighted when <paramref name="selected"/>; returns true when it was clicked. In popups a click closes the
    /// popup. Inside <see cref="BeginMultiSelect"/>, after <see cref="SetNextItemSelectionUserData"/>, it takes part in the selection of the list.
    /// </summary>
    public static bool Selectable(ReadOnlySpan<char> label, bool selected = false, GuiSelectableFlags flags = GuiSelectableFlags.None, Vector2 size = default)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(label);
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var itemSize = new Vector2(size.X != 0 ? size.X : labelSize.X, size.Y != 0 ? size.Y : labelSize.Y);
        var position = window.DC.CursorPos;
        position.Y += window.DC.CurrLineTextBaseOffset;
        ItemSize(itemSize, 0);
        var maxX = (flags & GuiSelectableFlags.SpanAllColumns) != 0 ? window.WorkRect.Max.X : GetContentRegionMaxAbsolute(window).X;
        var spanWidth = window.DC.LayoutType == GuiLayoutType.Vertical && (size.X == 0 || (flags & GuiSelectableFlags.SpanAvailWidth) != 0);
        if (spanWidth)
            itemSize.X = float.Max(itemSize.X, maxX - position.X);
        var rect = new GuiRect(position, position + itemSize);
        var spacing = new Vector2(float.Floor(style.ItemSpacing.X * Half), float.Floor(style.ItemSpacing.Y * Half));
        var interact = new GuiRect(rect.Min - new Vector2(window.DC.LayoutType == GuiLayoutType.Horizontal ? spacing.X : 0, spacing.Y), rect.Max + new Vector2(window.DC.LayoutType == GuiLayoutType.Horizontal ? spacing.X : 0, style.ItemSpacing.Y - spacing.Y));
        var visible = ItemAdd(interact, id);
        var isMultiSelect = (context.LastItemFlags & ItemFlagIsMultiSelect) != 0;
        if (!visible && (!isMultiSelect || !context.BoxSelectState.UnclipMode || !context.BoxSelectState.UnclipRect.Overlaps(interact)))
            return false;
        var disabled = (flags & GuiSelectableFlags.Disabled) != 0;
        var buttonFlags = GuiButtonFlags.None;
        if ((flags & GuiSelectableFlags.SelectOnClick) != 0)
            buttonFlags |= GuiButtonFlags.PressedOnClick;
        if ((flags & GuiSelectableFlags.SelectOnRelease) != 0)
            buttonFlags |= GuiButtonFlags.PressedOnRelease;
        if ((flags & GuiSelectableFlags.NoHoldingActiveId) != 0)
            buttonFlags |= GuiButtonFlags.NoHoldingActiveId;
        if ((flags & GuiSelectableFlags.AllowDoubleClick) != 0)
            buttonFlags |= GuiButtonFlags.PressedOnDoubleClick | GuiButtonFlags.PressedOnClick;
        if ((flags & GuiSelectableFlags.AllowOverlap) != 0)
            buttonFlags |= GuiButtonFlags.AllowOverlap;
        if (disabled)
            buttonFlags |= GuiButtonFlags.Disabled;
        var wasSelected = selected;
        if (isMultiSelect)
            MultiSelectItemHeader(context, id, ref selected, ref buttonFlags);
        var pressed = ButtonBehavior(interact, id, out var hovered, out var held, buttonFlags);
        if (isMultiSelect)
            MultiSelectItemFooter(context, window, id, ref selected, ref pressed);
        if (pressed)
            MarkItemEdited(id);
        if (selected != wasSelected)
            context.LastItemStatus |= GuiItemStatusFlags.ToggledSelection;
        if (hovered || selected)
        {
            var color = GetColorU32(held && hovered ? GuiCol.HeaderActive : hovered ? GuiCol.HeaderHovered : GuiCol.Header);
            window.DrawList.AddRectFilled(interact.Min, interact.Max, color);
        }

        if (disabled)
            PushStyleColor(GuiCol.Text, style.Colors[(int)GuiCol.TextDisabled]);
        RenderTextClipped(rect.Min, new Vector2(float.Max(rect.Max.X, maxX), rect.Max.Y), text, labelSize, style.SelectableTextAlign, interact);
        if (disabled)
            PopStyleColor();
        if (pressed && (window.Flags & GuiWindowFlags.Popup) != 0 && (flags & GuiSelectableFlags.DontClosePopups) == 0)
            CloseCurrentPopup();
        return pressed;
    }

    /// <summary>A selectable that toggles <paramref name="selected"/> when it is clicked.</summary>
    public static bool Selectable(string label, ref bool selected, GuiSelectableFlags flags = GuiSelectableFlags.None, Vector2 size = default)
    {
        if (!Selectable(label, selected, flags, size))
            return false;
        selected = !selected;
        return true;
    }
}
