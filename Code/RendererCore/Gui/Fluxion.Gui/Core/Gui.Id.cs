// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class Gui
{
    /// <summary>Pushes a string into the id stack, so that items with the same label in a loop get different ids.</summary>
    public static void PushID(ReadOnlySpan<char> strId)
    {
        var window = CurrentWindow;
        window.IDStack.Add(HashString(strId, window.IDStack.Last()));
    }

    /// <summary>Pushes an integer into the id stack.</summary>
    public static void PushID(int intId)
    {
        var window = CurrentWindow;
        window.IDStack.Add(HashInt(intId, window.IDStack.Last()));
    }

    /// <summary>Removes the last pushed id.</summary>
    public static void PopID()
    {
        var window = CurrentWindow;
        if (window.IDStack.Count > 1)
            window.IDStack.RemoveLast();
    }

    /// <summary>The id of a label in the current window and id stack, see <see cref="Gui"/> for "##" and "###".</summary>
    public static uint GetID(string strId) => CurrentWindow.GetID(strId);

    /// <summary>The id of a span of characters in the current window and id stack.</summary>
    public static uint GetID(ReadOnlySpan<char> strId) => CurrentWindow.GetID(strId);

    /// <summary>The id of an integer in the current window and id stack.</summary>
    public static uint GetID(int intId) => CurrentWindow.GetID(intId);

    /// <summary>The id of the last item; 0 for items without id such as text.</summary>
    public static uint GetItemID() => Context.LastItemId;
}
