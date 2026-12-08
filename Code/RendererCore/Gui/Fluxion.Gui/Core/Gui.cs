// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// The immediate mode UI: windows, layout and widgets that are declared every frame by calling functions, with an API close to Dear ImGui.
/// Create a context, then every frame fill <see cref="GetIO"/>, call <see cref="NewFrame"/>, declare the UI, for example
/// <c>Gui.Begin("Stats"); Gui.Text("Hello"); if (Gui.Button("OK")) ...; Gui.End();</c>, and call <see cref="Render"/>; a renderer backend draws
/// <see cref="GetDrawData"/>. Labels can have a hidden part after "##" that only makes the id unique; with "###" only the part after it forms
/// the id, so the visible text can change.
/// </summary>
public static partial class Gui
{
    internal const float Half = 0.5f;

    private const uint HashOffset = 2166136261;
    private const uint HashPrime = 16777619;
    private const int IntBytes = 4;
    private const int ByteBits = 8;

    [ThreadStatic]
    private static GuiContext? s_context;

    /// <summary>Creates a context and makes it current when there is none; it uses its own font atlas unless one is shared.</summary>
    public static GuiContext CreateContext(GuiFontAtlas? sharedFontAtlas = null)
    {
        var context = new GuiContext(sharedFontAtlas);
        s_context ??= context;
        return context;
    }

    /// <summary>Destroys a context; null destroys the current one.</summary>
    public static void DestroyContext(GuiContext? context = null)
    {
        context ??= s_context;
        context?.Dispose();
    }

    /// <summary>What destroying a context does before it releases its memory: saves the settings to their file and stops it being current.</summary>
    internal static void ContextDestroying(GuiContext context)
    {
        if (context.IO.IniFilename is { } file && context.SettingsLoaded)
            SaveIniSettingsToDisk(context, file);
        if (s_context == context)
            s_context = null;
    }

    /// <summary>The current context; null when there is none.</summary>
    public static GuiContext? GetCurrentContext() => s_context;

    /// <summary>Makes a context current on this thread.</summary>
    public static void SetCurrentContext(GuiContext? context) => s_context = context;

    /// <summary>The input and output of the current context.</summary>
    public static GuiIO GetIO() => Context.IO;

    /// <summary>The style of the current context.</summary>
    public static GuiStyle GetStyle() => Context.Style;

    /// <summary>The draw data of the last <see cref="Render"/> of the current context.</summary>
    public static GuiDrawData GetDrawData() => Context.DrawData;

    /// <summary>The number of frames of the current context.</summary>
    public static int GetFrameCount() => Context.FrameCount;

    /// <summary>The time of the current context in seconds.</summary>
    public static double GetTime() => Context.Time;

    /// <summary>The mouse cursor the UI asks the platform to show.</summary>
    public static GuiMouseCursor GetMouseCursor() => Context.MouseCursor;

    /// <summary>Asks for a mouse cursor in this frame.</summary>
    public static void SetMouseCursor(GuiMouseCursor cursor) => Context.MouseCursor = cursor;

    /// <summary>The text of the clipboard.</summary>
    public static string GetClipboardText() => Context.IO.GetClipboardText();

    /// <summary>Sets the text of the clipboard.</summary>
    public static void SetClipboardText(string text) => Context.IO.SetClipboardText(text);

    internal static GuiContext Context => s_context ?? throw new InvalidOperationException("There is no current UI context; call Gui.CreateContext first.");

    internal static GuiWindow CurrentWindow => Context.CurrentWindow!;

    internal static uint HashString(ReadOnlySpan<char> text, uint seed)
    {
        var hash = seed ^ HashOffset;
        foreach (var character in text)
        {
            hash ^= character;
            hash *= HashPrime;
        }

        return hash == 0 ? 1 : hash;
    }

    internal static uint HashLabel(ReadOnlySpan<char> label, uint seed)
    {
        var restart = label.IndexOf("###", StringComparison.Ordinal);
        return HashString(restart >= 0 ? label[restart..] : label, seed);
    }

    internal static uint HashInt(int value, uint seed)
    {
        var hash = seed ^ HashOffset;
        for (var index = 0; index < IntBytes; ++index)
        {
            hash ^= (uint)(value >> (index * ByteBits)) & byte.MaxValue;
            hash *= HashPrime;
        }

        return hash == 0 ? 1 : hash;
    }

    internal static ReadOnlySpan<char> FindRenderedText(ReadOnlySpan<char> text)
    {
        var end = text.IndexOf("##", StringComparison.Ordinal);
        return end >= 0 ? text[..end] : text;
    }
}
