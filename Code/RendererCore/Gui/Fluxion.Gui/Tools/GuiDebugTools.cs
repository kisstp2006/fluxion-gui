// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What made an id of a level of the ID stack tool.</summary>
internal enum GuiIdSource
{
    /// <summary>The query found nothing: the id was made by a function without the hook.</summary>
    Unknown,

    /// <summary>A window, described by its name.</summary>
    Window,

    /// <summary>A label or a string pushed with <see cref="Gui.PushID(ReadOnlySpan{char})"/>.</summary>
    String,

    /// <summary>An integer.</summary>
    Integer,

    /// <summary>A rectangle of an item without a label.</summary>
    Rectangle,
}

/// <summary>The rectangle of each window the metrics window outlines, in the order of its list.</summary>
internal enum GuiWindowRectType
{
    Outer,
    OuterClipped,
    Inner,
    InnerClip,
    Work,
    Clip,
}

/// <summary>A level of the id stack of the item the ID stack tool looks at: the id and what made it.</summary>
internal struct GuiIdStackLevel
{
    public uint Id;
    public int QueryFrameCount;
    public bool QuerySuccess;
    public GuiIdSource Source;
    public int IntValue;
    public string? Text;
}

/// <summary>The state of the metrics window, the ID stack tool and the style editor of a context.</summary>
internal sealed class GuiDebugTools : IDisposable
{
    public const string DefaultThemePath = "theme.json";

    public bool ShowIdStackTool;
    public bool ShowStyleEditor;
    public bool ShowWindowRects;
    public int WindowRectType;
    public bool ShowWindowBeginOrder;

    /// <summary>Opens every tree node of the metrics window, for tests.</summary>
    public bool OpenAllNodes;
    public string? SettingsText;

    public int IdStackLastActiveFrame = -1;
    public int StackLevel = -1;
    public uint QueryId;
    public bool CopyPathOnCtrlC = true;

    public GuiStyle? ReferenceStyle;
    public int StyleColorsIndex;
    public string ThemePath = DefaultThemePath;
    public string? ThemeStatus;
    public string ColorFilter = string.Empty;
    public float DpiScale;

    /// <summary>The levels of the id of the queried item, from the window to the item.</summary>
    public GuiList<GuiIdStackLevel> Levels { get; } = new();

    /// <summary>The path of the queried item, such as "Window/Group/3/OK".</summary>
    public GuiList<char> Path { get; } = new();

    public void Dispose()
    {
        Levels.Dispose();
        Path.Dispose();
    }
}
