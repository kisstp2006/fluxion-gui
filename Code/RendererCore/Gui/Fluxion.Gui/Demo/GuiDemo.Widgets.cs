// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class GuiDemo
{
    private const float ProgressSpeed = 0.25f;
    private const float SliderMax = 4;
    private const int SliderIntMax = 10;
    private const float DragSpeed = 0.05f;
    private const int DragIntMax = 100;
    private const float InputStep = 0.25f;
    private const float InputFastStep = 1;
    private const float MultilineHeightInLines = 5;
    private const float InitialSlider = 1.5f;
    private const int InitialSliderInt = 3;
    private const int InitialDragInt = 42;
    private const float InitialInputFloat = 0.5f;
    private const int InitialInputInt = 7;
    private const int PasswordLength = 64;
    private const int ListBoxLines = 4;

    private static readonly string[] s_comboItems = ["Forward", "Deferred", "Clustered", "Path traced"];
    private static readonly string[] s_listItems = ["Apple", "Banana", "Cherry", "Kiwi", "Mango", "Orange", "Pineapple", "Strawberry", "Watermelon"];

    private static int s_clicks;
    private static bool s_check = true;
    private static int s_radio;
    private static float s_progress;
    private static readonly Vector3 s_initialVector = new(0.1f, 0.5f, 0.9f);
    private static readonly Vector4 s_initialColor3 = GuiColor.FromBytes(230, 120, 40);
    private static readonly Vector4 s_initialColor4 = GuiColor.FromBytes(60, 140, 230, 180);

    private static float s_slider = InitialSlider;
    private static int s_sliderInt = InitialSliderInt;
    private static float s_angle;
    private static Vector3 s_vector = s_initialVector;
    private static float s_drag = 2;
    private static int s_dragInt = InitialDragInt;
    private static float s_inputFloat = InitialInputFloat;
    private static int s_inputInt = InitialInputInt;
    private static int s_combo = 2;
    private static int s_comboZeros;
    private static int s_listItem = 1;
    private static Vector4 s_color3 = s_initialColor3;
    private static Vector4 s_color4 = s_initialColor4;
    private static string s_text = "Hello, Fluxion!";
    private static string s_hintText = string.Empty;
    private static string s_password = "secret";
    private static string s_multiline = "Several lines of text.\nEnter starts a new line,\nCtrl+Enter ends the editing.";

    private static void ShowBasicWidgets()
    {
        if (Gui.Button("Click me"))
            ++s_clicks;
        Gui.SameLine();
        Gui.Text($"clicked {s_clicks} times");
        Gui.SameLine();
        if (Gui.SmallButton("reset"))
            s_clicks = 0;
        Gui.Checkbox("Checkbox", ref s_check);
        Gui.RadioButton("Radio a", ref s_radio, 0);
        Gui.SameLine();
        Gui.RadioButton("Radio b", ref s_radio, 1);
        Gui.SameLine();
        Gui.RadioButton("Radio c", ref s_radio, 2);
        Gui.ArrowButton("##left", GuiDir.Left);
        Gui.SameLine(0, Gui.GetStyle().ItemInnerSpacing.X);
        Gui.ArrowButton("##right", GuiDir.Right);
        Gui.SameLine();
        Gui.Text("Arrow buttons");
        s_progress += Gui.GetIO().DeltaTime * ProgressSpeed;
        if (s_progress > 1)
            s_progress -= 1;
        Gui.ProgressBar(s_progress);
        Gui.Combo("Combo", ref s_combo, s_comboItems);
        Gui.Combo("Zeros", ref s_comboZeros, "Low\0Medium\0High\0Ultra\0");
        Gui.ListBox("List", ref s_listItem, s_listItems, ListBoxLines);
        Gui.ColorEdit3("Color", ref s_color3);
        Gui.ColorEdit4("Vector4 alpha", ref s_color4);
        Gui.BulletText("A bullet point");
        Gui.TextColored(s_color3, "Text in the color above");
        Gui.LabelText("Label", "Value");
        Gui.TextWrapped("This text wraps at the right edge of the window, however wide it is, and continues on the next line.");
    }

    private static void ShowValueWidgets()
    {
        Gui.SliderFloat("Slider", ref s_slider, 0, SliderMax);
        Gui.SliderInt("Slider int", ref s_sliderInt, 0, SliderIntMax);
        Gui.SliderAngle("Angle", ref s_angle);
        Gui.SliderFloat3("Slider vec3", ref s_vector, 0, 1);
        Gui.DragFloat("Drag", ref s_drag, DragSpeed);
        Gui.DragInt("Drag int", ref s_dragInt, 1, 0, DragIntMax, "%d%%");
        Gui.DragFloat3("Drag vec3", ref s_vector, DragSpeed / SliderMax);
        Gui.InputFloat("Input float", ref s_inputFloat, InputStep, InputFastStep, "%.2f");
        Gui.InputInt("Input int", ref s_inputInt);
        Gui.InputFloat3("Input vec3", ref s_vector);
    }

    private static void ShowTextInput()
    {
        Gui.InputText("Text", ref s_text);
        Gui.InputTextWithHint("Hint", "type here", ref s_hintText);
        Gui.InputText("Password", ref s_password, PasswordLength, GuiInputTextFlags.Password);
        Gui.InputTextMultiline("##multiline", ref s_multiline, new Vector2(-1, Gui.GetTextLineHeight() * MultilineHeightInLines));
        Gui.TextDisabled("Tab moves to the next field, Escape reverts the edit.");
    }
}
