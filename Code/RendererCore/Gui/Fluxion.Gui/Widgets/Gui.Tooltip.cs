// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const string TooltipWindowName = "##Tooltip_00";
    private const float TooltipOffsetX = 16;
    private const float TooltipOffsetY = 10;
    private const GuiWindowFlags TooltipFlags = GuiWindowFlags.Tooltip | GuiWindowFlags.NoInputs | GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoMove | GuiWindowFlags.NoResize
        | GuiWindowFlags.NoSavedSettings | GuiWindowFlags.AlwaysAutoResize;

    private static readonly uint s_tooltipId = HashString(TooltipWindowName, 0);

    /// <summary>Begins a tooltip next to the mouse; declare its items and call <see cref="EndTooltip"/>.</summary>
    public static bool BeginTooltip()
    {
        var context = Context;
        if (context.NextWindowData.PosCond == GuiCond.None)
            SetNextWindowPos(context.IO.MousePos + new Vector2(TooltipOffsetX, TooltipOffsetY));
        var open = true;
        return BeginCore(TooltipWindowName, s_tooltipId, false, ref open, TooltipFlags);
    }

    /// <summary>Ends the tooltip of the last <see cref="BeginTooltip"/>.</summary>
    public static void EndTooltip()
    {
        var context = Context;
        if (context.CurrentWindow is { } window && (window.Flags & GuiWindowFlags.Tooltip) != 0)
            EndCore(context);
    }

    /// <summary>Shows a tooltip with the text in this frame.</summary>
    public static void SetTooltip(ReadOnlySpan<char> text)
    {
        if (!BeginTooltip())
        {
            EndTooltip();
            return;
        }

        TextUnformatted(text);
        EndTooltip();
    }

    /// <summary>Shows a tooltip with the text when the last item is hovered for a moment.</summary>
    public static void SetItemTooltip(ReadOnlySpan<char> text)
    {
        if (IsItemHovered(GuiHoveredFlags.DelayNormal))
            SetTooltip(text);
    }
}
