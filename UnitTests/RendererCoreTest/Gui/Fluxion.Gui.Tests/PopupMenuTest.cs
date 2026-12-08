// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class PopupMenuTest
{
    internal static void Popup() => UITestContext.Run(static ui =>
    {
        var popupOpen = false;
        var buttonClicks = 0;
        var close = false;
        GuiRect button = default, other = default, popupItem = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.Button("Open"))
                Gui.OpenPopup("popup");
            button = WidgetTest.LastItem();
            if (Gui.Button("Other"))
                ++buttonClicks;
            other = WidgetTest.LastItem();
            popupOpen = Gui.BeginPopup("popup");
            if (popupOpen)
            {
                Gui.Text("Inside");
                if (Gui.Button("Close") || close)
                    Gui.CloseCurrentPopup();
                popupItem = WidgetTest.LastItem();
                Gui.EndPopup();
            }

            Gui.End();
        };
        ui.Frames(2);
        ui.Click(button.Center);
        ui.Frames(2);
        Test.Bool(popupOpen);
        ui.Click(other.Min + new Vector2(3));
        Test.Bool(!popupOpen);
        Test.Int(buttonClicks, 0);
        ui.Click(other.Min + new Vector2(3));
        Test.Int(buttonClicks, 1);
        ui.Click(button.Center);
        ui.Frames(2);
        Test.Bool(popupOpen);
        ui.Click(popupItem.Center);
        ui.Frame();
        Test.Bool(!popupOpen);
        ui.Click(button.Center);
        ui.Frames(2);
        ui.Key(GuiKey.Escape);
        Test.Bool(!popupOpen);
    });

    internal static void Modal() => UITestContext.Run(static ui =>
    {
        var modalOpen = false;
        var behindClicks = 0;
        var behindHovered = false;
        GuiRect behind = default, ok = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            if (Gui.Button("Behind"))
                ++behindClicks;
            behind = WidgetTest.LastItem();
            behindHovered = Gui.IsItemHovered();
            if (Gui.Button("Open modal"))
                Gui.OpenPopup("Modal");
            modalOpen = Gui.BeginPopupModal("Modal", GuiWindowFlags.AlwaysAutoResize);
            if (modalOpen)
            {
                Gui.Text("Modal content");
                if (Gui.Button("OK"))
                    Gui.CloseCurrentPopup();
                ok = WidgetTest.LastItem();
                Gui.EndPopup();
            }

            Gui.End();
        };
        ui.Frames(2);
        ui.Click(new Vector2(behind.Center.X, behind.Max.Y + Gui.GetFrameHeight()));
        ui.Frames(2);
        Test.Bool(modalOpen);
        ui.Click(behind.Center);
        Test.Bool(modalOpen && behindClicks == 0 && !behindHovered);
        Test.Int(Gui.GetDrawData().CmdListsCount, 3);
        ui.Click(ok.Center);
        ui.Frame();
        Test.Bool(!modalOpen);
        ui.Click(behind.Center);
        Test.Int(behindClicks, 1);
    });

    internal static void ContextMenu() => UITestContext.Run(static ui =>
    {
        var open = false;
        var picked = 0;
        GuiRect target = default, item = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.Button("Target");
            target = WidgetTest.LastItem();
            open = Gui.BeginPopupContextItem();
            if (open)
            {
                if (Gui.MenuItem("Pick"))
                    ++picked;
                item = WidgetTest.LastItem();
                Gui.EndPopup();
            }

            Gui.End();
        };
        ui.Frames(2);
        ui.Click(target.Center, GuiMouseButton.Right);
        ui.Frames(2);
        Test.Bool(open);
        ui.Click(item.Center);
        ui.Frame();
        Test.Int(picked, 1);
        Test.Bool(!open);
    });

    internal static void Menus() => UITestContext.Run(static ui =>
    {
        var fileOpen = false;
        var editOpen = false;
        var recentOpen = false;
        var saved = 0;
        var toggle = false;
        GuiRect fileHeader = default, editHeader = default, saveItem = default, recentItem = default, toggleItem = default;
        ui.Build = () =>
        {
            if (Gui.BeginMainMenuBar())
            {
                fileOpen = Gui.BeginMenu("File");
                fileHeader = WidgetTest.LastItem();
                if (fileOpen)
                {
                    if (Gui.MenuItem("Save", "Ctrl+S"))
                        ++saved;
                    saveItem = WidgetTest.LastItem();
                    recentOpen = Gui.BeginMenu("Recent");
                    recentItem = WidgetTest.LastItem();
                    if (recentOpen)
                    {
                        Gui.MenuItem("a.txt");
                        Gui.EndMenu();
                    }

                    Gui.EndMenu();
                }
                else
                {
                    recentOpen = false;
                }

                editOpen = Gui.BeginMenu("Edit");
                editHeader = WidgetTest.LastItem();
                if (editOpen)
                {
                    Gui.MenuItem("Toggle", null, ref toggle);
                    toggleItem = WidgetTest.LastItem();
                    Gui.EndMenu();
                }

                Gui.EndMainMenuBar();
            }
        };
        ui.Frames(2);
        Test.Float(fileHeader.Min.Y, 0, 1);
        ui.Click(fileHeader.Center);
        ui.Frames(2);
        Test.Bool(fileOpen && !editOpen);
        ui.MoveMouse(editHeader.Center);
        ui.Frames(2);
        Test.Bool(editOpen && !fileOpen);
        ui.Click(toggleItem.Center);
        ui.Frame();
        Test.Bool(toggle && !editOpen);
        ui.Click(fileHeader.Center);
        ui.Frames(2);
        ui.MoveMouse(recentItem.Center);
        ui.Frames(2);
        Test.Bool(fileOpen && recentOpen);
        ui.MoveMouse(saveItem.Center);
        ui.Frames(2);
        Test.Bool(fileOpen && !recentOpen);
        ui.Click(saveItem.Center);
        ui.Frame();
        Test.Int(saved, 1);
        Test.Bool(!fileOpen);
        ui.Click(fileHeader.Center);
        ui.Frames(2);
        ui.Click(fileHeader.Center);
        ui.Frames(2);
        Test.Bool(!fileOpen);
    });

    internal static void Tooltip() => UITestContext.Run(static ui =>
    {
        var rect = default(GuiRect);
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.Button("Hover");
            rect = WidgetTest.LastItem();
            if (Gui.IsItemHovered())
                Gui.SetTooltip("Tip");
            Gui.End();
        };
        ui.Frames(2);
        Test.Int(Gui.GetDrawData().CmdListsCount, 1);
        ui.MoveMouse(rect.Center);
        ui.Frames(2);
        Test.Int(Gui.GetDrawData().CmdListsCount, 2);
        Test.String(Gui.GetDrawData().CmdLists[1].OwnerName, "##Tooltip_00");
    });
}
