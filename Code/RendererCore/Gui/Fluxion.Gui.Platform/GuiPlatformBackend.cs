// SPDX-License-Identifier: BSD-2-Clause
using System.Diagnostics;
using Fluxion.Platform;

namespace Fluxion.Gui;

/// <summary>
/// Feeds a context of Fluxion GUI from a window of Fluxion Platform: its events into <see cref="GuiIO"/>, its size, the time step and the
/// gamepad each frame; and shows what the UI asks of the window: the mouse cursor, where text is typed for the input method, and the clipboard.
/// Pass each event of <see cref="Context.Poll"/> to <see cref="ProcessEvent"/>, then call <see cref="NewFrame"/> before <see cref="Gui.NewFrame"/>.
/// </summary>
public sealed class GuiPlatformBackend : IDisposable
{
    private const string Name = "fluxion-platform";
    private const float StickPressThreshold = 1f / 3;
    private const float StickDeadZone = 0.1f;
    private const float TriggerPressThreshold = 0.1f;
    private const float MinimumDeltaTime = 1e-6f;

    private readonly Context _platform;
    private readonly Window _window;
    private readonly GuiContext _context;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastTime;
    private GuiMouseCursor _shownCursor = GuiMouseCursor.Count;
    private bool _cursorHidden;
    private GuiPlatformImeData _imeData;

    /// <summary>Binds the context, the current one when none is given, to the window, and installs the clipboard and the input method hooks.</summary>
    public GuiPlatformBackend(Context platform, Window window, GuiContext? context = null)
    {
        _platform = platform;
        _window = window;
        _context = context ?? Gui.GetCurrentContext() ?? throw new InvalidOperationException("no context: call Gui.CreateContext first");
        var io = _context.IO;
        io.BackendPlatformName = Name;
        io.BackendFlags |= GuiBackendFlags.HasMouseCursors | GuiBackendFlags.HasSetMousePos;
        io.GetClipboardTextFn = () => _platform.ClipboardText;
        io.SetClipboardTextFn = text => _platform.ClipboardText = text;
        io.SetPlatformImeDataFn = SetImeData;
        io.PlatformOpenInShellFn = OpenInShell;
        var (contentScale, _) = window.ContentScale;
        if (contentScale > 0)
            io.DisplayContentScale = contentScale;
    }

    /// <summary>The window the context is bound to.</summary>
    public Window Window => _window;

    /// <summary>Takes the hooks back from the context.</summary>
    public void Dispose()
    {
        var io = _context.IO;
        io.BackendPlatformName = null;
        io.BackendFlags &= ~(GuiBackendFlags.HasMouseCursors | GuiBackendFlags.HasSetMousePos | GuiBackendFlags.HasGamepad);
        io.GetClipboardTextFn = null;
        io.SetClipboardTextFn = null;
        io.SetPlatformImeDataFn = null;
        io.PlatformOpenInShellFn = null;
    }

