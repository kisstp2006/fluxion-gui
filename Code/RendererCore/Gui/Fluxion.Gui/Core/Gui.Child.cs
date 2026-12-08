// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    private const string ChildActivationId = "##Child";

    /// <summary>
    /// Begins a scrollable region inside the current window; a size component of 0 uses the remaining space, below 0 leaves that much space.
    /// Returns false when the region is not visible; always call <see cref="EndChild"/>.
    /// </summary>
    public static bool BeginChild(string strId, Vector2 size = default, bool border = false, GuiWindowFlags flags = GuiWindowFlags.None) =>
        BeginChildEx(strId, CurrentWindow.GetID(strId), size, border, flags);

    /// <summary>Begins a child region with an id from <see cref="GetID(string)"/>.</summary>
    public static bool BeginChild(uint id, Vector2 size = default, bool border = false, GuiWindowFlags flags = GuiWindowFlags.None) =>
        BeginChildEx(string.Empty, id, size, border, flags);

    /// <summary>Ends the region of the last <see cref="BeginChild(string, Vector2, bool, GuiWindowFlags)"/>.</summary>
    public static void EndChild()
    {
        var context = Context;
        var window = context.CurrentWindow!;
        if ((window.Flags & GuiWindowFlags.ChildWindow) == 0 || context.CurrentWindowStack.Count <= 1)
            return;
        var size = window.Size;
        var navigable = window.NavLayersActiveMask != 0 || window.ScrollMax.Y > 0;
        EndCore(context);
        var parent = context.CurrentWindow!;
        var rect = new GuiRect(parent.DC.CursorPos, parent.DC.CursorPos + size);
        ItemSize(size);
        ItemAdd(rect, window.ID, navigable ? GuiItemFlags.None : GuiItemFlags.NoNav);
        if (context.HoveredWindow is { } hovered && hovered.IsChildOf(window))
            context.LastItemStatus |= GuiItemStatusFlags.HoveredRect;
    }

    internal static bool BeginChildEx(string name, uint id, Vector2 size, bool border, GuiWindowFlags flags)
    {
        var context = Context;
        var parent = context.CurrentWindow!;
        flags |= GuiWindowFlags.NoTitleBar | GuiWindowFlags.NoResize | GuiWindowFlags.ChildWindow | (parent.Flags & GuiWindowFlags.NoMove);
        var childSize = CalcChildSize(size);
        SetNextWindowSize(childSize);
        if (!context.WindowsById.TryGetValue(id, out var existing))
        {
            var windowName = GetChildWindowName(context, parent, name, id);
            existing = CreateWindow(context, windowName, id);
            existing.HiddenFrames = 0;
        }

        existing.ChildHasBorder = border;
        var open = true;
        var visible = BeginCore(existing.Name, id, false, ref open, flags);
        var activationId = HashString(ChildActivationId, id);
        if (context.ActiveId == activationId)
            ClearActiveID();
        if (context.NavActivateId == id && (existing.NavLayersActiveMask != 0 || existing.ScrollMax.Y > 0))
        {
            FocusWindow(existing);
            NavInitWindow(context, existing, false);
            SetActiveID(activationId, existing);
            context.ActiveIdSource = context.NavInputSource;
        }

        return visible;
    }

    private static string GetChildWindowName(GuiContext context, GuiWindow parent, string name, uint id)
    {
        if (context.PopupNames.TryGetValue(id, out var cached))
            return cached;
        var text = $"{parent.Name}/{(name.Length > 0 ? name : "##child")}_{id:X8}";
        context.PopupNames[id] = text;
        return text;
    }
}
