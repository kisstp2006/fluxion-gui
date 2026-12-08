// SPDX-License-Identifier: BSD-2-Clause
using System.Text;

namespace Fluxion.Gui;

public static partial class Gui
{
    // The routing scores: the lowest score of a frame gets the chord in the next frame.
    private const int RoutingScoreOverActive = 0;
    private const int RoutingScoreActiveItem = 1;
    private const int RoutingScoreOverFocused = 2;
    private const int RoutingScoreFocusedFirst = 3;
    private const int RoutingScoreGlobal = 254;
    private const int RoutingScoreNone = 255;
    private const int MaxFocusRouteDepth = RoutingScoreGlobal - RoutingScoreFocusedFirst;
    private const GuiInputFlags RouteTypeMask = GuiInputFlags.RouteActive | GuiInputFlags.RouteFocused | GuiInputFlags.RouteGlobal | GuiInputFlags.RouteAlways;
    private const char ChordSeparator = '+';
    private const string UnknownKeyName = "Unknown";

    private static string[]? s_keyNames;

    /// <summary>
    /// True when the key chord, as in <c>GuiKey.ModCtrl | GuiKey.S</c>, was pressed with exactly its modifiers and the current window gets it: by
    /// default when it or one of its child windows has the focus, see <see cref="GuiInputFlags"/>. Every window that wants a chord asks for it in
    /// each frame and the best one gets it in the next frame. While a text field is active it keeps the chords that type characters and the ones
    /// it reads itself, such as Ctrl+C.
    /// </summary>
    public static bool Shortcut(GuiKey keyChord, GuiInputFlags flags = GuiInputFlags.None) => Shortcut(Context, keyChord, flags, 0);

    /// <summary>
    /// Gives the next item a key chord that activates it as if it was clicked, through the same routing as <see cref="Shortcut"/>: a button is
    /// pressed, a check box toggles and a text field starts typing. With <see cref="GuiInputFlags.Tooltip"/> the chord is shown over the item.
    /// </summary>
    public static void SetNextItemShortcut(GuiKey keyChord, GuiInputFlags flags = GuiInputFlags.None)
    {
        ref var next = ref Context.NextItemData;
        next.Shortcut = keyChord;
        next.ShortcutFlags = flags;
    }

    /// <summary>True when the key chord was pressed in this frame with exactly its modifiers held, in any window; <see cref="Shortcut"/> also routes it.</summary>
    public static bool IsKeyChordPressed(GuiKey keyChord) => IsKeyChordPressed(Context, keyChord, GuiInputFlags.None);

    /// <summary>The name of a key, as in "A", "F1" or "Ctrl".</summary>
    public static string GetKeyName(GuiKey key)
    {
        var names = s_keyNames ??= CreateKeyNames();
        if (key.IsNamed() || key == GuiKey.None)
            return names[(int)key];
        return key switch
        {
            GuiKey.ModCtrl => "Ctrl",
            GuiKey.ModShift => "Shift",
            GuiKey.ModAlt => "Alt",
            GuiKey.ModSuper => "Super",
            _ => UnknownKeyName,
        };
    }

    /// <summary>The name of a key chord, as in "Ctrl+Shift+S"; made once per chord and kept, so a menu can show it in every frame.</summary>
    public static string GetKeyChordName(GuiKey keyChord)
    {
        keyChord = FixupKeyChord(keyChord);
        ref var name = ref Context.KeyChordNames.FindOrAdd(keyChord, out var existed);
        if (existed)
            return name;
        var builder = new StringBuilder();
        foreach (var modifier in (ReadOnlySpan<GuiKey>)[GuiKey.ModCtrl, GuiKey.ModShift, GuiKey.ModAlt, GuiKey.ModSuper])
        {
            if ((keyChord & modifier) != 0)
                builder.Append(GetKeyName(modifier)).Append(ChordSeparator);
        }

        var key = keyChord & ~GuiKey.ModMask;
        if (key != GuiKey.None)
            builder.Append(GetKeyName(key));
        else if (builder.Length > 0)
            builder.Length--;
        name = builder.ToString();
        return name;
    }

    internal static bool Shortcut(GuiContext context, GuiKey keyChord, GuiInputFlags flags, uint ownerId)
    {
        if ((flags & RouteTypeMask) == 0)
            flags |= GuiInputFlags.RouteFocused;
        var window = context.CurrentWindow!;
        if (ownerId == 0)
            ownerId = window.ID;
        if (context.DisabledStackSize > 0)
            return false;
        if (!SetShortcutRouting(context, window, keyChord, flags, ownerId))
            return false;
        return IsKeyChordPressed(context, keyChord, flags);
    }

    /// <summary>True when a shortcut got <paramref name="key"/> with the modifiers held now, so that navigation leaves the key to it.</summary>
    internal static bool IsKeyOwnedByShortcut(GuiContext context, GuiKey key)
    {
        if (context.KeyRoutingIndex.IsEmpty)
            return false;
        var keyChord = FixupKeyChord(key | context.IO.KeyMods);
        return context.KeyRoutingIndex.TryGetValue(keyChord, out var index) && context.KeyRoutingTable[index].Current != 0;
    }

