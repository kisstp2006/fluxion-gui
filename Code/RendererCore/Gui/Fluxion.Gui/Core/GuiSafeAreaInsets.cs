// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>How far in from each edge of the display other things cover it, such as a phone's status bar or a notch, in pixels.</summary>
public readonly record struct GuiSafeAreaInsets(float Left, float Top, float Right, float Bottom);
