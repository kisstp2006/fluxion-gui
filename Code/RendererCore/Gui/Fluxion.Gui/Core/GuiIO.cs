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
    private const float DefaultHoverDelay = 0.4f;
    private const float DefaultIniSavingRate = 5;

    private readonly bool[] _keysDown = new bool[(int)GuiKey.Count];
    private string _clipboard = string.Empty;

    /// <summary>Optional features such as docking.</summary>
    public GuiConfigFlags ConfigFlags;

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

    /// <summary>The time since the last frame in seconds.</summary>
    public float DeltaTime = DefaultDeltaTime;

    /// <summary>The edges of the display that other things cover, such as a phone's status bar, in pixels; the main menu bar and the windows of the console stay inside.</summary>
    public GuiSafeAreaInsets SafeAreaInsets;

    /// <summary>The scale of all text.</summary>
    public float FontGlobalScale = 1;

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

    /// <summary>The time in seconds the mouse has to rest on an item for <see cref="GuiHoveredFlags.DelayNormal"/>.</summary>
    public float HoverDelayNormal = DefaultHoverDelay;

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

    /// <summary>Reads the clipboard; by default a clipboard inside the process. A platform backend sets it to the operating system's.</summary>
    public Func<string>? GetClipboardTextFn { get; set; }

    /// <summary>Writes the clipboard; by default a clipboard inside the process. A platform backend sets it to the operating system's.</summary>
    public Action<string>? SetClipboardTextFn { get; set; }

    /// <summary>Hears what the UI warns about, such as a window that was begun and not ended; by default nothing does.</summary>
    public Action<string>? WarningFn { get; set; }

    /// <summary>True when the UI uses the mouse, because it is over a window or an item is dragged; the application should then ignore it.</summary>
    public bool WantCaptureMouse { get; internal set; }

    /// <summary>True when a text field or another item takes keyboard input; the application should then ignore the keyboard.</summary>
    public bool WantCaptureKeyboard { get; internal set; }

    /// <summary>True while a text field is active, for example to show an on-screen keyboard.</summary>
    public bool WantTextInput { get; internal set; }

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

    /// <summary>Sets whether a key is held; the modifier keys also set <see cref="KeyCtrl"/>, <see cref="KeyShift"/>, <see cref="KeyAlt"/> and <see cref="KeySuper"/>.</summary>
    public void AddKeyEvent(GuiKey key, bool down)
    {
        if (key <= GuiKey.None || key >= GuiKey.Count)
            return;
        _keysDown[(int)key] = down;
        KeyCtrl = _keysDown[(int)GuiKey.LeftCtrl] || _keysDown[(int)GuiKey.RightCtrl];
        KeyShift = _keysDown[(int)GuiKey.LeftShift] || _keysDown[(int)GuiKey.RightShift];
        KeyAlt = _keysDown[(int)GuiKey.LeftAlt] || _keysDown[(int)GuiKey.RightAlt];
        KeySuper = _keysDown[(int)GuiKey.LeftSuper] || _keysDown[(int)GuiKey.RightSuper];
    }

    /// <summary>Adds a typed character; control characters other than tab and new line are ignored.</summary>
    public void AddInputCharacter(char character)
    {
        if (character >= ' ' || character == '\t' || character == '\n')
            InputQueueCharacters.Add(character);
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
        Array.Clear(MouseDown);
        (KeyCtrl, KeyShift, KeyAlt, KeySuper) = (false, false, false, false);
        InputQueueCharacters.Clear();
    }

    /// <summary>True while the key is held.</summary>
    public bool IsKeyDown(GuiKey key) => key > GuiKey.None && key < GuiKey.Count && _keysDown[(int)key];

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
