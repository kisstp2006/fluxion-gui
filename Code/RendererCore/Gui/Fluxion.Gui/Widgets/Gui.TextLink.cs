// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float LinkHoveredBrighten = 0.3f;
    private const float LinkHeldBrighten = 0.4f;
    private const float LinkHoveredHueShift = 0.02f;
    private const float LinkUnderlineDarken = 0.2f;
    private const float LinkUnderlineDescentFraction = 0.2f;
    private const string OpenLinkPrefix = "Open '";
    private const string OpenLinkSuffix = "'";
    private const string CopyLinkLabel = "Copy link";

    /// <summary>Underlined text in the link color that acts like a button; returns true when it was clicked.</summary>
    public static bool TextLink(string label)
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if (window.SkipItems)
            return false;
        var id = window.GetID(label);
        var text = FindRenderedText(label);
        var position = window.DC.CursorPos;
        var size = CalcTextSize(text);
        var rect = new GuiRect(position, position + size);
        ItemSize(size);
        if (!ItemAdd(rect, id))
            return false;
        var pressed = ButtonBehavior(rect, id, out var hovered, out var held);
        if (hovered)
            SetMouseCursor(GuiMouseCursor.Hand);

        var linkColor = context.Style.Colors[(int)GuiCol.TextLink];
        GuiColor.ToHsv(linkColor, out var hue, out var saturation, out var value);
        if (held || hovered)
        {
            value = float.Clamp(value + (held ? LinkHeldBrighten : LinkHoveredBrighten), 0, 1);
            hue = (hue + LinkHoveredHueShift) % 1;
        }

        var textColor = GuiColor.FromHsv(hue, saturation, value) with { W = linkColor.W };
        var lineColor = GuiColor.FromHsv(hue, saturation, float.Clamp(value - LinkUnderlineDarken, 0, 1)) with { W = linkColor.W };
        var font = context.Font!;
        var lineY = rect.Max.Y - float.Ceiling(font.Descent * (context.FontSize / font.FontSize) * LinkUnderlineDescentFraction);
        window.DrawList.AddLine(new Vector2(rect.Min.X, lineY), new Vector2(rect.Max.X, lineY), GetColorU32(lineColor));
        window.DrawList.AddText(font, context.FontSize, rect.Min, GetColorU32(textColor), text);
        return pressed;
    }

    /// <summary>
    /// A <see cref="TextLink"/> that opens <paramref name="url"/>, or the label when it is null, with <see cref="GuiIO.PlatformOpenInShellFn"/>. Its
    /// tooltip shows the address and its context menu copies it.
    /// </summary>
    public static bool TextLinkOpenURL(string label, string? url = null)
    {
        url ??= label;
        var pressed = TextLink(label);
        if (pressed)
            Context.IO.PlatformOpenInShellFn?.Invoke(url);
        if (BeginItemTooltip())
        {
            TextUnformatted(OpenLinkPrefix);
            SameLine(0, 0);
            TextUnformatted(url);
            SameLine(0, 0);
            TextUnformatted(OpenLinkSuffix);
            EndTooltip();
        }

        if (BeginPopupContextItem())
        {
            if (MenuItem(CopyLinkLabel))
                SetClipboardText(url);
            EndPopup();
        }

        return pressed;
    }
}
