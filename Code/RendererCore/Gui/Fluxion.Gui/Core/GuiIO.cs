// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// The input and output of a context; <see cref="Gui.GetIO"/> returns the one of the current context. The platform backend fills the display
/// size, the time step and the input before <see cref="Gui.NewFrame"/>; the UI reports whether it wants the mouse and the keyboard.
/// </summary>
public sealed class GuiIO
{
    private const float DefaultDoubleClickTime = 0.3f;
    private const float DefaultDoubleClickMaxDistance = 6;
    private const float DefaultDragThreshold = 6;
    private const float DefaultKeyRepeatDelay = 0.275f;
    private const float DefaultKeyRepeatRate = 0.05f;
    private const float DefaultDeltaTime = 1.0f / 60;
    private const float DefaultIniSavingRate = 5;

    private const char HighSurrogateFirst = '\uD800';
    private const char LowSurrogateFirst = '\uDC00';
    private const int SurrogateBits = 10;
    private const int SurrogateMask = (1 << SurrogateBits) - 1;
    private const int SupplementaryFirst = 0x10000;
    private const int CodepointLast = 0x10FFFF;

    private readonly bool[] _keysDown = new bool[(int)GuiKey.Count];
    private readonly float[] _keysAnalog = new float[(int)GuiKey.Count];
    private string _clipboard = string.Empty;

    /// <summary>Optional features such as docking, navigation and viewports.</summary>
    public GuiConfigFlags ConfigFlags;

    /// <summary>What the backends can do; they set it when they start.</summary>
    public GuiBackendFlags BackendFlags;

    /// <summary>The name of the platform backend, for the metrics window.</summary>
    public string? BackendPlatformName;

    /// <summary>The name of the renderer, for the metrics window.</summary>
    public string? BackendRendererName;

    /// <summary>Text editing, shortcuts and word moves as on a Mac: command where control is elsewhere, option for words.</summary>
    public bool ConfigMacOSXBehaviors = OperatingSystem.IsMacOS();

    /// <summary>The UI draws the mouse cursor itself, for platforms without one.</summary>
    public bool MouseDrawCursor;

    /// <summary>Windows are only moved by dragging their title bar.</summary>
    public bool ConfigWindowsMoveFromTitleBarOnly;

    /// <summary>When set, windows only dock while shift is held; otherwise holding shift prevents docking.</summary>
    public bool ConfigDockingWithShift;

    /// <summary>
    /// The file, for example "Layout.ini", that the window positions, sizes and dock layout are read from at the first frame and written to when
    /// they changed; null keeps them in memory, see <see cref="Gui.SaveIniSettingsToMemory"/>.
    /// </summary>
    public string? IniFilename;

    /// <summary>The seconds between a change of the settings and writing them.</summary>
    public float IniSavingRate = DefaultIniSavingRate;

    /// <summary>The size of the display in pixels.</summary>
    public Vector2 DisplaySize;

    /// <summary>The pixels of the framebuffer to a pixel of the display, 2 on a screen that packs them tight; the renderer multiplies the clip rectangles by it.</summary>
    public Vector2 DisplayFramebufferScale = Vector2.One;

    /// <summary>The time since the last frame in seconds.</summary>
    public float DeltaTime = DefaultDeltaTime;

    /// <summary>The edges of the display that other things cover, such as a phone's status bar, in pixels; the main menu bar and the windows of the console stay inside.</summary>
    public GuiSafeAreaInsets SafeAreaInsets;

    /// <summary>The scale of all text.</summary>
    public float FontGlobalScale = 1;

    /// <summary>
    /// The scale the system asks for the content of the display, 1.5 at 144 dpi on Windows; the platform backend sets it. It changes nothing by
    /// itself, see <see cref="ConfigDpiScaleFromDisplay"/>.
    /// </summary>
    public float DisplayContentScale = 1;

