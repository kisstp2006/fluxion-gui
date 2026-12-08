// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>The position of the next item relative to the top left corner of the window, including the scrolling.</summary>
    public static Vector2 GetCursorPos()
    {
        var window = CurrentWindow;
        return window.DC.CursorPos - window.Pos + window.Scroll;
    }

    /// <summary>The x of <see cref="GetCursorPos"/>.</summary>
    public static float GetCursorPosX() => GetCursorPos().X;

    /// <summary>The y of <see cref="GetCursorPos"/>.</summary>
    public static float GetCursorPosY() => GetCursorPos().Y;

    /// <summary>Moves the next item to a position relative to the top left corner of the window.</summary>
    public static void SetCursorPos(Vector2 localPos)
    {
        var window = CurrentWindow;
        window.DC.CursorPos = window.Pos - window.Scroll + localPos;
        window.DC.CursorMaxPos = Vector2.Max(window.DC.CursorMaxPos, window.DC.CursorPos);
        window.DC.IsSameLine = false;
    }

    /// <summary>Sets the x of <see cref="GetCursorPos"/>.</summary>
    public static void SetCursorPosX(float positionX) => SetCursorPos(new Vector2(positionX, GetCursorPosY()));

    /// <summary>Sets the y of <see cref="GetCursorPos"/>.</summary>
    public static void SetCursorPosY(float positionY) => SetCursorPos(new Vector2(GetCursorPosX(), positionY));

    /// <summary>The position where the first item of the window was placed, relative to the window.</summary>
    public static Vector2 GetCursorStartPos()
    {
        var window = CurrentWindow;
        return window.DC.CursorStartPos - window.Pos;
    }

    /// <summary>The position of the next item on the display.</summary>
    public static Vector2 GetCursorScreenPos() => CurrentWindow.DC.CursorPos;

    /// <summary>Moves the next item to a position on the display.</summary>
    public static void SetCursorScreenPos(Vector2 position)
    {
        var window = CurrentWindow;
        window.DC.CursorPos = position;
        window.DC.CursorMaxPos = Vector2.Max(window.DC.CursorMaxPos, position);
        window.DC.IsSameLine = false;
    }

    /// <summary>The space from the next item to the right and bottom edge of the visible content region.</summary>
    public static Vector2 GetContentRegionAvail()
    {
        var window = CurrentWindow;
        return GetContentRegionMaxAbsolute(window) - window.DC.CursorPos;
    }

    /// <summary>The bottom right corner of the content region relative to the window.</summary>
    public static Vector2 GetContentRegionMax()
    {
        var window = CurrentWindow;
        return GetContentRegionMaxAbsolute(window) - window.Pos;
    }

    /// <summary>The top left corner of the content region of the window relative to the window.</summary>
    public static Vector2 GetWindowContentRegionMin()
    {
        var window = CurrentWindow;
        return window.WorkRect.Min - window.Pos;
    }

    /// <summary>The bottom right corner of the content region of the window relative to the window.</summary>
    public static Vector2 GetWindowContentRegionMax()
    {
        var window = CurrentWindow;
        return window.WorkRect.Max - window.Pos;
    }

    /// <summary>The height of a line of text.</summary>
    public static float GetTextLineHeight() => Context.FontSize;

    /// <summary>The height of a line of text with the item spacing.</summary>
    public static float GetTextLineHeightWithSpacing() => Context.FontSize + Context.Style.ItemSpacing.Y;

    /// <summary>The height of a framed widget.</summary>
    public static float GetFrameHeight() => Context.FontSize + (Context.Style.FramePadding.Y * 2);

    /// <summary>The height of a framed widget with the item spacing.</summary>
    public static float GetFrameHeightWithSpacing() => GetFrameHeight() + Context.Style.ItemSpacing.Y;

    /// <summary>The size of the current font.</summary>
    public static float GetFontSize() => Context.FontSize;

    /// <summary>The current font.</summary>
    public static GuiFont GetFont() => Context.Font!;

    /// <summary>The texture coordinate of the white pixel of the font atlas.</summary>
    public static Vector2 GetFontTexUvWhitePixel() => Context.DrawListSharedData.TexUvWhitePixel;

    /// <summary>Moves the base line of text that follows down to the text of framed widgets on the same line.</summary>
    public static void AlignTextToFramePadding()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return;
        window.DC.CurrLineSize.Y = float.Max(window.DC.CurrLineSize.Y, context.FontSize + (context.Style.FramePadding.Y * 2));
        window.DC.CurrLineTextBaseOffset = float.Max(window.DC.CurrLineTextBaseOffset, context.Style.FramePadding.Y);
    }

    /// <summary>Sets the width of the following widgets: above 0 in pixels, below 0 relative to the right edge, 0 the default.</summary>
    public static void PushItemWidth(float itemWidth)
    {
        var window = CurrentWindow;
        window.DC.ItemWidthStack.Add(window.DC.ItemWidth);
        window.DC.ItemWidth = itemWidth == 0 ? window.ItemWidthDefault : itemWidth;
    }

    /// <summary>Restores the width before the last <see cref="PushItemWidth"/>.</summary>
    public static void PopItemWidth()
    {
        var dc = CurrentWindow.DC;
        if (dc.ItemWidthStack.IsEmpty)
            return;
        dc.ItemWidth = dc.ItemWidthStack.Last();
        dc.ItemWidthStack.RemoveLast();
    }

    /// <summary>Sets the width of the next widget like <see cref="PushItemWidth"/>.</summary>
    public static void SetNextItemWidth(float itemWidth)
    {
        var context = Context;
        context.NextItemData.HasWidth = true;
        context.NextItemData.Width = itemWidth;
    }

    /// <summary>The width of the next widget.</summary>
    public static float CalcItemWidth()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        var width = context.NextItemData.HasWidth ? context.NextItemData.Width : window.DC.ItemWidth;
        if (width < 0)
            width = float.Max(1, GetContentRegionMaxAbsolute(window).X - window.DC.CursorPos.X + width);
        return float.Floor(width);
    }

    /// <summary>Wraps the text that follows at a position relative to the window; 0 wraps at the right edge, below 0 does not wrap.</summary>
    public static void PushTextWrapPos(float wrapLocalPosX = 0)
    {
        var dc = CurrentWindow.DC;
        dc.TextWrapPosStack.Add(dc.TextWrapPos);
        dc.TextWrapPos = wrapLocalPosX;
    }

    /// <summary>Restores the wrap position before the last <see cref="PushTextWrapPos"/>.</summary>
    public static void PopTextWrapPos()
    {
        var dc = CurrentWindow.DC;
        if (dc.TextWrapPosStack.IsEmpty)
            return;
        dc.TextWrapPos = dc.TextWrapPosStack.Last();
        dc.TextWrapPosStack.RemoveLast();
    }

    internal static Vector2 GetContentRegionMaxAbsolute(GuiWindow window)
    {
        var max = window.WorkRect.Max;
        if (Context.CurrentTable is { } table && table.Window == window)
            max.X = table.CellMaxX;
        return max;
    }

    internal static float CalcWrapWidthForPos(Vector2 position, float wrapPosX)
    {
        var window = CurrentWindow;
        if (wrapPosX < 0)
            return 0;
        var max = wrapPosX == 0 ? GetContentRegionMaxAbsolute(window).X : window.Pos.X + wrapPosX - window.Scroll.X;
        return float.Max(max - position.X, 1);
    }

    internal static Vector2 CalcItemSize(Vector2 size, float defaultWidth, float defaultHeight)
    {
        var window = CurrentWindow;
        var region = GetContentRegionMaxAbsolute(window) - window.DC.CursorPos;
        if (size.X == 0)
            size.X = defaultWidth;
        else if (size.X < 0)
            size.X = float.Max(MinChildSize, region.X + size.X);
        if (size.Y == 0)
            size.Y = defaultHeight;
        else if (size.Y < 0)
            size.Y = float.Max(MinChildSize, region.Y + size.Y);
        return size;
    }
}
