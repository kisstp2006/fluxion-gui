// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// Called by an active text field with <see cref="GuiInputTextFlags.CallbackCompletion"/> or <see cref="GuiInputTextFlags.CallbackHistory"/> when such a key
/// is pressed, and in every frame with <see cref="GuiInputTextFlags.CallbackAlways"/>.
/// </summary>
/// <param name="data">What happened and the text of the field, which the callback may change.</param>
public delegate void GuiInputTextCallback(GuiInputTextCallbackData data);
