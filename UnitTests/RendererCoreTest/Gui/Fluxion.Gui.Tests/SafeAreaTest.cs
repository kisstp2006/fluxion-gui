// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class SafeAreaTest
{
    private static readonly GuiSafeAreaInsets s_insets = new(10, 30, 20, 40);

    internal static void SafeArea() => UITestContext.Run(static ui =>
    {
        ui.IO.SafeAreaInsets = s_insets;
        Vector2 barPosition = default, barSize = default;
        ui.Build = () =>
        {
            if (Gui.BeginMainMenuBar())
            {
                (barPosition, barSize) = (Gui.GetWindowPos(), Gui.GetWindowSize());
                Gui.EndMainMenuBar();
            }
        };
        ui.Frames(3);
        Test.Float(barPosition.X, s_insets.Left, 0.5);
        Test.Float(barPosition.Y, s_insets.Top, 0.5);
        Test.Float(barSize.X, UITestContext.Width - s_insets.Left - s_insets.Right, 0.5);

        ui.IO.DisplaySize = new Vector2(UITestContext.Height, UITestContext.Width);
        ui.Frames(3);
        Test.Float(barSize.X, UITestContext.Height - s_insets.Left - s_insets.Right, 0.5);
    });
}
