// SPDX-License-Identifier: BSD-2-Clause
// The platform backend, fed events made up here: a context of Fluxion Platform with no windowing system, and a window number nothing has.
using Fluxion.Platform;

namespace Fluxion.Gui.Tests;

internal static class PlatformTest
{
    private const uint WindowId = 7;
    private const uint OtherWindowId = 8;
    private const uint Smile = 0x1F600;

    internal static void Events()
    {
        using var platform = Context.Create(Fluxion.Platform.Backend.None);
        using var ui = new UITestContext();
        using var backend = new GuiPlatformBackend(platform, new Window(platform, WindowId), ui.Context);
        var io = ui.IO;
        Test.Bool((io.BackendFlags & GuiBackendFlags.HasMouseCursors) != 0 && io.BackendPlatformName is not null);

        Test.Bool(backend.ProcessEvent(KeyEvent(Key.Q, Key.A, KeyAction.Press, Mods.Control)));
        Test.Bool(io.IsKeyDown(GuiKey.A) && !io.IsKeyDown(GuiKey.Q) && io.KeyCtrl && io.KeyMods == GuiKey.ModCtrl);
        backend.ProcessEvent(KeyEvent(Key.Q, Key.A, KeyAction.Repeat, Mods.Control));
        Test.Bool(io.IsKeyDown(GuiKey.A));
        backend.ProcessEvent(KeyEvent(Key.Q, Key.A, KeyAction.Release, Mods.None));
        Test.Bool(!io.IsKeyDown(GuiKey.A) && !io.KeyCtrl);
        backend.ProcessEvent(KeyEvent(Key.Kp5, Key.Unknown, KeyAction.Press, Mods.None));
        Test.Bool(io.IsKeyDown(GuiKey.Keypad5));

        backend.ProcessEvent(new Event { Kind = EventKind.Char, Window = WindowId, Character = new CharData { Codepoint = 'é' } });
        backend.ProcessEvent(new Event { Kind = EventKind.Char, Window = WindowId, Character = new CharData { Codepoint = Smile } });
        Test.String(new string(io.InputQueueCharacters.AsSpan()), "é" + char.ConvertFromUtf32((int)Smile));

        backend.ProcessEvent(new Event { Kind = EventKind.Cursor, Window = WindowId, Cursor = new CursorData { X = 12.5, Y = 30 } });
        Test.Bool(io.MousePos == new Vector2(12.5f, 30));
        backend.ProcessEvent(new Event
        {
            Kind = EventKind.MouseButton,
            Window = WindowId,
            Button = new ButtonData { Button = MouseButton.Right, Action = KeyAction.Press, X = 40, Y = 50, Mods = Mods.Shift },
        });
        Test.Bool(io.MouseDown[(int)GuiMouseButton.Right] && io.MousePos == new Vector2(40, 50) && io.KeyShift);
        backend.ProcessEvent(new Event { Kind = EventKind.Scroll, Window = WindowId, Scroll = new ScrollData { X = 1, Y = -2 } });
        Test.Bool(io.MouseWheelH == 1 && io.MouseWheel == -2 && !io.KeyShift);
        backend.ProcessEvent(new Event { Kind = EventKind.CursorEnter, Window = WindowId, State = new StateData { Value = false } });
        Test.Bool(!Gui.IsMousePosValid(io.MousePos));

        Test.Bool(!backend.ProcessEvent(KeyEvent(Key.B, Key.B, KeyAction.Press, Mods.None, OtherWindowId)));
        Test.Bool(!io.IsKeyDown(GuiKey.B));
        backend.ProcessEvent(KeyEvent(Key.B, Key.B, KeyAction.Press, Mods.None));
        backend.ProcessEvent(new Event { Kind = EventKind.Focus, Window = WindowId, State = new StateData { Value = false } });
        Test.Bool(!io.IsKeyDown(GuiKey.B) && !io.MouseDown[(int)GuiMouseButton.Right] && io.AppFocusLost);

        backend.NewFrame();
        Test.Bool(io.DeltaTime > 0);
    }

    internal static void KeyMap()
    {
        var seen = new HashSet<GuiKey>();
        var keys = Enum.GetValues<Key>();
        foreach (var key in keys)
        {
            var guiKey = GuiPlatformBackend.ToGuiKey(key);
            if (guiKey == GuiKey.None)
                continue;
            Test.Bool(seen.Add(guiKey), $"{key} is {guiKey}, which another key is too");
        }

        Test.Bool(GuiPlatformBackend.ToGuiKey(Key.D7) == GuiKey.Digit7 && GuiPlatformBackend.ToGuiKey(Key.M) == GuiKey.M);
        Test.Bool(GuiPlatformBackend.ToGuiKey(Key.F24) == GuiKey.F24 && GuiPlatformBackend.ToGuiKey(Key.Kp9) == GuiKey.Keypad9);
        Test.Bool(GuiPlatformBackend.ToGuiKey(Key.World1) == GuiKey.None);
        Test.Bool(GuiPlatformBackend.ToCursorShape(GuiMouseCursor.TextInput) == CursorShape.IBeam);
        Test.Bool(GuiPlatformBackend.ToCursorShape(GuiMouseCursor.Hand) == CursorShape.PointingHand);
    }

    private static Event KeyEvent(Key key, Key virtualKey, KeyAction action, Mods mods, uint window = WindowId)
        => new() { Kind = EventKind.Key, Window = window, Key = new KeyData { Key = key, VirtualKey = virtualKey, Action = action, Mods = mods } };
}