    /// <summary>When true, <see cref="Gui.NewFrame"/> scales the style and the fonts with <see cref="Gui.SetDpiScale"/> when <see cref="DisplayContentScale"/> changes.</summary>
    public bool ConfigDpiScaleFromDisplay;

    /// <summary>
    /// The text the input method is composing and has not given yet, such as a Japanese word before it is chosen; the active text field shows it at
    /// its cursor. Set it with <see cref="AddInputPreedit"/>.
    /// </summary>
    public ReadOnlySpan<char> PreeditText => _preedit.AsSpan();

    /// <summary>Where in <see cref="PreeditText"/> the input method's cursor is.</summary>
    public int PreeditCursor { get; private set; }

    /// <summary>The font of the windows; null uses the first font of the atlas.</summary>
    public GuiFont? FontDefault;

    /// <summary>The longest time in seconds between two clicks of a double click.</summary>
    public float MouseDoubleClickTime = DefaultDoubleClickTime;

    /// <summary>The largest distance in pixels between two clicks of a double click.</summary>
    public float MouseDoubleClickMaxDist = DefaultDoubleClickMaxDistance;

    /// <summary>The distance in pixels the mouse has to move before a drag starts.</summary>
    public float MouseDragThreshold = DefaultDragThreshold;

    /// <summary>The time in seconds before a held key repeats.</summary>
    public float KeyRepeatDelay = DefaultKeyRepeatDelay;

    /// <summary>The time in seconds between repeats of a held key.</summary>
    public float KeyRepeatRate = DefaultKeyRepeatRate;

    /// <summary>The cursor of text fields blinks.</summary>
    public bool ConfigInputTextCursorBlink = true;

    /// <summary>The position of the mouse in pixels; NaN when the mouse is not over the display.</summary>
    public Vector2 MousePos = new Vector2(float.NaN);

    /// <summary>The mouse buttons that are held, indexed by <see cref="GuiMouseButton"/>.</summary>
    public bool[] MouseDown { get; } = new bool[(int)GuiMouseButton.Count];

    /// <summary>The vertical wheel movement of this frame; one unit scrolls about five lines.</summary>
    public float MouseWheel;

    /// <summary>The horizontal wheel movement of this frame.</summary>
    public float MouseWheelH;

    /// <summary>True while a control key is held.</summary>
    public bool KeyCtrl;

    /// <summary>True while a shift key is held.</summary>
    public bool KeyShift;

    /// <summary>True while an alt key is held.</summary>
    public bool KeyAlt;

    /// <summary>True while a Windows or command key is held.</summary>
    public bool KeySuper;

    /// <summary>The characters typed since the last frame.</summary>
    public GuiList<char> InputQueueCharacters { get; } = new();

    private readonly GuiList<char> _preedit = new();

    /// <summary>Reads the clipboard; by default a clipboard inside the process. A platform backend sets it to the operating system's.</summary>
    public Func<string>? GetClipboardTextFn { get; set; }

    /// <summary>Writes the clipboard; by default a clipboard inside the process. A platform backend sets it to the operating system's.</summary>
    public Action<string>? SetClipboardTextFn { get; set; }

    /// <summary>
    /// Opens a link or a file with the program the operating system picks, for <see cref="Gui.TextLinkOpenURL"/>; false when it could not. By default
    /// nothing opens; a platform backend sets it.
    /// </summary>
    public Func<string, bool>? PlatformOpenInShellFn { get; set; }

    /// <summary>Hears what the UI warns about, such as a window that was begun and not ended; by default nothing does.</summary>
    public Action<string>? WarningFn { get; set; }

    /// <summary>
    /// Tells the platform where text is typed, so that an input method shows its window there, and whether one should show; by default nothing
    /// hears it.
    /// </summary>
    public Action<GuiPlatformImeData>? SetPlatformImeDataFn { get; set; }

    /// <summary>The mouse position that keyboard and gamepad navigation asks for when <see cref="WantSetMousePos"/> is set.</summary>
    public bool WantSetMousePos { get; internal set; }

