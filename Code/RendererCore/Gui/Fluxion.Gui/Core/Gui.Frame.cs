// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const string FallbackWindowName = "Debug##Default";
    private const float FallbackWindowSize = 400;

    /// <summary>Starts a frame: reads the input of <see cref="GetIO"/>, finds the hovered window and moves the dragged one. Call it before declaring the UI.</summary>
    public static void NewFrame()
    {
        var context = Context;
        if (context.WithinFrameScope)
            EndFrame();
        var io = context.IO;
        context.FrameCount++;
        context.Time += io.DeltaTime;
        context.WithinFrameScope = true;
        UpdateFramerate(context);
        if (io.ConfigDpiScaleFromDisplay && io.DisplayContentScale > 0 && io.DisplayContentScale != context.Style.FontScaleDpi)
            SetDpiScale(context, io.DisplayContentScale);
        context.FontAtlas.RasterizerDensity = context.Style.FontScaleDpi;
        if (!context.FontAtlas.IsBuilt || context.FontAtlas.HasRequestedGlyphs)
            context.FontAtlas.Build();
        SetupFontAndDrawData(context);
        context.DrawData.Clear();
        UpdateInputs(context);
        UpdateKeyRoutingTable(context);
        if (context.ActiveId != 0 && context.ActiveIdIsAlive != context.ActiveId && context.ActiveIdPreviousFrame == context.ActiveId)
            ClearActiveID();
        context.ActiveIdPreviousFrame = context.ActiveId;
        context.ActiveIdPreviousFrameIsAlive = context.ActiveIdIsAlive != 0;
        context.ActiveIdIsAlive = 0;
        NewFrameDragDrop(context);
        context.PlatformImeData = context.PlatformImeData with { WantVisible = false };
        context.ActiveIdPreviousFrameHasBeenEdited = context.ActiveIdHasBeenEditedBefore;
        context.ActiveIdHasBeenEditedThisFrame = false;
        context.ActiveIdJustActivated = false;
        context.HoveredIdTimerPreviousFrame = context.HoveredId != 0 && context.HoveredId == context.HoveredIdPreviousFrame ? context.HoveredIdTimer : 0;
        context.HoveredIdTimer = context.HoveredId != 0 && context.HoveredId == context.HoveredIdPreviousFrame ? context.HoveredIdTimer + io.DeltaTime : 0;
        context.HoveredIdPreviousFrame = context.HoveredId;
        UpdateIdStackToolQueries(context);
        context.HoveredId = 0;
        context.HoveredIdAllowOverlap = false;
        UpdateHoverDelay(context);
        context.MouseCursor = GuiMouseCursor.Arrow;
        UpdateSettings(context);
        ProcessUndockRequest(context);
        UpdateMovingWindow(context);
        NavUpdate(context);
        UpdateHoveredWindowAndCaptureFlags(context);
        UpdateMouseWheel(context);
        foreach (var window in context.Windows)
        {
            window.WasActive = window.Active;
            window.Active = false;
            window.BeginCount = 0;
            window.WriteAccessed = false;
            window.DockedWindows.Clear();
        }

        context.CurrentWindowStack.Clear();
        context.FocusScopeStack.Clear();
        context.CurrentMultiSelect = null;
        context.MultiSelectTempDataStacked = 0;
        context.BeginPopupStack.Clear();
        context.ItemFlagsStack.Clear();
        context.ItemFlagsCurrent = GuiItemFlags.None;
        context.BeginOrder = 0;
        context.BackgroundDrawList.ResetForNewFrame();
        context.BackgroundDrawList.PushTextureId(context.FontAtlas.TextureId);
        context.ForegroundDrawList.ResetForNewFrame();
        context.ForegroundDrawList.PushTextureId(context.FontAtlas.TextureId);
        context.ModalDimDrawList.ResetForNewFrame();
        context.NavWindowingDimDrawList.ResetForNewFrame();
        UpdateDockingDrag(context);
        context.NextWindowData.Clear();
        context.NextItemData.Clear();
        context.TreeNodeStack.Clear();
        SetNextWindowSize(new Vector2(FallbackWindowSize), GuiCond.FirstUseEver);
        Begin(FallbackWindowName);
        context.CurrentWindow!.IsFallbackWindow = true;
        context.FallbackWindow = context.CurrentWindow;
    }

    /// <summary>Ends the frame without rendering: focuses clicked windows, closes popups that were clicked outside and starts window moves. <see cref="Render"/> calls it.</summary>
    public static void EndFrame()
    {
        var context = Context;
        if (!context.WithinFrameScope)
            return;
        while (context.CurrentWindowStack.Count > 1)
        {
            context.IO.Warn($"The UI window '{context.CurrentWindow!.Name}' was not ended; Gui.End() is missing.");
            EndCore(context);
        }

        EndFrameDragDrop(context);
        if (context.PlatformImeData != context.PlatformImeDataPrevious)
        {
            context.PlatformImeDataPrevious = context.PlatformImeData;
            context.IO.SetPlatformImeDataFn?.Invoke(context.PlatformImeData);
        }

        NavUpdateWindowingOverlay(context);
        if (context.FallbackWindow is { } fallback)
        {
            if (!fallback.WriteAccessed)
                fallback.Active = false;
            EndCore(context);
        }

        while (!context.ColorStack.IsEmpty)
            PopStyleColor();
        while (!context.StyleVarStack.IsEmpty)
            PopStyleVar();
        UpdateFocusAndPopupsOnClick(context);
        NavEndFrame(context);
        context.IO.InputQueueCharacters.Clear();
        context.IO.MouseWheel = 0;
        context.IO.MouseWheelH = 0;
        context.WithinFrameScope = false;
        context.FrameCountEnded = context.FrameCount;
    }

    /// <summary>Ends the frame and fills <see cref="GetDrawData"/> with the draw lists of all visible windows, back to front.</summary>
    public static void Render()
    {
        var context = Context;
        if (context.FrameCountEnded != context.FrameCount)
            EndFrame();
        context.FrameCountRendered = context.FrameCount;
        var drawData = context.DrawData;
        drawData.Clear();
        drawData.Add(context.BackgroundDrawList);
        var windowCount = 0;
        var topModal = GetTopMostModal(context);
        var windowingTarget = GetNavWindowingRenderTarget(context);
        var windowingList = context.NavWindowingListWindow;
        for (var layer = 0; layer <= 2; ++layer)
        {
            foreach (var window in context.Windows)
            {
                if (window.ParentWindow is not null || window.DockIsActive || !window.Active || window.Hidden || GetLayer(window) != layer || window == windowingTarget || window == windowingList)
                    continue;
                if (window == topModal)
                    drawData.Add(context.ModalDimDrawList);
                windowCount += AddWindowToDrawData(drawData, window);
            }
        }

        if (windowingTarget is not null)
        {
            drawData.Add(context.NavWindowingDimDrawList);
            windowCount += AddWindowToDrawData(drawData, windowingTarget);
        }

        if (windowingList is { Active: true, Hidden: false })
            windowCount += AddWindowToDrawData(drawData, windowingList);

        drawData.Add(context.ForegroundDrawList);
        drawData.DisplayPos = Vector2.Zero;
        drawData.DisplaySize = context.IO.DisplaySize;
        drawData.FramebufferScale = context.IO.DisplayFramebufferScale;
        drawData.FontAtlas = context.FontAtlas;
        drawData.Valid = true;
        context.IO.MetricsRenderVertices = drawData.TotalVtxCount;
        context.IO.MetricsRenderIndices = drawData.TotalIdxCount;
        context.IO.MetricsRenderWindows = windowCount;
    }

    private static int GetLayer(GuiWindow window) => (window.Flags & GuiWindowFlags.Tooltip) != 0 ? 2 : (window.Flags & GuiWindowFlags.Popup) != 0 ? 1 : 0;

    private static int AddWindowToDrawData(GuiDrawData drawData, GuiWindow window)
    {
        var count = 1;
        if (!window.IsDockHost)
            drawData.Add(window.DrawList);
        foreach (var child in window.ChildWindows)
        {
            if (child.Active && !child.Hidden)
                count += AddWindowToDrawData(drawData, child);
        }

        foreach (var docked in window.DockedWindows)
        {
            if (docked.Active && !docked.Hidden)
                count += AddWindowToDrawData(drawData, docked);
        }

        if (window.IsDockHost)
            drawData.Add(window.DrawList);
        return count;
    }

    private static void SetupFontAndDrawData(GuiContext context)
    {
        var io = context.IO;
        var style = context.Style;
        var font = io.FontDefault is { } chosen && chosen.ContainerAtlas == context.FontAtlas ? chosen : context.FontAtlas.Fonts[0];
        context.FontStack.Clear();
        SetCurrentFont(context, font, DefaultFontSize(context, font));
        var shared = context.DrawListSharedData;
        shared.TexUvWhitePixel = context.FontAtlas.TexUvWhitePixel;
        shared.ClipRectFullscreen = new Vector4(0, 0, io.DisplaySize.X, io.DisplaySize.Y);
        shared.CurveTessellationTol = style.CurveTessellationTol;
        shared.SetCircleTessellationMaxError(style.CircleTessellationMaxError);
        shared.InitialFlags = (style.AntiAliasedLines ? GuiDrawListFlags.AntiAliasedLines : GuiDrawListFlags.None) | (style.AntiAliasedFill ? GuiDrawListFlags.AntiAliasedFill : GuiDrawListFlags.None);
        for (var index = 0; index < context.PackedColors.Length; ++index)
            context.PackedColors[index] = GuiColor.Pack(style.Colors[index]);
    }

    private static void UpdateFramerate(GuiContext context)
    {
        var slot = context.FramerateIndex % GuiContext.FramerateSamples;
        context.FramerateSum += context.IO.DeltaTime - context.FramerateHistory[slot];
        context.FramerateHistory[slot] = context.IO.DeltaTime;
        context.FramerateIndex++;
        var samples = int.Min(context.FramerateIndex, GuiContext.FramerateSamples);
        context.IO.Framerate = context.FramerateSum > 0 ? samples / context.FramerateSum : float.MaxValue;
    }

    private static void UpdateMouseWheel(GuiContext context)
    {
        var io = context.IO;
        if ((io.MouseWheel == 0 && io.MouseWheelH == 0) || context.HoveredWindow is not { } window)
            return;
        while ((window.Flags & GuiWindowFlags.ChildWindow) != 0 && window.ParentWindow is { } parent
            && ((window.Flags & GuiWindowFlags.NoScrollWithMouse) != 0 || (io.MouseWheel != 0 && window.ScrollMax.Y == 0) || (io.MouseWheel == 0 && window.ScrollMax.X == 0)))
        {
            window = parent;
        }

        if ((window.Flags & (GuiWindowFlags.NoScrollWithMouse | GuiWindowFlags.NoMouseInputs)) != 0)
            return;
        var wheelY = io.KeyShift ? 0 : io.MouseWheel;
        var wheelX = io.KeyShift ? io.MouseWheel : io.MouseWheelH;
        var step = float.Round(float.Min(ScrollLines * context.FontSize, window.InnerRect.Height * ScrollStepFraction));
        if (wheelY != 0)
            SetScrollY(window, window.Scroll.Y - (wheelY * step));
        if (wheelX != 0)
            SetScrollX(window, window.Scroll.X - (wheelX * step));
    }

    private const float ScrollLines = 5;
    private const float ScrollStepFraction = 0.67f;

    private const float HoverDelaySharedSeconds = 0.25f;

    /// <summary>
    /// Counts how long the same item was asked about with a hover delay, and how long the mouse rested; while the mouse moves on from an
    /// item whose delay passed, the delay of the next one is passed at once for a moment.
    /// </summary>
    private static void UpdateHoverDelay(GuiContext context)
    {
        var io = context.IO;
        var same = context.HoverDelayId != 0 && context.HoverDelayId == context.HoverDelayIdPreviousFrame;
        context.HoverDelayTimer = same ? context.HoverDelayTimer + io.DeltaTime : 0;
        if (context.HoverDelaySharedId != 0 && context.HoverDelayId != context.HoverDelaySharedId)
            (context.HoverDelaySharedId, context.HoverDelaySharedTimer) = (0, HoverDelaySharedSeconds);
        else if (context.HoverDelayId == 0 || !same)
            context.HoverDelaySharedTimer = float.Max(0, context.HoverDelaySharedTimer - io.DeltaTime);
        context.HoverDelayIdPreviousFrame = context.HoverDelayId;
        context.HoverDelayId = 0;
        context.MouseStationaryTimer = io.MouseDelta.LengthSquared() > 0 ? 0 : context.MouseStationaryTimer + io.DeltaTime;
        if (context.HoverItemUnlockedStationaryId != 0 && context.HoverItemUnlockedStationaryId != context.HoverDelayIdPreviousFrame)
            context.HoverItemUnlockedStationaryId = 0;
    }
}
