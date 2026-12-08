// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const string TabListPopupName = "##TabListPopup";
    private const string TabCloseName = "#CLOSE";
    private const string TabScrollLeftName = "##<";
    private const string TabScrollRightName = "##>";
    private const string TabListButtonName = "##v";
    private const float TabScrollSpeedInFonts = 70;
    private const float TabScrollButtonWidthInFonts = 0.9f;
    private const float UnsavedBulletScale = 0.8f;
    private const int TabSections = 3;

    /// <summary>Starts a bar of tabs; declare the tabs with <see cref="BeginTabItem(string, GuiTabItemFlags)"/> and end it with <see cref="EndTabBar"/> when it returns true.</summary>
    public static bool BeginTabBar(string strId, GuiTabBarFlags flags = GuiTabBarFlags.None)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var id = window.GetID(strId);
        if (!context.TabBars.TryGetValue(id, out var tabBar))
        {
            tabBar = new GuiTabBar { Id = id };
            context.TabBars.Insert(id, tabBar);
        }

        var style = context.Style;
        var cursor = window.DC.CursorPos;
        var bar = new GuiRect(cursor.X, cursor.Y, float.Max(window.WorkRect.Max.X, cursor.X), cursor.Y + context.FontSize + (style.FramePadding.Y * 2));
        window.IDStack.Add(tabBar.Id);
        context.CurrentTabBarStack.Add(tabBar);
        if (tabBar.CurrFrameVisible == context.FrameCount)
        {
            window.DC.CursorPos = new Vector2(tabBar.BarRect.Min.X, tabBar.BarRect.Max.Y + tabBar.ItemSpacingY);
            tabBar.BeginCount++;
            return true;
        }

        if ((flags & (GuiTabBarFlags.FittingPolicyShrink | GuiTabBarFlags.FittingPolicyScroll)) == 0)
            flags |= GuiTabBarFlags.FittingPolicyShrink;
        (tabBar.Flags, tabBar.BarRect, tabBar.WantLayout, tabBar.BeginCount) = (flags, bar, true, 1);
        (tabBar.PrevFrameVisible, tabBar.CurrFrameVisible) = (tabBar.CurrFrameVisible, context.FrameCount);
        (tabBar.PrevTabsContentsHeight, tabBar.CurrTabsContentsHeight) = (tabBar.CurrTabsContentsHeight, 0);
        (tabBar.ItemSpacingY, tabBar.TabsActiveCount, tabBar.LastTabItemIdx) = (style.ItemSpacing.Y, 0, -1);
        window.DC.CursorPos = new Vector2(bar.Min.X, bar.Max.Y + tabBar.ItemSpacingY);
        tabBar.ContentStartY = window.DC.CursorPos.Y;
        window.DC.CursorMaxPos.X = float.Max(window.DC.CursorMaxPos.X, bar.Min.X);
        if (style.TabBarBorderSize > 0)
        {
            var color = GetColorU32(IsTabBarFocused(context) ? GuiCol.TabActive : GuiCol.TabUnfocusedActive);
            window.DrawList.AddRectFilled(new Vector2(window.InnerClipRect.Min.X, bar.Max.Y - style.TabBarBorderSize), new Vector2(window.InnerClipRect.Max.X, bar.Max.Y), color);
        }

        return true;
    }

    /// <summary>Ends the tab bar of the last <see cref="BeginTabBar"/> that returned true.</summary>
    public static void EndTabBar()
    {
        var context = Context;
        if (context.CurrentTabBarStack.IsEmpty)
            return;
        var window = context.CurrentWindow!;
        var tabBar = context.CurrentTabBarStack.Last();
        if (tabBar.WantLayout)
            LayoutTabBar(context, tabBar);
        var contentsHeight = float.Max(window.DC.CursorPos.Y - tabBar.ContentStartY, 0);
        if (tabBar.VisibleTabWasSubmitted || tabBar.VisibleTabId == 0 || tabBar.BeginCount > 1)
        {
            tabBar.CurrTabsContentsHeight = float.Max(contentsHeight, tabBar.CurrTabsContentsHeight);
            window.DC.CursorPos.Y = tabBar.ContentStartY + tabBar.CurrTabsContentsHeight;
        }
        else
        {
            window.DC.CursorPos.Y = tabBar.ContentStartY + tabBar.PrevTabsContentsHeight;
        }

        window.DC.CursorMaxPos.Y = float.Max(window.DC.CursorMaxPos.Y, tabBar.BarRect.Max.Y);
        window.IDStack.RemoveLast();
        context.CurrentTabBarStack.RemoveLast();
    }

    /// <summary>Declares a tab of the current tab bar; true while it is selected, then declare its content and call <see cref="EndTabItem"/>.</summary>
    public static bool BeginTabItem(string label, GuiTabItemFlags flags = GuiTabItemFlags.None)
    {
        var open = true;
        return TabItem(label, ref open, false, flags, false);
    }

    /// <summary>A tab with a close button, which sets <paramref name="open"/> to false; a closed tab is not shown.</summary>
    public static bool BeginTabItem(string label, ref bool open, GuiTabItemFlags flags = GuiTabItemFlags.None)
        => TabItem(label, ref open, true, flags, false);

    /// <summary>Ends the content of the tab of the last <see cref="BeginTabItem(string, GuiTabItemFlags)"/> that returned true.</summary>
    public static void EndTabItem()
    {
        var context = Context;
        if (context.CurrentTabBarStack.IsEmpty)
            return;
        var tabBar = context.CurrentTabBarStack.Last();
        if (tabBar.LastTabItemIdx < 0)
            return;
        if ((tabBar.Tabs[tabBar.LastTabItemIdx].Flags & GuiTabItemFlags.NoPushId) == 0)
            context.CurrentWindow!.IDStack.RemoveLast();
    }

    /// <summary>A tab that behaves like a button, such as a "+" at the end of the bar; true when it is pressed.</summary>
    public static bool TabItemButton(string label, GuiTabItemFlags flags = GuiTabItemFlags.None)
    {
        var open = true;
        return TabItem(label, ref open, false, flags | GuiTabItemFlags.NoReorder, true);
    }

    /// <summary>Closes the tab with the label in the current tab bar, before its <see cref="BeginTabItem(string, GuiTabItemFlags)"/>, as a document whose unsaved changes were dealt with.</summary>
    public static void SetTabItemClosed(string label)
    {
        var context = Context;
        if (context.CurrentTabBarStack.IsEmpty)
            return;
        var tabBar = context.CurrentTabBarStack.Last();
        var index = tabBar.FindTab(context.CurrentWindow!.GetID(label));
        if (index >= 0)
            tabBar.Tabs[index].WantClose = true;
    }

    private static bool IsTabBarFocused(GuiContext context)
        => context.NavWindow is { } focused && context.CurrentWindow is { } window && focused.RootWindow == window.RootWindow;

    private static Vector2 CalcTabItemSize(GuiContext context, ReadOnlySpan<char> label, bool hasCloseOrUnsaved)
    {
        var style = context.Style;
        var width = CalcTextSize(FindRenderedText(label)).X + (style.FramePadding.X * 2);
        if (hasCloseOrUnsaved)
            width += style.ItemInnerSpacing.X + context.FontSize;
        return new Vector2(float.Max(width, context.FontSize + (style.FramePadding.X * 2)), context.FontSize + (style.FramePadding.Y * 2));
    }

    private static bool TabItem(string label, ref bool open, bool closable, GuiTabItemFlags flags, bool isButton)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (context.CurrentTabBarStack.IsEmpty || window.SkipItems)
            return false;
        var tabBar = context.CurrentTabBarStack.Last();
        if (tabBar.WantLayout)
            LayoutTabBar(context, tabBar);
        var id = window.GetID(label);
        if (closable && !open)
            return false;
        if (isButton || (flags & (GuiTabItemFlags.Leading | GuiTabItemFlags.Trailing)) != 0)
            flags |= GuiTabItemFlags.NoReorder;
        var frame = context.FrameCount;
        var index = tabBar.FindTab(id);
        var isNew = index < 0;
        if (isNew)
        {
            var size = CalcTabItemSize(context, label, closable || (flags & GuiTabItemFlags.UnsavedDocument) != 0);
            var last = tabBar.Tabs.IsEmpty ? 0 : tabBar.Tabs.Last().Offset + tabBar.Tabs.Last().Width + context.Style.ItemInnerSpacing.X;
            tabBar.Tabs.Add(new GuiTabItem { Id = id, Width = size.X, ContentWidth = size.X, Offset = last, LastFrameVisible = -1, LastFrameSelected = -1 });
            index = tabBar.Tabs.Count - 1;
        }

        tabBar.LastTabItemIdx = index;
        ref var tab = ref tabBar.Tabs[index];
        var tabAppearing = tab.LastFrameVisible + 1 < frame;
        var tabBarAppearing = tabBar.PrevFrameVisible + 1 < frame;
        (tab.LastFrameVisible, tab.Flags, tab.Label, tab.IsButton) = (frame, flags, label, isButton);
        tab.ContentWidth = CalcTabItemSize(context, label, closable || (flags & GuiTabItemFlags.UnsavedDocument) != 0).X;
        tabBar.TabsActiveCount++;
        if (!isButton)
        {
            if (isNew && (tabBar.Flags & GuiTabBarFlags.AutoSelectNewTabs) != 0 && !tabBarAppearing && tabBar.Tabs.Count > 1)
                tabBar.NextSelectedTabId = id;
            if ((flags & GuiTabItemFlags.SetSelected) != 0 && tabBar.SelectedTabId != id)
                tabBar.NextSelectedTabId = id;
            if (tabBar.SelectedTabId == 0 && tabBar.NextSelectedTabId == 0)
                tabBar.NextSelectedTabId = id;
        }

        var contentsVisible = !isButton && tabBar.VisibleTabId == id;
        if (!isButton && tabBar.VisibleTabId == 0 && tabBarAppearing && tabBar.NextSelectedTabId == id)
            contentsVisible = true;
        if (contentsVisible)
        {
            tabBar.VisibleTabWasSubmitted = true;
            tab.LastFrameSelected = frame;
        }

        var style = context.Style;
        var bar = tabBar.BarRect;
        var section = tab.Section;
        if (section == 1 && !tabAppearing && (tabBar.Flags & GuiTabBarFlags.Reorderable) == 0)
        {
            tab.Offset = tabBar.OffsetNextTab;
            tabBar.OffsetNextTab += tab.Width + style.ItemInnerSpacing.X;
        }

        var scrolled = section == 1 ? tabBar.ScrollingAnim : 0;
        var rect = new GuiRect(bar.Min.X + tab.Offset - scrolled, bar.Min.Y, bar.Min.X + tab.Offset - scrolled + tab.Width, bar.Max.Y);
        var clipped = section == 1 && (rect.Min.X < tabBar.ScrollingRectMinX || rect.Max.X > tabBar.ScrollingRectMaxX);
        var backupCursor = window.DC.CursorPos;
        var pressed = false;
        var visible = rect.Max.X > rect.Min.X && (!clipped || (rect.Max.X > tabBar.ScrollingRectMinX && rect.Min.X < tabBar.ScrollingRectMaxX));
        if (clipped)
        {
            var clip = new GuiRect(float.Max(rect.Min.X, tabBar.ScrollingRectMinX), rect.Min.Y - 1, float.Min(rect.Max.X, tabBar.ScrollingRectMaxX), rect.Max.Y);
            window.DrawList.PushClipRect(clip.Min, clip.Max, true);
        }

        window.DC.CursorPos = rect.Min;
        if (ItemAdd(rect, id) && visible)
            pressed = TabItemBehavior(context, window, tabBar, ref tab, rect, id, ref open, closable, tabAppearing, isButton);
        else
            context.LastItemStatus = GuiItemStatusFlags.None;

        if (clipped)
            window.DrawList.PopClipRect();
        window.DC.CursorPos = backupCursor;
        window.DC.CursorMaxPos.X = float.Max(window.DC.CursorMaxPos.X, float.Min(rect.Max.X, bar.Max.X));
        if (isButton)
            return pressed;
        if (contentsVisible && (flags & GuiTabItemFlags.NoPushId) == 0)
            window.IDStack.Add(id);
        return contentsVisible;
    }

    private static bool TabItemBehavior(GuiContext context, GuiWindow window, GuiTabBar tabBar, ref GuiTabItem tab, GuiRect rect, uint id, ref bool open, bool closable, bool tabAppearing, bool isButton)
    {
        var style = context.Style;
        var flags = tab.Flags;
        var hoveredRect = (context.LastItemStatus & GuiItemStatusFlags.HoveredRect) != 0;
        var unsaved = (flags & GuiTabItemFlags.UnsavedDocument) != 0;
        var closeSize = context.FontSize;
        var closeRect = new GuiRect(rect.Max.X - style.FramePadding.X - closeSize, rect.Min.Y + style.FramePadding.Y, rect.Max.X - style.FramePadding.X, rect.Min.Y + style.FramePadding.Y + closeSize);
        var minWidth = tabBar.SelectedTabId == id ? style.TabCloseButtonMinWidthSelected : style.TabCloseButtonMinWidthUnselected;
        var closeVisible = closable && minWidth >= 0 && rect.Width >= minWidth && (tabBar.SelectedTabId == id || hoveredRect || context.ActiveId == id);
        var (closeHovered, closeHeld, closePressed) = (false, false, false);
        if (closeVisible)
        {
            var backupLastItem = (context.LastItemId, context.LastItemStatus, context.LastItemRect);
            var closeId = HashString(TabCloseName, id);
            if (ItemAdd(closeRect, closeId))
                closePressed = ButtonBehavior(closeRect, closeId, out closeHovered, out closeHeld, GuiButtonFlags.NoFocusOnClick);
            (context.LastItemId, context.LastItemStatus, context.LastItemRect) = backupLastItem;
        }

        var buttonFlags = isButton ? GuiButtonFlags.NoFocusOnClick : GuiButtonFlags.PressedOnClick | GuiButtonFlags.NoFocusOnClick;
        if (context.DragDropActive && !isButton)
            buttonFlags |= GuiButtonFlags.PressedOnDragDropHold;
        var pressed = ButtonBehavior(rect, id, out var hovered, out var held, buttonFlags);
        if (pressed && !isButton)
            tabBar.NextSelectedTabId = id;
        var selected = !isButton && tabBar.SelectedTabId == id;
        if (held && !tabAppearing && (tabBar.Flags & GuiTabBarFlags.Reorderable) != 0 && (flags & GuiTabItemFlags.NoReorder) == 0 && IsMouseDragging(GuiMouseButton.Left))
        {
            var mouseX = context.IO.MousePos.X;
            if (mouseX < rect.Min.X || mouseX > rect.Max.X)
                (tabBar.ReorderRequestTabId, tabBar.ReorderRequestOffset) = (id, mouseX < rect.Min.X ? -1 : 1);
        }

        var middleClosed = hovered && closable && (flags & GuiTabItemFlags.NoCloseWithMiddleMouseButton) == 0
            && (tabBar.Flags & GuiTabBarFlags.NoCloseWithMiddleMouseButton) == 0 && IsMouseClicked(GuiMouseButton.Middle);
        if (closePressed || middleClosed)
            CloseTab(tabBar, ref tab, ref open);

        var drawList = window.DrawList;
        var focused = IsTabBarFocused(context);
        var color = held || hovered || closeHovered ? GuiCol.TabHovered : selected ? (focused ? GuiCol.TabActive : GuiCol.TabUnfocusedActive) : focused ? GuiCol.Tab : GuiCol.TabUnfocused;
        var top = new GuiRect(rect.Min.X, rect.Min.Y, rect.Max.X, rect.Max.Y - (selected ? 0 : style.TabBarBorderSize));
        drawList.AddRectFilled(top.Min, top.Max, GetColorU32(color), style.TabRounding, GuiDrawFlags.RoundCornersTop);
        if (style.TabBorderSize > 0)
            drawList.AddRect(top.Min, top.Max, GetColorU32(GuiCol.Border), style.TabRounding, GuiDrawFlags.RoundCornersTop, style.TabBorderSize);
        if (selected && (tabBar.Flags & GuiTabBarFlags.DrawSelectedOverline) != 0 && style.TabBarOverlineSize > 0)
        {
            var overline = GetColorU32(focused ? GuiCol.TabSelectedOverline : GuiCol.TabDimmedSelectedOverline);
            drawList.AddRectFilled(rect.Min, new Vector2(rect.Max.X, rect.Min.Y + style.TabBarOverlineSize), overline, style.TabRounding, GuiDrawFlags.RoundCornersTop);
        }

        var textMaxX = closable || unsaved ? closeRect.Min.X - style.ItemInnerSpacing.X : rect.Max.X - style.FramePadding.X;
        if (closeVisible && (closeHovered || hovered || held || selected))
            DrawTabCloseButton(drawList, closeRect, closeHovered, closeHeld);
        else if (unsaved)
            RenderBullet(drawList, closeRect.Center, GetColorU32(GuiCol.Text));

        var text = FindRenderedText(tab.Label);
        var textSize = CalcTextSize(text);
        var textMin = new Vector2(rect.Min.X + style.FramePadding.X, rect.Min.Y);
        RenderTextClipped(textMin, new Vector2(textMaxX, rect.Max.Y), text, textSize, new Vector2(0, Half), new GuiRect(textMin.X, rect.Min.Y, textMaxX, rect.Max.Y));
        var truncated = textMin.X + textSize.X > textMaxX;
        if (truncated && hovered && (flags & GuiTabItemFlags.NoTooltip) == 0 && (tabBar.Flags & GuiTabBarFlags.NoTooltip) == 0 && IsItemHovered(GuiHoveredFlags.ForTooltip))
            SetTooltip(text);
        return pressed;
    }

    /// <summary>
    /// Clears the open flag of a tab whose close button or middle click closed it. A tab of an unsaved document stays and is selected, so the
    /// application may ask about the changes before it stops declaring the tab or calls <see cref="SetTabItemClosed"/>.
    /// </summary>
    private static void CloseTab(GuiTabBar tabBar, ref GuiTabItem tab, ref bool open)
    {
        open = false;
        if ((tab.Flags & (GuiTabItemFlags.UnsavedDocument | GuiTabItemFlags.NoAssumedClosure)) != 0)
        {
            if (tabBar.VisibleTabId != tab.Id)
                tabBar.NextSelectedTabId = tab.Id;
            return;
        }

        tab.WantClose = true;
        if (tabBar.VisibleTabId == tab.Id)
            (tab.LastFrameVisible, tabBar.SelectedTabId, tabBar.NextSelectedTabId) = (-1, 0, 0);
    }

    /// <summary>
    /// Lays out the tabs that were declared in the last frame and the new ones, at the first tab of a frame: removes the tabs not declared and
    /// the closed ones, applies the selection and the reorder asked for, measures, shrinks what does not fit and scrolls.
    /// </summary>
    private static void LayoutTabBar(GuiContext context, GuiTabBar tabBar)
    {
        tabBar.WantLayout = false;
        var style = context.Style;
        var tabs = tabBar.Tabs;
        var kept = 0;
        for (var index = 0; index < tabs.Count; ++index)
        {
            ref var tab = ref tabs[index];
            if (tab.LastFrameVisible < tabBar.PrevFrameVisible || tab.WantClose)
            {
                if (tabBar.SelectedTabId == tab.Id)
                    tabBar.SelectedTabId = 0;
                if (tabBar.NextSelectedTabId == tab.Id)
                    tabBar.NextSelectedTabId = 0;
                continue;
            }

            tab.IndexDuringLayout = kept;
            tabs[kept++] = tab;
        }

        tabs.SetCount(kept);
        SortTabsBySection(tabs);
        if (tabBar.ReorderRequestTabId != 0)
        {
            var from = tabBar.FindTab(tabBar.ReorderRequestTabId);
            var to = from + tabBar.ReorderRequestOffset;
            if (from >= 0 && to >= 0 && to < tabs.Count && tabs[to].Section == tabs[from].Section && (tabs[to].Flags & GuiTabItemFlags.NoReorder) == 0)
            {
                (tabs[from], tabs[to]) = (tabs[to], tabs[from]);
                MarkIniSettingsDirty();
            }

            tabBar.ReorderRequestTabId = 0;
        }

        if (tabBar.NextSelectedTabId != 0)
        {
            (tabBar.SelectedTabId, tabBar.NextSelectedTabId, tabBar.ScrollToSelected) = (tabBar.NextSelectedTabId, 0, true);
        }
        else if (tabBar.SelectedTabId == 0 || tabBar.FindTab(tabBar.SelectedTabId) < 0)
        {
            var (best, bestFrame) = (0u, int.MinValue);
            foreach (ref readonly var tab in tabs.AsSpan())
            {
                if (!tab.IsButton && tab.LastFrameSelected > bestFrame)
                    (best, bestFrame) = (tab.Id, tab.LastFrameSelected);
            }

            tabBar.SelectedTabId = best;
        }

        var bar = tabBar.BarRect;
        var spacing = style.ItemInnerSpacing.X;
        var listButton = (tabBar.Flags & GuiTabBarFlags.TabListPopupButton) != 0 ? context.FontSize + (style.FramePadding.Y * 2) : 0;
        Span<float> sectionWidths = stackalloc float[TabSections];
        Span<int> sectionCounts = stackalloc int[TabSections];
        foreach (ref var tab in tabs.AsSpan())
        {
            tab.Width = tab.ContentWidth;
            sectionWidths[tab.Section] += tab.Width;
            sectionCounts[tab.Section]++;
        }

        for (var section = 0; section < TabSections; ++section)
        {
            if (sectionCounts[section] > 1)
                sectionWidths[section] += spacing * (sectionCounts[section] - 1);
        }

        var outer = (sectionCounts[0] > 0 ? sectionWidths[0] + spacing : 0) + (sectionCounts[2] > 0 ? sectionWidths[2] + spacing : 0);
        var available = float.Max(bar.Width - listButton - outer, 0);
        var overflow = sectionWidths[1] - available;
        var scrollButtons = 0f;
        if (overflow > 0 && (tabBar.Flags & GuiTabBarFlags.FittingPolicyShrink) != 0)
        {
            ShrinkTabWidths(context, tabs, overflow, style.TabMinWidthShrink);
            sectionWidths[1] = spacing * float.Max(sectionCounts[1] - 1, 0);
            foreach (ref readonly var tab in tabs.AsSpan())
                sectionWidths[1] += tab.Section == 1 ? tab.Width : 0;
            overflow = sectionWidths[1] - available;
        }

        if (overflow > 0 && (tabBar.Flags & GuiTabBarFlags.NoTabListScrollingButtons) == 0)
        {
            scrollButtons = 2 * float.Floor(context.FontSize * TabScrollButtonWidthInFonts);
            available = float.Max(available - scrollButtons, 0);
        }

        tabBar.WidthAllTabs = sectionWidths[1];
        var x = listButton;
        var normalStart = listButton + (sectionCounts[0] > 0 ? sectionWidths[0] + spacing : 0);
        var section1X = normalStart;
        var section2X = normalStart + available + scrollButtons + (sectionCounts[2] > 0 ? spacing : 0);
        tabBar.OffsetNextTab = normalStart;
        foreach (ref var tab in tabs.AsSpan())
        {
            switch (tab.Section)
            {
                case 0:
                    tab.Offset = x;
                    x += tab.Width + spacing;
                    break;
                case 1:
                    tab.Offset = section1X;
                    section1X += tab.Width + spacing;
                    break;
                default:
                    tab.Offset = section2X;
                    section2X += tab.Width + spacing;
                    break;
            }
        }

        (tabBar.ScrollingRectMinX, tabBar.ScrollingRectMaxX) = (bar.Min.X + normalStart, bar.Min.X + normalStart + available);
        UpdateTabBarScrolling(context, tabBar, available);
        tabBar.VisibleTabId = tabBar.SelectedTabId;
        tabBar.VisibleTabWasSubmitted = false;
        if (listButton > 0)
            TabListPopupButton(context, tabBar, new GuiRect(bar.Min.X, bar.Min.Y, bar.Min.X + listButton, bar.Max.Y));
        if (scrollButtons > 0)
            TabScrollButtons(context, tabBar, new GuiRect(bar.Min.X + normalStart + available, bar.Min.Y, bar.Min.X + normalStart + available + scrollButtons, bar.Max.Y));
    }

    private static void SortTabsBySection(GuiList<GuiTabItem> tabs)
    {
        var span = tabs.AsSpan();
        for (var index = 1; index < span.Length; ++index)
        {
            var current = span[index];
            var position = index - 1;
            while (position >= 0 && span[position].Section > current.Section)
            {
                span[position + 1] = span[position];
                --position;
            }

            span[position + 1] = current;
        }
    }

    /// <summary>Takes <paramref name="excess"/> pixels from the widest normal tabs first, none narrower than <paramref name="minWidth"/>.</summary>
    private static void ShrinkTabWidths(GuiContext context, GuiList<GuiTabItem> tabs, float excess, float minWidth)
    {
        var order = context.TabShrinkOrder;
        order.Clear();
        for (var index = 0; index < tabs.Count; ++index)
        {
            if (tabs[index].Section == 1)
                order.Add(index);
        }

        var span = tabs.AsSpan();
        var indices = order.AsSpan();
        for (var index = 1; index < indices.Length; ++index)
        {
            var current = indices[index];
            var position = index - 1;
            while (position >= 0 && span[indices[position]].Width < span[current].Width)
            {
                indices[position + 1] = indices[position];
                --position;
            }

            indices[position + 1] = current;
        }

        while (excess > 0 && indices.Length > 0)
        {
            var widest = span[indices[0]].Width;
            if (widest <= minWidth)
                break;
            var count = 1;
            while (count < indices.Length && span[indices[count]].Width >= widest)
                ++count;
            var next = count < indices.Length ? float.Max(span[indices[count]].Width, minWidth) : minWidth;
            var take = float.Min((widest - next) * count, excess);
            var each = take / count;
            for (var index = 0; index < count; ++index)
                span[indices[index]].Width = widest - each;
            excess -= take;
        }

        foreach (ref var tab in span)
            tab.Width = float.Floor(tab.Width);
    }

    private static void UpdateTabBarScrolling(GuiContext context, GuiTabBar tabBar, float available)
    {
        var maxScroll = float.Max(tabBar.WidthAllTabs - available, 0);
        if (tabBar.ScrollToSelected && tabBar.FindTab(tabBar.SelectedTabId) is var selected and >= 0 && tabBar.Tabs[selected].Section == 1)
        {
            ref readonly var tab = ref tabBar.Tabs[selected];
            var start = tab.Offset - (tabBar.ScrollingRectMinX - tabBar.BarRect.Min.X);
            var end = start + tab.Width;
            if (start < tabBar.ScrollingTarget)
                tabBar.ScrollingTarget = start;
            else if (end > tabBar.ScrollingTarget + available)
                tabBar.ScrollingTarget = end - available;
        }

        tabBar.ScrollToSelected = false;
        tabBar.ScrollingTarget = float.Clamp(tabBar.ScrollingTarget, 0, maxScroll);
        var step = context.FontSize * TabScrollSpeedInFonts * context.IO.DeltaTime;
        var delta = tabBar.ScrollingTarget - tabBar.ScrollingAnim;
        tabBar.ScrollingAnim = float.Abs(delta) <= step ? tabBar.ScrollingTarget : tabBar.ScrollingAnim + float.CopySign(step, delta);
    }

    private static void TabScrollButtons(GuiContext context, GuiTabBar tabBar, GuiRect rect)
    {
        var window = context.CurrentWindow!;
        var backup = window.DC.CursorPos;
        var half = rect.Width * Half;
        var left = new GuiRect(rect.Min, new Vector2(rect.Min.X + half, rect.Max.Y));
        var right = new GuiRect(new Vector2(rect.Min.X + half, rect.Min.Y), rect.Max);
        window.DrawList.AddRectFilled(rect.Min, rect.Max, GetColorU32(GuiCol.WindowBg));
        if (ScrollArrow(context, left, window.GetID(TabScrollLeftName), GuiDir.Left))
            tabBar.ScrollingTarget = PreviousTabStart(tabBar);
        if (ScrollArrow(context, right, window.GetID(TabScrollRightName), GuiDir.Right))
            tabBar.ScrollingTarget = NextTabStart(tabBar);
        window.DC.CursorPos = backup;
    }

    private static bool ScrollArrow(GuiContext context, GuiRect rect, uint id, GuiDir direction)
    {
        if (!ItemAdd(rect, id))
            return false;
        var pressed = ButtonBehavior(rect, id, out var hovered, out var held, GuiButtonFlags.Repeat);
        var drawList = context.CurrentWindow!.DrawList;
        if (hovered || held)
            drawList.AddRectFilled(rect.Min, rect.Max, GetColorU32(held ? GuiCol.ButtonActive : GuiCol.ButtonHovered), context.Style.FrameRounding);
        var arrow = new Vector2(rect.Min.X + ((rect.Width - context.FontSize) * Half), rect.Min.Y + ((rect.Height - context.FontSize) * Half));
        RenderArrow(drawList, arrow, GetColorU32(GuiCol.Text), direction);
        return pressed;
    }

    private static float PreviousTabStart(GuiTabBar tabBar)
    {
        var origin = tabBar.ScrollingRectMinX - tabBar.BarRect.Min.X;
        var target = 0f;
        foreach (ref readonly var tab in tabBar.Tabs.AsSpan())
        {
            var start = tab.Offset - origin;
            if (tab.Section == 1 && start < tabBar.ScrollingTarget - 1)
                target = float.Max(target, start);
        }

        return target;
    }

    private static float NextTabStart(GuiTabBar tabBar)
    {
        var origin = tabBar.ScrollingRectMinX - tabBar.BarRect.Min.X;
        var target = tabBar.ScrollingTarget;
        foreach (ref readonly var tab in tabBar.Tabs.AsSpan())
        {
            var start = tab.Offset - origin;
            if (tab.Section == 1 && start > tabBar.ScrollingTarget + 1)
                return start;
        }

        return target;
    }

    private static void TabListPopupButton(GuiContext context, GuiTabBar tabBar, GuiRect rect)
    {
        var window = context.CurrentWindow!;
        var backup = window.DC.CursorPos;
        var id = window.GetID(TabListButtonName);
        if (ScrollArrow(context, rect, id, GuiDir.Down))
            OpenPopup(TabListPopupName);
        if (BeginPopup(TabListPopupName))
        {
            foreach (ref readonly var tab in tabBar.Tabs.AsSpan())
            {
                if (tab.IsButton)
                    continue;
                if (Selectable(tab.Label, tab.Id == tabBar.SelectedTabId))
                    tabBar.NextSelectedTabId = tab.Id;
            }

            EndPopup();
        }

        window.DC.CursorPos = backup;
    }
}
