// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float MinTabWidthInFonts = 2;
    private const float UndockDistanceInFonts = 1;

    private static void DockTabBar(GuiContext context, GuiDockNode node)
    {
        var style = context.Style;
        var frame = context.FrameCount;
        var window = context.CurrentWindow!;
        var bar = new GuiRect(node.Pos, new Vector2(node.Pos.X + node.Size.X, node.Pos.Y + node.TabBarHeight));
        window.DrawList.AddRectFilled(bar.Min, bar.Max, GetColorU32(node.IsFocused ? GuiCol.TitleBgActive : GuiCol.TitleBg));
        var spacing = style.ItemInnerSpacing.X;
        var count = 0;
        var total = 0.0f;
        foreach (var docked in node.Windows)
        {
            if (!node.IsVisibleTab(docked, frame))
                continue;
            total += CalcTabWidth(context, docked);
            ++count;
        }

        var space = bar.Width - (style.FramePadding.X * 2) - (spacing * (count - 1));
        var scale = total > space && total > 0 ? float.Max(0, space) / total : 1;
        var tabX = bar.Min.X + style.FramePadding.X;
        var move = 0;
        var moveIndex = -1;
        for (var index = 0; index < node.Windows.Count; ++index)
        {
            var docked = node.Windows[index];
            if (!node.IsVisibleTab(docked, frame))
                continue;
            var width = float.Max(context.FontSize * MinTabWidthInFonts, float.Floor(CalcTabWidth(context, docked) * scale));
            var tab = new GuiRect(tabX, bar.Min.Y + 1, tabX + width, bar.Max.Y);
            var step = DockTab(context, node, docked, tab, bar);
            if (step != 0)
                (move, moveIndex) = (step, index);
            tabX += width + spacing;
        }

        if (moveIndex >= 0)
            MoveDockTab(node, moveIndex, move, frame);
    }

    private static float CalcTabWidth(GuiContext context, GuiWindow window)
    {
        var style = context.Style;
        var text = CalcTextSize(FindRenderedText(window.Name)).X + (style.FramePadding.X * 2);
        return window.HasCloseButton ? text + context.FontSize + style.ItemInnerSpacing.X : text;
    }

    private static int DockTab(GuiContext context, GuiDockNode node, GuiWindow docked, GuiRect tab, GuiRect bar)
    {
        var style = context.Style;
        var drawList = context.CurrentWindow!.DrawList;
        var selected = node.SelectedTabId == docked.ID;
        var closeRect = new GuiRect(new Vector2(tab.Max.X - style.FramePadding.X - context.FontSize, tab.Min.Y + style.FramePadding.Y - 1), new Vector2(tab.Max.X - style.FramePadding.X, tab.Min.Y + style.FramePadding.Y - 1 + context.FontSize));
        var closeHovered = false;
        var closeHeld = false;
        if (docked.HasCloseButton && ItemAdd(closeRect, docked.CloseId) && ButtonBehavior(closeRect, docked.CloseId, out closeHovered, out closeHeld, GuiButtonFlags.NoFocusOnClick))
            docked.DockTabWantClose = true;
        if (!ItemAdd(tab, docked.TabId))
            return 0;
        var pressed = ButtonBehavior(tab, docked.TabId, out var hovered, out var held, GuiButtonFlags.PressedOnClick | GuiButtonFlags.NoFocusOnClick);
        if (pressed)
        {
            node.SelectedTabId = docked.ID;
            selected = true;
            FocusDockedWindow(context, docked);
            context.ActiveIdClickOffset = context.IO.MousePos - tab.Min;
        }

        var step = 0;
        if (held && IsMouseDragging(GuiMouseButton.Left))
        {
            var mouse = context.IO.MousePos;
            var distance = context.FontSize * UndockDistanceInFonts;
            var outside = mouse.Y < bar.Min.Y - distance || mouse.Y > bar.Max.Y + distance;
            if (outside && (node.Root.Flags & GuiDockNodeFlags.NoUndocking) == 0)
                RequestUndock(context, docked, context.ActiveIdClickOffset);
            else
                step = mouse.X < tab.Min.X ? -1 : mouse.X >= tab.Max.X ? 1 : 0;
        }

        var color = selected ? (node.IsFocused ? GuiCol.TabActive : GuiCol.TabUnfocusedActive) : hovered || held ? GuiCol.TabHovered : node.IsFocused ? GuiCol.Tab : GuiCol.TabUnfocused;
        drawList.AddRectFilled(tab.Min, tab.Max, GetColorU32(color), style.FrameRounding, GuiDrawFlags.RoundCornersTop);
        var text = FindRenderedText(docked.Name);
        var textMax = new Vector2(docked.HasCloseButton ? closeRect.Min.X - style.ItemInnerSpacing.X : tab.Max.X - style.FramePadding.X, tab.Max.Y);
        RenderTextClipped(new Vector2(tab.Min.X + style.FramePadding.X, tab.Min.Y), textMax, text, CalcTextSize(text), new Vector2(0, Half));
        if (docked.HasCloseButton && (selected || hovered || closeHovered))
            DrawTabCloseButton(drawList, closeRect, closeHovered, closeHeld);
        return step;
    }

    private static void DrawTabCloseButton(GuiDrawList drawList, GuiRect rect, bool hovered, bool held)
    {
        var center = rect.Center;
        if (hovered)
            drawList.AddCircleFilled(center, float.Max(2, rect.Width * Half), GetColorU32(held ? GuiCol.ButtonActive : GuiCol.ButtonHovered));
        var extent = (rect.Width * Half * CrossFraction) - Half;
        var color = GetColorU32(GuiCol.Text);
        center -= new Vector2(Half);
        drawList.AddLine(center + new Vector2(extent), center - new Vector2(extent), color);
        drawList.AddLine(center + new Vector2(extent, -extent), center + new Vector2(-extent, extent), color);
    }

    private static void MoveDockTab(GuiDockNode node, int index, int step, int frame)
    {
        var target = index + step;
        while (target >= 0 && target < node.Windows.Count && !node.IsVisibleTab(node.Windows[target], frame))
            target += step;
        if (target < 0 || target >= node.Windows.Count)
            return;
        (node.Windows[index], node.Windows[target]) = (node.Windows[target], node.Windows[index]);
        MarkIniSettingsDirty();
    }

    internal static void FocusDockedWindow(GuiContext context, GuiWindow window)
    {
        context.NavWindow = window;
        if (window.DockNode is { } node)
            node.SelectedTabId = window.ID;
        var root = window.RootWindowDockTree;
        if ((root.Flags & GuiWindowFlags.NoBringToFrontOnFocus) == 0)
            BringWindowToDisplayFront(context, root);
    }

    private static void RequestUndock(GuiContext context, GuiWindow window, Vector2 clickOffset)
    {
        context.DockUndockWindow = window;
        context.DockUndockOffset = clickOffset;
    }

    private static void ProcessUndockRequest(GuiContext context)
    {
        if (context.DockUndockWindow is not { } window)
            return;
        context.DockUndockWindow = null;
        if (window.DockNode is null || !context.IO.MouseDown[0])
            return;
        UndockWindow(context, window);
        var mouse = context.IO.MousePos;
        window.Pos = new Vector2(float.Floor(mouse.X - context.DockUndockOffset.X), float.Floor(mouse.Y - context.DockUndockOffset.Y));
        FocusWindow(window);
        context.MovingWindow = window;
        SetActiveID(window.MoveId, window);
        context.ActiveIdClickOffset = mouse - window.Pos;
    }
}
