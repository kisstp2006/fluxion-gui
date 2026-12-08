// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const float DisabledAlpha = 0.6f;

    /// <summary>A style color packed for draw lists, with the global alpha and <paramref name="alphaMultiplier"/> applied.</summary>
    public static uint GetColorU32(GuiCol index, float alphaMultiplier = 1)
    {
        var context = Context;
        return GuiColor.MultiplyAlpha(context.PackedColors[(int)index], context.Style.Alpha * alphaMultiplier);
    }

    /// <summary>A color packed for draw lists, with the global alpha applied.</summary>
    public static uint GetColorU32(Vector4 color) => GuiColor.MultiplyAlpha(GuiColor.Pack(color), Context.Style.Alpha);

    /// <summary>A style color.</summary>
    public static Vector4 GetStyleColorVec4(GuiCol index) => Context.Style.Colors[(int)index];

    /// <summary>Replaces a style color until <see cref="PopStyleColor"/>.</summary>
    public static void PushStyleColor(GuiCol index, Vector4 color)
    {
        var context = Context;
        context.ColorStack.Add(new GuiStyleMod { Index = (int)index, BackupColor = context.Style.Colors[(int)index] });
        context.Style.Colors[(int)index] = color;
        context.PackedColors[(int)index] = GuiColor.Pack(color);
    }

    /// <summary>Replaces a style color with a packed color until <see cref="PopStyleColor"/>.</summary>
    public static void PushStyleColor(GuiCol index, uint color) => PushStyleColor(index, GuiColor.Unpack(color));

    /// <summary>Restores the last <paramref name="count"/> style colors.</summary>
    public static void PopStyleColor(int count = 1)
    {
        var context = Context;
        for (var index = 0; index < count && !context.ColorStack.IsEmpty; ++index)
        {
            var mod = context.ColorStack.Last();
            context.ColorStack.RemoveLast();
            context.Style.Colors[mod.Index] = mod.BackupColor;
            context.PackedColors[mod.Index] = GuiColor.Pack(mod.BackupColor);
        }
    }

    /// <summary>Replaces a float of the style until <see cref="PopStyleVar"/>.</summary>
    public static void PushStyleVar(GuiStyleVar variable, float value)
    {
        var context = Context;
        ref var field = ref GetFloatStyleVar(context.Style, variable);
        context.StyleVarStack.Add(new GuiStyleMod { Index = (int)variable, BackupValue = new Vector2(field, 0) });
        field = value;
    }

    /// <summary>Replaces a vector of the style until <see cref="PopStyleVar"/>.</summary>
    public static void PushStyleVar(GuiStyleVar variable, Vector2 value)
    {
        var context = Context;
        ref var field = ref GetVectorStyleVar(context.Style, variable);
        context.StyleVarStack.Add(new GuiStyleMod { Index = (int)variable, BackupValue = field });
        field = value;
    }

    /// <summary>Restores the last <paramref name="count"/> style values.</summary>
    public static void PopStyleVar(int count = 1)
    {
        var context = Context;
        for (var index = 0; index < count && !context.StyleVarStack.IsEmpty; ++index)
        {
            var mod = context.StyleVarStack.Last();
            context.StyleVarStack.RemoveLast();
            var variable = (GuiStyleVar)mod.Index;
            if (IsVectorStyleVar(variable))
                GetVectorStyleVar(context.Style, variable) = mod.BackupValue;
            else
                GetFloatStyleVar(context.Style, variable) = mod.BackupValue.X;
        }
    }

    /// <summary>Disables the following items until <see cref="EndDisabled"/>: they are drawn faded and do not react to input.</summary>
    public static void BeginDisabled(bool disabled = true)
    {
        var context = Context;
        if (!disabled)
            return;
        if (context.DisabledStackSize == 0)
        {
            context.DisabledAlphaBackup = context.Style.Alpha;
            context.Style.Alpha *= DisabledAlpha;
        }

        context.DisabledStackSize++;
    }

    /// <summary>Ends the last <see cref="BeginDisabled"/> that disabled items.</summary>
    public static void EndDisabled()
    {
        var context = Context;
        if (context.DisabledStackSize == 0)
            return;
        if (--context.DisabledStackSize == 0)
            context.Style.Alpha = context.DisabledAlphaBackup;
    }

    /// <summary>Makes the following buttons repeat while they are held, until <see cref="PopButtonRepeat"/>.</summary>
    public static void PushButtonRepeat(bool repeat)
    {
        if (repeat)
            Context.ButtonRepeatStackSize++;
    }

    /// <summary>Ends the last <see cref="PushButtonRepeat"/> that repeated.</summary>
    public static void PopButtonRepeat()
    {
        var context = Context;
        if (context.ButtonRepeatStackSize > 0)
            context.ButtonRepeatStackSize--;
    }

    private static bool IsVectorStyleVar(GuiStyleVar variable) => variable is GuiStyleVar.WindowPadding or GuiStyleVar.WindowMinSize or GuiStyleVar.FramePadding or GuiStyleVar.ItemSpacing
        or GuiStyleVar.ItemInnerSpacing or GuiStyleVar.ButtonTextAlign or GuiStyleVar.SelectableTextAlign;

    private static ref Vector2 GetVectorStyleVar(GuiStyle style, GuiStyleVar variable)
    {
        switch (variable)
        {
            case GuiStyleVar.WindowPadding:
                return ref style.WindowPadding;
            case GuiStyleVar.WindowMinSize:
                return ref style.WindowMinSize;
            case GuiStyleVar.FramePadding:
                return ref style.FramePadding;
            case GuiStyleVar.ItemSpacing:
                return ref style.ItemSpacing;
            case GuiStyleVar.ItemInnerSpacing:
                return ref style.ItemInnerSpacing;
            case GuiStyleVar.ButtonTextAlign:
                return ref style.ButtonTextAlign;
            default:
                return ref style.SelectableTextAlign;
        }
    }

    private static ref float GetFloatStyleVar(GuiStyle style, GuiStyleVar variable)
    {
        switch (variable)
        {
            case GuiStyleVar.Alpha:
                return ref style.Alpha;
            case GuiStyleVar.WindowRounding:
                return ref style.WindowRounding;
            case GuiStyleVar.WindowBorderSize:
                return ref style.WindowBorderSize;
            case GuiStyleVar.ChildRounding:
                return ref style.ChildRounding;
            case GuiStyleVar.ChildBorderSize:
                return ref style.ChildBorderSize;
            case GuiStyleVar.PopupRounding:
                return ref style.PopupRounding;
            case GuiStyleVar.PopupBorderSize:
                return ref style.PopupBorderSize;
            case GuiStyleVar.FrameRounding:
                return ref style.FrameRounding;
            case GuiStyleVar.FrameBorderSize:
                return ref style.FrameBorderSize;
            case GuiStyleVar.IndentSpacing:
                return ref style.IndentSpacing;
            case GuiStyleVar.ScrollbarSize:
                return ref style.ScrollbarSize;
            case GuiStyleVar.ScrollbarRounding:
                return ref style.ScrollbarRounding;
            case GuiStyleVar.GrabMinSize:
                return ref style.GrabMinSize;
            default:
                return ref style.GrabRounding;
        }
    }
}