    /// <summary>Asks for the chord for the next frame and tells whether <paramref name="ownerId"/> got it in this frame.</summary>
    private static bool SetShortcutRouting(GuiContext context, GuiWindow window, GuiKey keyChord, GuiInputFlags flags, uint ownerId)
    {
        keyChord = FixupKeyChord(keyChord);
        if ((flags & GuiInputFlags.RouteUnlessBgFocused) != 0 && context.NavWindow is null)
            return false;
        if ((flags & GuiInputFlags.RouteAlways) != 0)
            return true;
        if (context.ActiveId != 0 && context.ActiveId != ownerId)
        {
            if ((flags & GuiInputFlags.RouteActive) != 0)
                return false;
            if (context.ActiveIdUsingKeyboard && IsKeyChordPotentiallyCharInput(keyChord))
                return false;
            if ((flags & GuiInputFlags.RouteOverActive) == 0 && context.ActiveIdUsingKeyboard && IsKeyChordReadByTextField(context, keyChord))
                return false;
        }

        var scope = (flags & GuiInputFlags.RouteFromRootWindow) != 0 ? window.RootWindow : window;
        var score = CalcRoutingScore(context, scope, ownerId, flags);
        if (score == RoutingScoreNone)
            return false;
        ref var routing = ref GetKeyRoutingData(context, keyChord);
        if (score < routing.NextScore)
            (routing.Next, routing.NextScore) = (ownerId, score);
        return routing.Current == ownerId;
    }

    private static int CalcRoutingScore(GuiContext context, GuiWindow scope, uint ownerId, GuiInputFlags flags)
    {
        if ((flags & GuiInputFlags.RouteFocused) != 0)
        {
            if (ownerId != 0 && context.ActiveId == ownerId)
                return RoutingScoreActiveItem;
            var depth = 0;
            for (var window = context.NavWindow; window is not null && depth < MaxFocusRouteDepth; window = GetFocusRouteParent(window), ++depth)
            {
                if (window == scope)
                    return RoutingScoreFocusedFirst + depth;
            }

            return RoutingScoreNone;
        }

        if ((flags & GuiInputFlags.RouteActive) != 0)
            return ownerId != 0 && context.ActiveId == ownerId ? RoutingScoreActiveItem : RoutingScoreNone;
        if ((flags & GuiInputFlags.RouteOverActive) != 0)
            return RoutingScoreOverActive;
        return (flags & GuiInputFlags.RouteOverFocused) != 0 ? RoutingScoreOverFocused : RoutingScoreGlobal;
    }

    /// <summary>A child window passes the chords it does not take on to its parent window.</summary>
    private static GuiWindow? GetFocusRouteParent(GuiWindow window) => (window.Flags & GuiWindowFlags.ChildWindow) != 0 ? window.ParentWindow : null;

    private static ref GuiKeyRoutingData GetKeyRoutingData(GuiContext context, GuiKey keyChord)
    {
        ref var index = ref context.KeyRoutingIndex.FindOrAdd(keyChord, out var existed);
        if (!existed)
        {
            index = context.KeyRoutingTable.Count;
            context.KeyRoutingTable.Add(new GuiKeyRoutingData { NextScore = RoutingScoreNone });
        }

        return ref context.KeyRoutingTable[index];
    }

    /// <summary>At the start of a frame the best owner of the last frame gets each chord.</summary>
    private static void UpdateKeyRoutingTable(GuiContext context)
    {
        foreach (ref var routing in context.KeyRoutingTable)
        {
            routing.Current = routing.NextScore != RoutingScoreNone ? routing.Next : 0;
            (routing.Next, routing.NextScore) = (0, RoutingScoreNone);
        }
    }

    private static bool IsKeyChordPressed(GuiContext context, GuiKey keyChord, GuiInputFlags flags)
    {
        keyChord = FixupKeyChord(keyChord);
        var modifiers = keyChord & GuiKey.ModMask;
        if (context.IO.KeyMods != modifiers)
            return false;
        var key = keyChord & ~GuiKey.ModMask;
        if (key == GuiKey.None)
            key = ConvertSingleModifierToKey(modifiers);
        if (!key.IsNamed())
            return false;
        var duration = context.KeysDownDuration[(int)key];
        if (duration == 0)
            return true;
        return (flags & GuiInputFlags.Repeat) != 0 && duration > 0 && context.KeysDownModifiers[(int)key] == modifiers
            && IsRepeating(duration, context.KeysDownDurationPrev[(int)key], context.IO.KeyRepeatDelay, context.IO.KeyRepeatRate);
    }

    /// <summary>Adds the modifier of a left or right modifier key, which is held whenever that key is.</summary>
    private static GuiKey FixupKeyChord(GuiKey keyChord) => (keyChord & ~GuiKey.ModMask) switch
    {
        GuiKey.LeftCtrl or GuiKey.RightCtrl => keyChord | GuiKey.ModCtrl,
        GuiKey.LeftShift or GuiKey.RightShift => keyChord | GuiKey.ModShift,
        GuiKey.LeftAlt or GuiKey.RightAlt => keyChord | GuiKey.ModAlt,
        GuiKey.LeftSuper or GuiKey.RightSuper => keyChord | GuiKey.ModSuper,
        _ => keyChord,
    };

