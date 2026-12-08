// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui.Tests;

internal static class DragDropTest
{
    private const string NumberType = "NUMBER";
    private const string TextType = "TEXT";
    private const int Value = 42;

    internal static void Deliver() => UITestContext.Run(static ui =>
    {
        var delivered = -1;
        var deliveredText = string.Empty;
        var previews = 0;
        var sourceActive = false;
        var setAccepted = false;
        GuiRect source = default, target = default, textSource = default, wrongTarget = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.Button("Source");
            source = WidgetTest.LastItem();
            sourceActive = false;
            if (Gui.BeginDragDropSource())
            {
                sourceActive = true;
                setAccepted = Gui.SetDragDropPayload(NumberType, Value);
                Gui.Text("Dragging 42");
                Gui.EndDragDropSource();
            }

            Gui.Button("Text source");
            textSource = WidgetTest.LastItem();
            if (Gui.BeginDragDropSource(GuiDragDropFlags.SourceNoPreviewTooltip))
            {
                Gui.SetDragDropPayload(TextType, "hello".AsSpan());
                Gui.EndDragDropSource();
            }

            Gui.Button("Target", new Vector2(120, 40));
            target = WidgetTest.LastItem();
            if (Gui.BeginDragDropTarget())
            {
                if (Gui.AcceptDragDropPayload(NumberType, GuiDragDropFlags.AcceptBeforeDelivery) is { } payload)
                {
                    if (payload.Delivery)
                        delivered = payload.Read<int>();
                    else
                        ++previews;
                }

                if (Gui.AcceptDragDropPayload(TextType) is { } text)
                    deliveredText = text.Text.ToString();
                Gui.EndDragDropTarget();
            }

            Gui.Button("Only text");
            wrongTarget = WidgetTest.LastItem();
            if (Gui.BeginDragDropTarget())
            {
                if (Gui.AcceptDragDropPayload(TextType) is { } text)
                    deliveredText = "wrong " + text.Text.ToString();
                Gui.EndDragDropTarget();
            }

            Gui.End();
        };
        ui.Frames(2);
        ui.MoveMouse(source.Center);
        ui.MouseButton(true);
        ui.MoveMouse(source.Center + new Vector2(20, 0));
        Test.Bool(sourceActive && Gui.IsDragDropActive());
        Test.Bool(Gui.GetDragDropPayload() is { DataType: NumberType });
        ui.MoveMouse(target.Center);
        ui.MoveMouse(target.Center + new Vector2(1, 0));
        Test.Bool(previews > 0 && setAccepted);
        ui.MouseButton(false);
        Test.Int(delivered, Value);
        ui.Frame();
        Test.Bool(!Gui.IsDragDropActive());

        delivered = -1;
        ui.Drag(source.Center, wrongTarget.Center);
        ui.Frames(2);
        Test.Bool(delivered == -1 && deliveredText.Length == 0 && !Gui.IsDragDropActive());

        ui.Drag(textSource.Center, target.Center);
        Test.String(deliveredText, "hello");
    });

    internal static void HoldToOpen() => UITestContext.Run(static ui =>
    {
        var open = false;
        GuiRect source = default, node = default;
        ui.Build = () =>
        {
            WidgetTest.BeginTestWindow();
            Gui.Button("Source");
            source = WidgetTest.LastItem();
            if (Gui.BeginDragDropSource())
            {
                Gui.SetDragDropPayload(NumberType, Value);
                Gui.EndDragDropSource();
            }

            open = Gui.TreeNode("Folder");
            node = WidgetTest.LastItem();
            if (open)
            {
                Gui.Text("Inside");
                Gui.TreePop();
            }

            Gui.End();
        };
        ui.Frames(2);
        ui.MoveMouse(source.Center);
        ui.MouseButton(true);
        ui.MoveMouse(source.Center + new Vector2(20, 0));
        ui.MoveMouse(node.Center);
        ui.Frames(10);
        Test.Bool(!open);
        ui.Frames(60);
        Test.Bool(open);
        ui.MouseButton(false);
        ui.Frame();
        Test.Bool(open && !Gui.IsDragDropActive());
    });
}