    /// <summary>Opens a link or a file with the program the operating system picks.</summary>
    private static bool OpenInShell(string path)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return true;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Passes an event of the window to the context; false for events of other windows and kinds the UI does not read.</summary>
    public bool ProcessEvent(in Event platformEvent)
    {
        if (platformEvent.Window != _window.Id && platformEvent.Window != 0)
            return false;
        var io = _context.IO;
        switch (platformEvent.Kind)
        {
            case EventKind.Key:
                var data = platformEvent.Key;
                UpdateModifiers(io, data.Mods);
                var key = ToGuiKey(data.VirtualKey);
                if (key == GuiKey.None)
                    key = ToGuiKey(data.Key);
                io.AddKeyEvent(key, data.Action != KeyAction.Release);
                return true;
            case EventKind.Char:
                io.AddInputCharacter(platformEvent.Character.Codepoint);
                return true;
            case EventKind.MouseButton:
                var button = platformEvent.Button;
                UpdateModifiers(io, button.Mods);
                io.AddMousePosEvent((float)button.X, (float)button.Y);
                io.AddMouseButtonEvent(ToGuiMouseButton(button.Button), button.Action != KeyAction.Release);
                return true;
            case EventKind.Cursor:
                io.AddMousePosEvent((float)platformEvent.Cursor.X, (float)platformEvent.Cursor.Y);
                return true;
            case EventKind.CursorEnter:
                if (!platformEvent.State.Value)
                    io.AddMousePosEvent(float.NaN, float.NaN);
                return true;
            case EventKind.Scroll:
                UpdateModifiers(io, platformEvent.Scroll.Mods);
                io.AddMouseWheelEvent((float)platformEvent.Scroll.X, (float)platformEvent.Scroll.Y);
                return true;
            case EventKind.Scale:
                io.DisplayContentScale = platformEvent.Scale.X;
                return true;
            case EventKind.Focus:
                io.AddFocusEvent(platformEvent.State.Value);
                return true;
            case EventKind.Preedit:
                var preedit = _platform.Preedit;
                io.AddInputPreedit(preedit.Text, preedit.CursorBegin);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Sets the display size, its scale and the time step; shows the cursor the last frame asked for; moves the mouse where navigation wants it; reads the gamepad.</summary>
    public void NewFrame()
    {
        var io = _context.IO;
        var (width, height) = _window.Size;
        var (framebufferWidth, framebufferHeight) = _window.FramebufferSize;
        io.DisplaySize = new Vector2(width, height);
        if (width > 0 && height > 0)
            io.DisplayFramebufferScale = new Vector2((float)framebufferWidth / width, (float)framebufferHeight / height);
        var now = _clock.Elapsed.TotalSeconds;
        io.DeltaTime = float.Max((float)(now - _lastTime), MinimumDeltaTime);
        _lastTime = now;
        if (io.WantSetMousePos && (io.BackendFlags & GuiBackendFlags.HasSetMousePos) != 0
            && !TryPlatform((_window, io.MousePos), static asked => asked.Item1.SetCursorPos(asked.Item2.X, asked.Item2.Y)))
        {
            io.BackendFlags &= ~GuiBackendFlags.HasSetMousePos;
        }

        UpdateMouseCursor(io);
        UpdateGamepad(io);
    }

    /// <summary>The key of the UI for a key of the platform; <see cref="GuiKey.None"/> for keys it does not know.</summary>
    public static GuiKey ToGuiKey(Key key) => key switch
    {
        Key.Tab => GuiKey.Tab,
        Key.Left => GuiKey.LeftArrow,
        Key.Right => GuiKey.RightArrow,
        Key.Up => GuiKey.UpArrow,
        Key.Down => GuiKey.DownArrow,
        Key.PageUp => GuiKey.PageUp,
        Key.PageDown => GuiKey.PageDown,
        Key.Home => GuiKey.Home,
        Key.End => GuiKey.End,
        Key.Insert => GuiKey.Insert,
        Key.Delete => GuiKey.Delete,
        Key.Backspace => GuiKey.Backspace,
        Key.Space => GuiKey.Space,
        Key.Enter => GuiKey.Enter,
        Key.Escape => GuiKey.Escape,
        Key.LeftControl => GuiKey.LeftCtrl,
        Key.LeftShift => GuiKey.LeftShift,
        Key.LeftAlt => GuiKey.LeftAlt,
        Key.LeftSuper => GuiKey.LeftSuper,
        Key.RightControl => GuiKey.RightCtrl,
        Key.RightShift => GuiKey.RightShift,
        Key.RightAlt => GuiKey.RightAlt,
        Key.RightSuper => GuiKey.RightSuper,
        Key.Menu => GuiKey.Menu,
        >= Key.D0 and <= Key.D9 => GuiKey.Digit0 + (key - Key.D0),
        >= Key.A and <= Key.Z => GuiKey.A + (key - Key.A),
        >= Key.F1 and <= Key.F24 => GuiKey.F1 + (key - Key.F1),
        Key.Apostrophe => GuiKey.Apostrophe,
        Key.Comma => GuiKey.Comma,
        Key.Minus => GuiKey.Minus,
        Key.Period => GuiKey.Period,
        Key.Slash => GuiKey.Slash,
        Key.Semicolon => GuiKey.Semicolon,
        Key.Equal => GuiKey.Equal,
        Key.LeftBracket => GuiKey.LeftBracket,
        Key.Backslash => GuiKey.Backslash,
        Key.RightBracket => GuiKey.RightBracket,
        Key.GraveAccent => GuiKey.GraveAccent,
        Key.CapsLock => GuiKey.CapsLock,
        Key.ScrollLock => GuiKey.ScrollLock,
        Key.NumLock => GuiKey.NumLock,
        Key.PrintScreen => GuiKey.PrintScreen,
        Key.Pause => GuiKey.Pause,
        >= Key.Kp0 and <= Key.Kp9 => GuiKey.Keypad0 + (key - Key.Kp0),
        Key.KpDecimal => GuiKey.KeypadDecimal,
        Key.KpDivide => GuiKey.KeypadDivide,
        Key.KpMultiply => GuiKey.KeypadMultiply,
        Key.KpSubtract => GuiKey.KeypadSubtract,
        Key.KpAdd => GuiKey.KeypadAdd,
        Key.KpEnter => GuiKey.KeypadEnter,
        Key.KpEqual => GuiKey.KeypadEqual,
        _ => GuiKey.None,
    };

    /// <summary>The cursor shape of the platform for a cursor of the UI.</summary>
    public static CursorShape ToCursorShape(GuiMouseCursor cursor) => cursor switch
    {
        GuiMouseCursor.TextInput => CursorShape.IBeam,
        GuiMouseCursor.ResizeAll => CursorShape.ResizeAll,
        GuiMouseCursor.ResizeNS => CursorShape.ResizeNS,
        GuiMouseCursor.ResizeEW => CursorShape.ResizeEW,
        GuiMouseCursor.ResizeNESW => CursorShape.ResizeNESW,
        GuiMouseCursor.ResizeNWSE => CursorShape.ResizeNWSE,
        GuiMouseCursor.Hand => CursorShape.PointingHand,
        GuiMouseCursor.Wait => CursorShape.Wait,
        GuiMouseCursor.Progress => CursorShape.Busy,
        GuiMouseCursor.NotAllowed => CursorShape.NotAllowed,
        _ => CursorShape.Arrow,
    };

    private static int ToGuiMouseButton(MouseButton button) => button switch
    {
        MouseButton.Left => (int)GuiMouseButton.Left,
        MouseButton.Right => (int)GuiMouseButton.Right,
        MouseButton.Middle => (int)GuiMouseButton.Middle,
        _ => (int)button,
    };

    private static void UpdateModifiers(GuiIO io, Mods mods)
    {
        io.AddKeyEvent(GuiKey.ModCtrl, (mods & Mods.Control) != 0);
        io.AddKeyEvent(GuiKey.ModShift, (mods & Mods.Shift) != 0);
        io.AddKeyEvent(GuiKey.ModAlt, (mods & Mods.Alt) != 0);
        io.AddKeyEvent(GuiKey.ModSuper, (mods & Mods.Super) != 0);
    }

    private void UpdateMouseCursor(GuiIO io)
    {
        if ((io.ConfigFlags & GuiConfigFlags.NoMouseCursorChange) != 0 || (io.BackendFlags & GuiBackendFlags.HasMouseCursors) == 0)
            return;
        var cursor = _context.MouseCursor;
        var hide = io.MouseDrawCursor || cursor == GuiMouseCursor.None;
        var shown = true;
        if (hide != _cursorHidden)
        {
            shown = TryPlatform((_window, hide), static asked => asked.Item1.CursorMode = asked.Item2 ? CursorMode.Hidden : CursorMode.Normal);
            _cursorHidden = hide;
        }

        if (shown && !hide && cursor != _shownCursor)
        {
            shown = TryPlatform((_window, cursor), static asked => asked.Item1.CursorShape = ToCursorShape(asked.Item2));
            _shownCursor = cursor;
        }

        if (!shown)
            io.BackendFlags &= ~GuiBackendFlags.HasMouseCursors;
    }

    /// <summary>Asks the window for something it may not have, such as cursors on a phone: false when it has not. What
    /// it asks with is handed in, so a frame makes no closure.</summary>
    private static bool TryPlatform<TAsked>(TAsked asked, Action<TAsked> ask)
    {
        try
        {
            ask(asked);
            return true;
        }
        catch (PlatformException)
        {
            return false;
        }
    }

    private void UpdateGamepad(GuiIO io)
    {
        if ((io.ConfigFlags & GuiConfigFlags.NavEnableGamepad) == 0)
            return;
        var pads = _platform.Gamepads;
        var index = 0;
        while (index < pads.Length && !(pads[index].Connected && pads[index].Mapped))
            ++index;
        if (index == pads.Length)
        {
            io.BackendFlags &= ~GuiBackendFlags.HasGamepad;
            return;
        }

        io.BackendFlags |= GuiBackendFlags.HasGamepad;
        ref readonly var pad = ref pads[index];
        Button(io, pad, GuiKey.GamepadStart, GamepadButton.Start);
        Button(io, pad, GuiKey.GamepadBack, GamepadButton.Back);
        Button(io, pad, GuiKey.GamepadFaceLeft, GamepadButton.X);
        Button(io, pad, GuiKey.GamepadFaceRight, GamepadButton.B);
        Button(io, pad, GuiKey.GamepadFaceUp, GamepadButton.Y);
        Button(io, pad, GuiKey.GamepadFaceDown, GamepadButton.A);
        Button(io, pad, GuiKey.GamepadDpadLeft, GamepadButton.DpadLeft);
        Button(io, pad, GuiKey.GamepadDpadRight, GamepadButton.DpadRight);
        Button(io, pad, GuiKey.GamepadDpadUp, GamepadButton.DpadUp);
        Button(io, pad, GuiKey.GamepadDpadDown, GamepadButton.DpadDown);
        Button(io, pad, GuiKey.GamepadL1, GamepadButton.LeftBumper);
        Button(io, pad, GuiKey.GamepadR1, GamepadButton.RightBumper);
        Button(io, pad, GuiKey.GamepadL3, GamepadButton.LeftThumb);
        Button(io, pad, GuiKey.GamepadR3, GamepadButton.RightThumb);
        Trigger(io, GuiKey.GamepadL2, pad.Axis(GamepadAxis.LeftTrigger));
        Trigger(io, GuiKey.GamepadR2, pad.Axis(GamepadAxis.RightTrigger));
        Stick(io, GuiKey.GamepadLStickLeft, GuiKey.GamepadLStickRight, pad.Axis(GamepadAxis.LeftX));
        Stick(io, GuiKey.GamepadLStickUp, GuiKey.GamepadLStickDown, pad.Axis(GamepadAxis.LeftY));
        Stick(io, GuiKey.GamepadRStickLeft, GuiKey.GamepadRStickRight, pad.Axis(GamepadAxis.RightX));
        Stick(io, GuiKey.GamepadRStickUp, GuiKey.GamepadRStickDown, pad.Axis(GamepadAxis.RightY));
    }

    private static void Button(GuiIO io, in Gamepad pad, GuiKey key, GamepadButton button) => io.AddKeyEvent(key, pad.Button(button));

    private static void Trigger(GuiIO io, GuiKey key, float value) => io.AddKeyAnalogEvent(key, value > TriggerPressThreshold, value);

    private static void Stick(GuiIO io, GuiKey negative, GuiKey positive, float value)
    {
        var amount = Library.AxisDeadzone(value, StickDeadZone);
        io.AddKeyAnalogEvent(negative, -amount > StickPressThreshold, float.Max(-amount, 0));
        io.AddKeyAnalogEvent(positive, amount > StickPressThreshold, float.Max(amount, 0));
    }

    private void SetImeData(GuiPlatformImeData data)
    {
        if (data.WantVisible != _imeData.WantVisible)
            TryPlatform((_window, data.WantVisible), static asked => asked.Item1.TextInput = asked.Item2);
        if (data.WantVisible && (data.InputPos != _imeData.InputPos || data.InputLineHeight != _imeData.InputLineHeight))
            TryPlatform((_window, data.InputPos, data.InputLineHeight),
                static asked => asked.Item1.SetTextInputArea((int)asked.Item2.X, (int)asked.Item2.Y, 1, (uint)float.Max(asked.Item3, 1)));
        _imeData = data;
    }
}
