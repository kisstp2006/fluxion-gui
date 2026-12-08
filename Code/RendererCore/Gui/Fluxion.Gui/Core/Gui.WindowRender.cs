// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float GripSizeInFonts = 1.35f;
    private const float GripRoundingExtraInFonts = 0.2f;
    private const float ScrollbarGrabInset = 3;
    private const int QuarterArcSamples = GuiDrawListSharedData.ArcFastSampleCount / 4;

    private static void RenderWindow(GuiContext context, GuiWindow window, ref bool open)
    {
        var style = context.Style;
        var drawList = window.DrawList;
        drawList.ResetForNewFrame();
        drawList.PushTextureId(context.FontAtlas.TextureId);
        window.ClipRect = window.OuterRectClipped;
        drawList.PushClipRect(window.OuterRectClipped.Min, window.OuterRectClipped.Max);
        if ((window.Flags & GuiWindowFlags.Modal) != 0 && GetTopMostModal(context) == window)
            context.ModalDimDrawList.AddRectFilled(Vector2.Zero, context.IO.DisplaySize, GetColorU32(GuiCol.ModalWindowDimBg));
        var rounding = window.WindowRounding;
        var titleColor = IsWindowTitleActive(context, window) ? GuiCol.TitleBgActive : GuiCol.TitleBg;
        if (window.Collapsed)
        {
            drawList.AddRectFilled(window.TitleBarRect.Min, window.TitleBarRect.Max, GetColorU32(GuiCol.TitleBgCollapsed), rounding);
        }
        else
        {
            if ((window.Flags & GuiWindowFlags.NoBackground) == 0)
            {
                var background = (window.Flags & GuiWindowFlags.ChildWindow) != 0 ? GuiCol.ChildBg : (window.Flags & (GuiWindowFlags.Popup | GuiWindowFlags.Tooltip)) != 0 ? GuiCol.PopupBg : GuiCol.WindowBg;
                var color = window.BgAlpha >= 0 ? GuiColor.WithAlpha(GetColorU32(background), (byte)(window.BgAlpha * byte.MaxValue)) : GetColorU32(background);
                var corners = window.TitleBarHeight > 0 ? GuiDrawFlags.RoundCornersBottom : GuiDrawFlags.RoundCornersAll;
                drawList.AddRectFilled(window.Pos + new Vector2(0, window.TitleBarHeight), window.Pos + window.Size, color, rounding, corners);
            }

            if (window.TitleBarHeight > 0)
                drawList.AddRectFilled(window.TitleBarRect.Min, window.TitleBarRect.Max, GetColorU32(titleColor), rounding, GuiDrawFlags.RoundCornersTop);
            if (window.MenuBarHeight > 0)
            {
                var menuBar = window.MenuBarRect;
                drawList.AddRectFilled(menuBar.Min, menuBar.Max, GetColorU32(GuiCol.MenuBarBg), window.TitleBarHeight > 0 ? 0 : rounding, GuiDrawFlags.RoundCornersTop);
                if (style.FrameBorderSize > 0 || window.WindowBorderSize > 0)
                    drawList.AddLine(new Vector2(menuBar.Min.X, menuBar.Max.Y - 1), new Vector2(menuBar.Max.X, menuBar.Max.Y - 1), GetColorU32(GuiCol.Border));
            }

            if (window.ScrollbarX)
                Scrollbar(context, window, false);
            if (window.ScrollbarY)
                Scrollbar(context, window, true);
            if ((window.Flags & (GuiWindowFlags.NoResize | GuiWindowFlags.AlwaysAutoResize | GuiWindowFlags.ChildWindow)) == 0)
            {
                var corner = window.Pos + window.Size;
                var grip = GetResizeGripSize(context, window);
                drawList.PathLineTo(corner - new Vector2(window.WindowBorderSize, grip));
                drawList.PathArcToFast(corner - new Vector2(rounding + window.WindowBorderSize), rounding, 0, QuarterArcSamples);
                drawList.PathLineTo(corner - new Vector2(grip, window.WindowBorderSize));
                drawList.PathFillConvex(GetColorU32(window.ResizeGripColor));
            }
        }

        if (window.WindowBorderSize > 0 && (window.Flags & GuiWindowFlags.NoBackground) == 0)
            drawList.AddRect(window.Pos, window.Pos + window.Size, GetColorU32(GuiCol.Border), rounding, GuiDrawFlags.None, window.WindowBorderSize);
        if (window.TitleBarHeight > 0)
        {
            window.DC.NavLayerCurrent = GuiNavLayer.Menu;
            PushItemFlag(GuiItemFlags.NoNavDefaultFocus, true);
            RenderTitleBarContents(context, window, ref open);
            PopItemFlag();
            window.DC.NavLayerCurrent = GuiNavLayer.Main;
        }
        drawList.PopClipRect();
        window.ClipRect = window.InnerClipRect;
        drawList.PushClipRect(window.InnerClipRect.Min, window.InnerClipRect.Max);
    }

    private static bool IsWindowTitleActive(GuiContext context, GuiWindow window) =>
        context.NavWindow is { } focused && (focused.RootWindow == window || (focused.RootWindow.Flags & GuiWindowFlags.Popup) != 0 && focused.RootWindow.ParentWindowInBeginStack?.RootWindow == window);

    private static void RenderTitleBarContents(GuiContext context, GuiWindow window, ref bool open)
    {
        var style = context.Style;
        var title = window.TitleBarRect;
        var padding = style.FramePadding;
        var button = context.FontSize;
        var textMin = title.Min.X + padding.X;
        var textMax = title.Max.X - padding.X;
        if ((window.Flags & GuiWindowFlags.NoCollapse) == 0)
        {
            if (CollapseButton(window.CollapseId, new Vector2(title.Min.X + padding.X, title.Min.Y + padding.Y), window.Collapsed))
                window.WantCollapseToggle = true;
            textMin += button + style.ItemInnerSpacing.X;
        }

        if (window.HasCloseButton)
        {
            if (CloseButton(window.CloseId, new Vector2(title.Max.X - padding.X - button, title.Min.Y + padding.Y)))
                open = false;
            textMax -= button + style.ItemInnerSpacing.X;
        }

        var text = FindRenderedText(window.Name);
        RenderTextClipped(new Vector2(textMin, title.Min.Y), new Vector2(textMax, title.Max.Y), text, CalcTextSize(text), style.WindowTitleAlign);
    }

    private static float GetResizeGripSize(GuiContext context, GuiWindow window) =>
        float.Floor(float.Max(context.FontSize * GripSizeInFonts, window.WindowRounding + 1 + (context.FontSize * GripRoundingExtraInFonts)));

    private static void UpdateManualResize(GuiContext context, GuiWindow window)
    {
        var grip = GetResizeGripSize(context, window);
        var corner = window.Pos + window.SizeFull;
        var rect = new GuiRect(corner - new Vector2(grip), corner);
        window.ClipRect = new GuiRect(window.Pos, corner);
        ButtonBehavior(rect, window.ResizeId, out var hovered, out var held, GuiButtonFlags.None);
        KeepAliveID(window.ResizeId);
        if (hovered || held)
            context.MouseCursor = GuiMouseCursor.ResizeNWSE;
        if (hovered && context.MouseDoubleClicked[0])
        {
            window.AutoFitFramesX = 2;
            window.AutoFitFramesY = 2;
            ClearActiveID();
            held = false;
        }

        if (held)
        {
            if (context.ActiveIdJustActivated)
                context.ActiveIdClickOffset = context.IO.MousePos - corner;
            var target = context.IO.MousePos - context.ActiveIdClickOffset - window.Pos;
            var size = Vector2.Max(target, context.Style.WindowMinSize);
            window.SizeFull = new Vector2(float.Floor(size.X), float.Floor(size.Y));
            window.AutoFitFramesX = 0;
            window.AutoFitFramesY = 0;
            MarkIniSettingsDirty(window);
        }

        window.ResizeGripColor = held ? GuiCol.ResizeGripActive : hovered ? GuiCol.ResizeGripHovered : GuiCol.ResizeGrip;
    }

    private static void Scrollbar(GuiContext context, GuiWindow window, bool vertical)
    {
        var border = window.WindowBorderSize;
        var inner = window.InnerRect;
        var outer = new GuiRect(window.Pos, window.Pos + window.Size);
        var rect = vertical
            ? new GuiRect(inner.Max.X, inner.Min.Y, outer.Max.X - border, inner.Max.Y)
            : new GuiRect(outer.Min.X + border, inner.Max.Y, inner.Max.X, outer.Max.Y - border);
        var visible = vertical ? inner.Height : inner.Width;
        var content = vertical ? window.ContentSize.Y + (window.WindowPadding.Y * 2) : window.ContentSize.X + (window.WindowPadding.X * 2);
        var scroll = vertical ? window.Scroll.Y : window.Scroll.X;
        ScrollbarEx(context, rect, vertical ? window.ScrollYId : window.ScrollXId, vertical, ref scroll, visible, content);
        if (vertical)
            window.Scroll.Y = scroll;
        else
            window.Scroll.X = scroll;
    }

    private static void ScrollbarEx(GuiContext context, GuiRect frame, uint id, bool vertical, ref float scroll, float visible, float content)
    {
        var style = context.Style;
        var drawList = CurrentWindow.DrawList;
        drawList.AddRectFilled(frame.Min, frame.Max, GetColorU32(GuiCol.ScrollbarBg));
        var rect = frame;
        rect.Expand(new Vector2(-float.Clamp(float.Floor((frame.Width - 2) * Half), 0, ScrollbarGrabInset), -float.Clamp(float.Floor((frame.Height - 2) * Half), 0, ScrollbarGrabInset)));
        var length = vertical ? rect.Height : rect.Width;
        if (length <= 0)
            return;
        var total = float.Max(float.Max(content, visible), 1);
        var grab = float.Min(float.Max(length * (visible / total), style.GrabMinSize), length);
        var grabNorm = grab / length;
        ButtonBehavior(frame, id, out var hovered, out var held, GuiButtonFlags.NoFocusOnClick);
        KeepAliveID(id);
        var scrollMax = float.Max(1, content - visible);
        var ratio = float.Clamp(scroll / scrollMax, 0, 1);
        var grabPos = ratio * (1 - grabNorm);
        if (held && grabNorm < 1)
        {
            var mouse = vertical ? context.IO.MousePos.Y - rect.Min.Y : context.IO.MousePos.X - rect.Min.X;
            var clicked = float.Clamp(mouse / length, 0, 1);
            if (context.ActiveIdJustActivated)
                context.ScrollbarClickDeltaToGrabCenter = clicked >= grabPos && clicked < grabPos + grabNorm ? clicked - grabPos - (grabNorm * Half) : 0;
            var normalized = float.Clamp((clicked - context.ScrollbarClickDeltaToGrabCenter - (grabNorm * Half)) / (1 - grabNorm), 0, 1);
            scroll = float.Round(normalized * scrollMax);
            grabPos = normalized * (1 - grabNorm);
        }

        var color = GetColorU32(held ? GuiCol.ScrollbarGrabActive : hovered ? GuiCol.ScrollbarGrabHovered : GuiCol.ScrollbarGrab);
        var min = vertical ? new Vector2(rect.Min.X, rect.Min.Y + (grabPos * length)) : new Vector2(rect.Min.X + (grabPos * length), rect.Min.Y);
        var max = vertical ? new Vector2(rect.Max.X, min.Y + grab) : new Vector2(min.X + grab, rect.Max.Y);
        drawList.AddRectFilled(min, max, color, style.ScrollbarRounding);
    }
}