    private static GuiKey ConvertSingleModifierToKey(GuiKey modifier) => modifier switch
    {
        GuiKey.ModCtrl => GuiKey.ReservedForModCtrl,
        GuiKey.ModShift => GuiKey.ReservedForModShift,
        GuiKey.ModAlt => GuiKey.ReservedForModAlt,
        GuiKey.ModSuper => GuiKey.ReservedForModSuper,
        _ => GuiKey.None,
    };

    /// <summary>True for a chord that a text field reads as a typed character: a printable key without Ctrl, or with Ctrl and Alt together.</summary>
    private static bool IsKeyChordPotentiallyCharInput(GuiKey keyChord)
    {
        var modifiers = keyChord & GuiKey.ModMask;
        if ((modifiers & GuiKey.ModCtrl) != 0 && (modifiers & GuiKey.ModAlt) == 0)
            return false;
        return (keyChord & ~GuiKey.ModMask) is GuiKey.Space or (>= GuiKey.Digit0 and <= GuiKey.Z) or (>= GuiKey.Apostrophe and <= GuiKey.GraveAccent)
            or (>= GuiKey.Keypad0 and <= GuiKey.KeypadEqual and not GuiKey.KeypadEnter);
    }

    /// <summary>True for a chord that an active text field reads itself: moving, deleting, the clipboard, undo, Enter and Escape.</summary>
    private static bool IsKeyChordReadByTextField(GuiContext context, GuiKey keyChord)
    {
        var modifiers = keyChord & GuiKey.ModMask;
        if ((modifiers & (GuiKey.ModAlt | GuiKey.ModSuper)) != 0)
            return false;
        return (keyChord & ~GuiKey.ModMask) switch
        {
            GuiKey.LeftArrow or GuiKey.RightArrow or GuiKey.UpArrow or GuiKey.DownArrow or GuiKey.Home or GuiKey.End or GuiKey.PageUp or GuiKey.PageDown
                or GuiKey.Delete or GuiKey.Backspace or GuiKey.Insert or GuiKey.Enter or GuiKey.KeypadEnter or GuiKey.Escape => true,
            GuiKey.A or GuiKey.C or GuiKey.V or GuiKey.X or GuiKey.Y or GuiKey.Z => (modifiers & GuiKey.ModCtrl) != 0,
            GuiKey.Tab => context.ActiveIdUsingTab,
            _ => false,
        };
    }

    /// <summary>The shortcut of <see cref="SetNextItemShortcut"/>, read in <see cref="ItemAdd"/>: when the item gets the chord it is activated.</summary>
    private static void ItemHandleShortcut(GuiContext context, uint id)
    {
        var flags = context.NextItemData.ShortcutFlags;
        var keyChord = context.NextItemData.Shortcut;
        if (context.DisabledStackSize > 0)
            return;
        if ((flags & GuiInputFlags.Tooltip) != 0)
        {
            context.LastItemStatus |= GuiItemStatusFlags.HasShortcut;
            context.LastItemShortcut = keyChord;
        }

        if (!Shortcut(context, keyChord, flags & ~GuiInputFlags.Tooltip, id) || context.NavActivateId != 0)
            return;
        context.NavActivateId = context.NavActivateDownId = context.NavActivatePressedId = id;
        context.NavActivateFlags = GuiActivateFlags.PreferInput | GuiActivateFlags.FromShortcut;
    }

    /// <summary>Shows the chord of an item with <see cref="GuiInputFlags.Tooltip"/> while the mouse waits over it.</summary>
    private static void ShowItemShortcutTooltip(GuiContext context, uint id)
    {
        if (id == context.LastItemId && (context.LastItemStatus & GuiItemStatusFlags.HasShortcut) != 0 && context.ActiveId != id
            && IsItemHovered(GuiHoveredFlags.ForTooltip | GuiHoveredFlags.DelayNormal))
            SetTooltip(GetKeyChordName(context.LastItemShortcut));
    }

    private static string[] CreateKeyNames()
    {
        const int digitCount = 10;
        var names = new string[(int)GuiKey.Count];
        for (var key = GuiKey.None; key < GuiKey.Count; ++key)
            names[(int)key] = Enum.GetName(key) ?? UnknownKeyName;
        for (var digit = 0; digit < digitCount; ++digit)
            names[(int)GuiKey.Digit0 + digit] = ((char)('0' + digit)).ToString();
        (names[(int)GuiKey.ReservedForModCtrl], names[(int)GuiKey.ReservedForModShift]) = ("Ctrl", "Shift");
        (names[(int)GuiKey.ReservedForModAlt], names[(int)GuiKey.ReservedForModSuper]) = ("Alt", "Super");
        (names[(int)GuiKey.Delete], names[(int)GuiKey.Escape]) = ("Del", "Esc");
        return names;
    }
}
