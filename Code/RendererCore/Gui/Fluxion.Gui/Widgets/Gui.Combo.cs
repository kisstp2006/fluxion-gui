// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const int ComboSmallItems = 4;
    private const int ComboRegularItems = 8;
    private const int ComboLargeItems = 20;
    private const string ComboPopupId = "##ComboPopup";
    private const float ListBoxDefaultItems = 7.25f;

    /// <summary>Begins a combo box that shows <paramref name="previewValue"/>; returns true while its popup is open, then declare the items and call <see cref="EndCombo"/>.</summary>
    public static bool BeginCombo(string label, ReadOnlySpan<char> previewValue, GuiComboFlags flags = GuiComboFlags.None)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var id = window.GetID(label);
        var popupId = HashString(ComboPopupId, id);
        var text = FindRenderedText(label);
        var labelSize = CalcTextSize(text);
        var arrow = (flags & GuiComboFlags.NoArrowButton) != 0 ? 0 : GetFrameHeight();
        var width = (flags & GuiComboFlags.NoPreview) != 0 ? arrow : CalcItemWidth();
        context.NextItemData.HasWidth = false;
        var frame = new GuiRect(window.DC.CursorPos, window.DC.CursorPos + new Vector2(width, labelSize.Y + (style.FramePadding.Y * 2)));
        var total = new GuiRect(frame.Min, frame.Max + new Vector2(labelSize.X > 0 ? style.ItemInnerSpacing.X + labelSize.X : 0, 0));
        ItemSize(total, style.FramePadding.Y);
        if (!ItemAdd(total, id))
            return false;
        var pressed = ButtonBehavior(frame, id, out var hovered, out _, GuiButtonFlags.PressedOnClick);
        var open = IsPopupOpenAtLevel(context, popupId);
        if (pressed && !open)
        {
            OpenPopupEx(popupId, GuiPopupFlags.MouseButtonLeft);
            open = true;
        }

        var drawList = window.DrawList;
        var previewMaxX = frame.Max.X - arrow;
        if ((flags & GuiComboFlags.NoPreview) == 0)
            drawList.AddRectFilled(frame.Min, new Vector2(previewMaxX, frame.Max.Y), GetColorU32(hovered ? GuiCol.FrameBgHovered : GuiCol.FrameBg), style.FrameRounding, arrow > 0 ? GuiDrawFlags.RoundCornersLeft : GuiDrawFlags.RoundCornersAll);
        if (arrow > 0)
        {
            drawList.AddRectFilled(new Vector2(previewMaxX, frame.Min.Y), frame.Max, GetColorU32(open || hovered ? GuiCol.ButtonHovered : GuiCol.Button), style.FrameRounding,
                width <= arrow ? GuiDrawFlags.RoundCornersAll : GuiDrawFlags.RoundCornersRight);
            if (previewMaxX + arrow <= frame.Max.X + 1)
                RenderArrow(drawList, new Vector2(previewMaxX + style.FramePadding.Y, frame.Min.Y + style.FramePadding.Y), GetColorU32(GuiCol.Text), GuiDir.Down);
        }

        if (style.FrameBorderSize > 0)
            drawList.AddRect(frame.Min, frame.Max, GetColorU32(GuiCol.Border), style.FrameRounding, GuiDrawFlags.None, style.FrameBorderSize);
        if ((flags & GuiComboFlags.NoPreview) == 0 && !previewValue.IsEmpty)
            RenderTextClipped(frame.Min + style.FramePadding, new Vector2(previewMaxX, frame.Max.Y), previewValue, CalcTextSize(previewValue), Vector2.Zero, frame);
        if (labelSize.X > 0)
            RenderText(new Vector2(frame.Max.X + style.ItemInnerSpacing.X, frame.Min.Y + style.FramePadding.Y), text, false);
        if (!open)
            return false;
        return BeginComboPopup(context, popupId, frame, flags);
    }

    /// <summary>Ends the combo box of a <see cref="BeginCombo"/> that returned true.</summary>
    public static void EndCombo() => EndPopup();

    /// <summary>A combo box of the items; returns true when <paramref name="currentItem"/> changed.</summary>
    public static bool Combo(string label, ref int currentItem, ReadOnlySpan<string> items, int popupMaxHeightInItems = -1)
    {
        var preview = currentItem >= 0 && currentItem < items.Length ? items[currentItem] : string.Empty;
        if (popupMaxHeightInItems > 0)
            SetComboHeight(popupMaxHeightInItems);
        if (!BeginCombo(label, preview))
            return false;
        var changed = false;
        for (var index = 0; index < items.Length; ++index)
        {
            PushID(index);
            if (Selectable(items[index], index == currentItem) && index != currentItem)
            {
                currentItem = index;
                changed = true;
            }

            if (index == currentItem)
                SetItemDefaultFocus();
            PopID();
        }

        EndCombo();
        if (changed)
            MarkItemEdited(Context.LastItemId);
        return changed;
    }

    /// <summary>A combo box of the items in <paramref name="itemsSeparatedByZeros"/>, such as "One\0Two\0Three\0".</summary>
    public static bool Combo(string label, ref int currentItem, string itemsSeparatedByZeros, int popupMaxHeightInItems = -1)
    {
        var preview = GetZeroSeparatedItem(itemsSeparatedByZeros, currentItem);
        if (popupMaxHeightInItems > 0)
            SetComboHeight(popupMaxHeightInItems);
        if (!BeginCombo(label, preview))
            return false;
        var changed = false;
        var index = 0;
        foreach (var range in itemsSeparatedByZeros.AsSpan().Split('\0'))
        {
            var item = itemsSeparatedByZeros.AsSpan()[range];
            if (item.IsEmpty)
                break;
            PushID(index);
            if (Selectable(item, index == currentItem) && index != currentItem)
            {
                currentItem = index;
                changed = true;
            }

            if (index == currentItem)
                SetItemDefaultFocus();
            PopID();
            ++index;
        }

        EndCombo();
        return changed;
    }

    /// <summary>Begins a framed list with room for about seven items; returns false when it is not visible. Call <see cref="EndListBox"/> only when it returned true.</summary>
    public static bool BeginListBox(string label, Vector2 size = default)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var style = context.Style;
        var frameSize = CalcItemSize(size, CalcItemWidth(), float.Floor((context.FontSize * ListBoxDefaultItems) + (style.FramePadding.Y * 2)));
        context.NextItemData.HasWidth = false;
        BeginGroup();
        context.ListBoxLabels.Add(label);
        PushStyleColor(GuiCol.ChildBg, style.Colors[(int)GuiCol.FrameBg]);
        PushStyleVar(GuiStyleVar.ChildRounding, style.FrameRounding);
        PushStyleVar(GuiStyleVar.WindowPadding, style.FramePadding);
        var visible = BeginChild(label, frameSize, false, GuiWindowFlags.AlwaysUseWindowPadding);
        PopStyleVar(2);
        PopStyleColor();
        if (visible)
            return true;
        EndListBox();
        return false;
    }

    /// <summary>Ends the list of a <see cref="BeginListBox"/> that returned true.</summary>
    public static void EndListBox()
    {
        var context = Context;
        EndChild();
        var label = context.ListBoxLabels.IsEmpty ? string.Empty : context.ListBoxLabels.Last();
        if (!context.ListBoxLabels.IsEmpty)
            context.ListBoxLabels.RemoveLast();
        var text = FindRenderedText(label);
        if (!text.IsEmpty)
        {
            SameLine(0, context.Style.ItemInnerSpacing.X);
            AlignTextToFramePadding();
            TextUnformatted(text);
        }

        EndGroup();
    }

    /// <summary>A list of the items; returns true when <paramref name="currentItem"/> changed. <paramref name="heightInItems"/> below 0 shows up to seven.</summary>
    public static bool ListBox(string label, ref int currentItem, ReadOnlySpan<string> items, int heightInItems = -1)
    {
        var context = Context;
        var shown = heightInItems > 0 ? heightInItems : int.Min(items.Length, (int)ListBoxDefaultItems);
        var height = float.Floor((GetTextLineHeightWithSpacing() * shown) - context.Style.ItemSpacing.Y + (context.Style.FramePadding.Y * 2));
        if (!BeginListBox(label, new Vector2(0, height)))
            return false;
        var changed = false;
        for (var index = 0; index < items.Length; ++index)
        {
            PushID(index);
            if (Selectable(items[index], index == currentItem) && index != currentItem)
            {
                currentItem = index;
                changed = true;
            }

            if (index == currentItem)
                SetItemDefaultFocus();
            PopID();
        }

        EndListBox();
        return changed;
    }

    private static bool BeginComboPopup(GuiContext context, uint popupId, GuiRect frame, GuiComboFlags flags)
    {
        var style = context.Style;
        var items = (flags & GuiComboFlags.HeightSmall) != 0 ? ComboSmallItems : (flags & GuiComboFlags.HeightLarge) != 0 ? ComboLargeItems : ComboRegularItems;
        var maxHeight = context.ComboHeightOverride > 0 ? context.ComboHeightOverride : (flags & GuiComboFlags.HeightLargest) != 0 ? float.MaxValue
            : ((context.FontSize + style.ItemSpacing.Y) * items) - style.ItemSpacing.Y + (style.WindowPadding.Y * 2);
        context.ComboHeightOverride = 0;
        SetNextWindowSizeConstraints(new Vector2(frame.Width, 0), new Vector2(float.MaxValue, maxHeight));
        var position = new Vector2(frame.Min.X, frame.Max.Y);
        if (context.FindWindowById(HashString(GetPopupName(context, popupId), 0)) is { } previous && position.Y + previous.SizeFull.Y > context.IO.DisplaySize.Y && frame.Min.Y - previous.SizeFull.Y >= 0)
            position.Y = frame.Min.Y - previous.SizeFull.Y;
        SetNextWindowPos(position);
        return BeginPopupEx(popupId, GuiWindowFlags.AlwaysAutoResize | GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoResize | GuiWindowFlags.NoSavedSettings | GuiWindowFlags.NoMove);
    }

    private static void SetComboHeight(int items)
    {
        var context = Context;
        var style = context.Style;
        context.ComboHeightOverride = ((context.FontSize + style.ItemSpacing.Y) * items) - style.ItemSpacing.Y + (style.WindowPadding.Y * 2);
    }

    private static ReadOnlySpan<char> GetZeroSeparatedItem(string items, int index)
    {
        var current = 0;
        foreach (var range in items.AsSpan().Split('\0'))
        {
            var item = items.AsSpan()[range];
            if (item.IsEmpty)
                break;
            if (current++ == index)
                return item;
        }

        return default;
    }
}