    /// <summary>True when the UI uses the mouse, because it is over a window or an item is dragged; the application should then ignore it.</summary>
    public bool WantCaptureMouse { get; internal set; }

    /// <summary>True when a text field or another item takes keyboard input; the application should then ignore the keyboard.</summary>
    public bool WantCaptureKeyboard { get; internal set; }

    /// <summary>True while a text field is active, for example to show an on-screen keyboard.</summary>
    public bool WantTextInput { get; internal set; }

    /// <summary>True when keyboard or gamepad navigation is on and a window that takes it has the focus.</summary>
    public bool NavActive { get; internal set; }

    /// <summary>True when the rectangle of keyboard or gamepad navigation shows, or Ctrl+Tab is choosing a window.</summary>
    public bool NavVisible { get; internal set; }

    /// <summary>
    /// Set when the settings changed and <see cref="IniFilename"/> is null: the application may call <see cref="Gui.SaveIniSettingsToMemory"/>, store the text
    /// and clear the flag.
    /// </summary>
    public bool WantSaveIniSettings { get; set; }

    /// <summary>The frames per second, averaged over the last frames.</summary>
    public float Framerate { get; internal set; }

    /// <summary>The number of vertices that the last <see cref="Gui.Render"/> produced.</summary>
    public int MetricsRenderVertices { get; internal set; }

    /// <summary>The number of indices that the last <see cref="Gui.Render"/> produced.</summary>
    public int MetricsRenderIndices { get; internal set; }

    /// <summary>The number of windows that were drawn in the last frame.</summary>
    public int MetricsRenderWindows { get; internal set; }

    /// <summary>The number of windows that were used in the last frame.</summary>
    public int MetricsActiveWindows { get; internal set; }

    /// <summary>The mouse movement since the last frame.</summary>
    public Vector2 MouseDelta { get; internal set; }

    /// <summary>Sets the mouse position; NaN when the mouse left the display.</summary>
    public void AddMousePosEvent(float positionX, float positionY) => MousePos = new Vector2(positionX, positionY);

    /// <summary>Sets whether a mouse button is held.</summary>
    public void AddMouseButtonEvent(int button, bool down)
    {
        if ((uint)button < (uint)MouseDown.Length)
            MouseDown[button] = down;
    }

    /// <summary>Adds wheel movement for this frame.</summary>
    public void AddMouseWheelEvent(float horizontal, float vertical) => (MouseWheelH, MouseWheel) = (MouseWheelH + horizontal, MouseWheel + vertical);

    /// <summary>
    /// Sets whether a key is held. The left and right keys of the modifiers set <see cref="KeyCtrl"/>, <see cref="KeyShift"/>, <see cref="KeyAlt"/>
    /// and <see cref="KeySuper"/>; so do <see cref="GuiKey.ModCtrl"/> and the other modifiers, for a backend that only knows those.
    /// </summary>
    public void AddKeyEvent(GuiKey key, bool down) => AddKeyAnalogEvent(key, down, down ? 1 : 0);

    /// <summary>Sets whether a key is held and how far, 0 to 1, for the triggers and sticks of a gamepad.</summary>
    public void AddKeyAnalogEvent(GuiKey key, bool down, float value)
    {
        key = key switch
        {
            GuiKey.ModCtrl => GuiKey.ReservedForModCtrl,
            GuiKey.ModShift => GuiKey.ReservedForModShift,
            GuiKey.ModAlt => GuiKey.ReservedForModAlt,
            GuiKey.ModSuper => GuiKey.ReservedForModSuper,
            _ => key,
        };
        if (!key.IsNamed())
            return;
        _keysDown[(int)key] = down;
        _keysAnalog[(int)key] = value;
        KeyCtrl = IsKeyDown(GuiKey.LeftCtrl) || IsKeyDown(GuiKey.RightCtrl) || IsKeyDown(GuiKey.ReservedForModCtrl);
        KeyShift = IsKeyDown(GuiKey.LeftShift) || IsKeyDown(GuiKey.RightShift) || IsKeyDown(GuiKey.ReservedForModShift);
        KeyAlt = IsKeyDown(GuiKey.LeftAlt) || IsKeyDown(GuiKey.RightAlt) || IsKeyDown(GuiKey.ReservedForModAlt);
        KeySuper = IsKeyDown(GuiKey.LeftSuper) || IsKeyDown(GuiKey.RightSuper) || IsKeyDown(GuiKey.ReservedForModSuper);
    }

