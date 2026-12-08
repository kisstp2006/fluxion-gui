// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Where text is typed, for the input method of the platform: see <see cref="GuiIO.SetPlatformImeDataFn"/>.</summary>
/// <param name="WantVisible">A text field is active, so the input method may show itself.</param>
/// <param name="InputPos">The top left of the caret, in pixels of the display.</param>
/// <param name="InputLineHeight">The height of the line the caret is on.</param>
public readonly record struct GuiPlatformImeData(bool WantVisible, Vector2 InputPos, float InputLineHeight);
