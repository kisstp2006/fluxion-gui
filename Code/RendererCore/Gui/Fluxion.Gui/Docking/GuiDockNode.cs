// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// A node of a dock tree: a leaf holds docked windows as tabs, a split node divides its area between two child nodes. The root of a tree is either a dock
/// space inside a window, see <see cref="Gui.DockSpace"/>, or a floating node in a host window of its own.
/// </summary>
internal sealed class GuiDockNode : IDisposable
{
    public GuiDockNode(uint id) => Id = id;

    public uint Id { get; }

    public GuiList<GuiWindow> Windows { get; } = new();

    public GuiDockNode? Parent;
    public GuiDockNode? First;
    public GuiDockNode? Second;
    public GuiDockSplit Split;
    public float SplitRatio = Gui.Half;
    public uint SelectedTabId;
    public Vector2 Pos;
    public Vector2 Size;
    public bool IsDockSpace;
    public bool IsCentralNode;
    public GuiDockNodeFlags Flags;
    public GuiWindow? HostWindow;
    public uint HostWindowId;
    public string? HostName;
    public int LastFrameActive = -1;
    public int LastFrameAlive = -1;
    public float TabBarHeight;
    public bool IsFocused;

    public bool IsLeaf => First is null;

    public GuiDockNode Root
    {
        get
        {
            var node = this;
            while (node.Parent is not null)
                node = node.Parent;
            return node;
        }
    }

    public GuiRect Rect => new(Pos, Pos + Size);

    public bool IsVisibleTab(GuiWindow window, int frame) => window.LastFrameActive >= frame - 1;

    public int CountVisibleWindows(int frame)
    {
        var count = 0;
        foreach (var window in Windows)
            count += IsVisibleTab(window, frame) ? 1 : 0;
        return count;
    }

    public int CountVisibleWindowsInTree(int frame) => CountVisibleWindows(frame) + (First?.CountVisibleWindowsInTree(frame) ?? 0) + (Second?.CountVisibleWindowsInTree(frame) ?? 0);

    public int CountWindowsInTree() => Windows.Count + (First?.CountWindowsInTree() ?? 0) + (Second?.CountWindowsInTree() ?? 0);

    public void Dispose() => Windows.Dispose();
}