    internal void DisposePreedit() => _preedit.Dispose();

    /// <summary>Sets the text the input method is composing and its cursor; empty text ends the composition. The characters it gives come as <see cref="AddInputCharacter(uint)"/>.</summary>
    public void AddInputPreedit(ReadOnlySpan<char> text, int cursor)
    {
        _preedit.Clear();
        _preedit.AddRange(text);
        PreeditCursor = int.Clamp(cursor, 0, text.Length);
    }

    /// <summary>The application gained or lost the focus; losing it releases all keys and buttons.</summary>
    public void AddFocusEvent(bool focused)
    {
        if (!focused)
            ClearInputKeys();
        AppFocusLost = !focused;
    }

    /// <summary>Adds a typed character; control characters other than tab and new line are ignored.</summary>
    public void AddInputCharacter(char character)
    {
        if (character >= ' ' || character == '\t' || character == '\n')
            InputQueueCharacters.Add(character);
    }

    /// <summary>Adds a typed character by its code point, as two characters outside the basic plane.</summary>
    public void AddInputCharacter(uint codepoint)
    {
        if (codepoint > CodepointLast)
            return;
        if (codepoint < SupplementaryFirst)
        {
            AddInputCharacter((char)codepoint);
            return;
        }

        var offset = (int)codepoint - SupplementaryFirst;
        InputQueueCharacters.Add((char)(HighSurrogateFirst + (offset >> SurrogateBits)));
        InputQueueCharacters.Add((char)(LowSurrogateFirst + (offset & SurrogateMask)));
    }

    /// <summary>Adds typed characters.</summary>
    public void AddInputCharacters(ReadOnlySpan<char> characters)
    {
        foreach (var character in characters)
            AddInputCharacter(character);
    }

    /// <summary>Releases all keys and mouse buttons, for example when the application loses the focus.</summary>
    public void ClearInputKeys()
    {
        Array.Clear(_keysDown);
        Array.Clear(_keysAnalog);
        Array.Clear(MouseDown);
        (KeyCtrl, KeyShift, KeyAlt, KeySuper) = (false, false, false, false);
        InputQueueCharacters.Clear();
    }

    /// <summary>True while the key is held.</summary>
    public bool IsKeyDown(GuiKey key) => key.IsNamed() && _keysDown[(int)key];

    /// <summary>How far the key is held, 0 to 1.</summary>
    public float GetKeyAnalog(GuiKey key) => key.IsNamed() ? _keysAnalog[(int)key] : 0;

    /// <summary>The modifiers held, as the bits of a chord.</summary>
    public GuiKey KeyMods => (KeyCtrl ? GuiKey.ModCtrl : 0) | (KeyShift ? GuiKey.ModShift : 0) | (KeyAlt ? GuiKey.ModAlt : 0) | (KeySuper ? GuiKey.ModSuper : 0);

    /// <summary>True after the application lost the focus, until it gains it again.</summary>
    public bool AppFocusLost { get; private set; }

    internal string GetClipboardText()
    {
        return GetClipboardTextFn is { } get ? get() : _clipboard;
    }

    internal void SetClipboardText(string text)
    {
        if (SetClipboardTextFn is { } set)
            set(text);
        else
            _clipboard = text;
    }

    internal void Warn(string message) => WarningFn?.Invoke(message);
}
