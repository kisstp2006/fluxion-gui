// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

/// <summary>A UI context without renderer for the logic tests: frames with a fixed time step and simulated mouse and keyboard input.</summary>
internal sealed class UITestContext : IDisposable
{
    public const float Width = 800;
    public const float Height = 600;
    public const float TimeStep = 1.0f / 60;

    private readonly GuiContext? _previous;

    public UITestContext()
    {
        _previous = Gui.GetCurrentContext();
        Context = Gui.CreateContext();
        Gui.SetCurrentContext(Context);
        IO.DisplaySize = new Vector2(Width, Height);
        IO.DeltaTime = TimeStep;
        IO.ConfigInputTextCursorBlink = false;
    }

    public GuiContext Context { get; }

    public GuiIO IO => Context.IO;

    public Action Build { get; set; } = static () => { };

    public static void Run(Action<UITestContext> test)
    {
        using var context = new UITestContext();
        test(context);
    }

    public void Frame()
    {
        Gui.NewFrame();
        Build();
        Gui.Render();
    }

    public void Frames(int count)
    {
        for (var index = 0; index < count; ++index)
            Frame();
    }

    public void MoveMouse(Vector2 position)
    {
        IO.AddMousePosEvent(position.X, position.Y);
        Frame();
    }

    public void MouseButton(bool down, GuiMouseButton button = GuiMouseButton.Left)
    {
        IO.AddMouseButtonEvent((int)button, down);
        Frame();
    }

    public void Click(Vector2 position, GuiMouseButton button = GuiMouseButton.Left)
    {
        MoveMouse(position);
        MouseButton(true, button);
        MouseButton(false, button);
    }

    public void DoubleClick(Vector2 position)
    {
        MoveMouse(position);
        MouseButton(true);
        MouseButton(false);
        MouseButton(true);
        MouseButton(false);
    }

    public void Drag(Vector2 from, Vector2 to, int steps = 4)
    {
        MoveMouse(from);
        MouseButton(true);
        for (var index = 1; index <= steps; ++index)
            MoveMouse(from + ((to - from) * ((float)index / steps)));
        MouseButton(false);
    }

    public void Key(GuiKey key, bool ctrl = false, bool shift = false)
    {
        IO.AddKeyEvent(GuiKey.LeftCtrl, ctrl);
        IO.AddKeyEvent(GuiKey.LeftShift, shift);
        IO.AddKeyEvent(key, true);
        Frame();
        IO.AddKeyEvent(key, false);
        IO.AddKeyEvent(GuiKey.LeftCtrl, false);
        IO.AddKeyEvent(GuiKey.LeftShift, false);
        Frame();
    }

    public void Type(string text)
    {
        IO.AddInputCharacters(text);
        Frame();
    }

    public void Dispose()
    {
        Gui.DestroyContext(Context);
        Gui.SetCurrentContext(_previous);
    }
}
