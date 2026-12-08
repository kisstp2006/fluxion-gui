// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class GuiDemo
{
    private const float ChildHeight = 110;
    private const int ChildLines = 30;
    private const float GroupButtonWidth = 80;
    private const int TreeChildren = 3;
    private const float DrawingHeight = 60;
    private const float DrawingRadius = 20;
    private const float DrawingSpacing = 50;
    private const float DrawingThickness = 3;
    private const float DrawingRounding = 5;
    private const float DrawingWidth = DrawingSpacing * 4;
    private const float TriangleX = DrawingSpacing * 2;
    private const float BezierX = DrawingSpacing * 3;

    private static readonly Vector4 s_drawingRed = GuiColor.FromBytes(230, 80, 70);
    private static readonly Vector4 s_drawingGreen = GuiColor.FromBytes(90, 200, 110);
    private static readonly Vector4 s_drawingBlue = GuiColor.FromBytes(80, 150, 240);

    private static readonly string[] s_treeLineNames = ["No lines", "Full lines", "Lines to nodes"];
    private static readonly GuiTreeNodeFlags[] s_treeLineModes = [GuiTreeNodeFlags.DrawLinesNone, GuiTreeNodeFlags.DrawLinesFull, GuiTreeNodeFlags.DrawLinesToNodes];

    private static bool s_selectedNode;
    private static int s_treeLines;
    private static bool s_headerVisible = true;
    private static int s_popupChoice = -1;
    private static bool s_popupCheck;

    private static void ShowLayout()
    {
        Gui.Text("Same line:");
        Gui.SameLine();
        Gui.Button("A");
        Gui.SameLine();
        Gui.Button("B");
        Gui.SameLine(0, 0);
        Gui.Button("C");
        Gui.BeginGroup();
        Gui.Button("Group", new Vector2(GroupButtonWidth, 0));
        Gui.Button("of two", new Vector2(GroupButtonWidth, 0));
        Gui.EndGroup();
        Gui.SameLine();
        Gui.Text("next to the group");
        Gui.Indent();
        Gui.Text("Indented");
        Gui.Unindent();
        Gui.Separator();
        if (Gui.BeginChild("scrolling", new Vector2(0, ChildHeight), true))
        {
            for (var index = 0; index < ChildLines; ++index)
                Gui.Text($"Line {index} of a child window that scrolls");
        }

        Gui.EndChild();
        var drawList = Gui.GetWindowDrawList();
        var origin = Gui.GetCursorScreenPos();
        Gui.Dummy(new Vector2(DrawingWidth, DrawingHeight));
        var center = origin + new Vector2(DrawingRadius + 2, DrawingHeight / 2);
        drawList.AddCircleFilled(center, DrawingRadius, Gui.GetColorU32(s_drawingRed));
        drawList.AddRect(center + new Vector2(DrawingSpacing - DrawingRadius, -DrawingRadius), center + new Vector2(DrawingSpacing + DrawingRadius, DrawingRadius), Gui.GetColorU32(s_drawingGreen), DrawingRounding, GuiDrawFlags.None, DrawingThickness);
        drawList.AddTriangleFilled(center + new Vector2(TriangleX - DrawingRadius, DrawingRadius), center + new Vector2(TriangleX, -DrawingRadius), center + new Vector2(TriangleX + DrawingRadius, DrawingRadius), Gui.GetColorU32(s_drawingBlue));
        drawList.AddBezierCubic(center + new Vector2(BezierX - DrawingRadius, DrawingRadius), center + new Vector2(BezierX, -DrawingRadius * 2),
            center + new Vector2(BezierX, DrawingRadius * 2), center + new Vector2(BezierX + DrawingRadius, -DrawingRadius), Gui.GetColorU32(GuiCol.Text), 2);
    }

    private static void ShowTrees()
    {
        if (Gui.Combo("Tree lines", ref s_treeLines, s_treeLineNames))
            Gui.GetStyle().TreeLinesFlags = s_treeLineModes[s_treeLines];
        if (Gui.TreeNode("Tree node"))
        {
            for (var index = 0; index < TreeChildren; ++index)
            {
                Gui.PushID(index);
                if (Gui.TreeNode("Child"))
                {
                    Gui.Text($"Content of child {index}");
                    Gui.TreePop();
                }

                Gui.PopID();
            }

            Gui.TreePop();
        }

        var flags = GuiTreeNodeFlags.OpenOnArrow | (s_selectedNode ? GuiTreeNodeFlags.Selected : GuiTreeNodeFlags.None);
        if (Gui.TreeNodeEx("Selectable node, opens on the arrow", flags))
        {
            Gui.BulletText("Leaf content");
            Gui.TreePop();
        }

        if (Gui.IsItemClicked() && !Gui.IsItemToggledOpen())
            s_selectedNode = !s_selectedNode;
        Gui.TreeNodeEx("Leaf", GuiTreeNodeFlags.Leaf | GuiTreeNodeFlags.NoTreePushOnOpen);
        if (Gui.CollapsingHeader("Header with close button", ref s_headerVisible))
            Gui.Text("The header hides when its close button is clicked.");
    }

    private static void ShowPopups()
    {
        if (Gui.Button("Open popup"))
            Gui.OpenPopup("choice");
        Gui.SameLine();
        Gui.Text(s_popupChoice >= 0 ? s_comboItems[s_popupChoice] : "<none>");
        if (Gui.BeginPopup("choice"))
        {
            Gui.Text("Pick one");
            Gui.Separator();
            for (var index = 0; index < s_comboItems.Length; ++index)
            {
                if (Gui.Selectable(s_comboItems[index], index == s_popupChoice))
                    s_popupChoice = index;
            }

            Gui.EndPopup();
        }

        if (Gui.Button("Open modal"))
            Gui.OpenPopup("Delete?");
        if (Gui.BeginPopupModal("Delete?", GuiWindowFlags.AlwaysAutoResize))
        {
            Gui.Text("All files will be deleted.");
            Gui.Checkbox("Do not ask again", ref s_popupCheck);
            if (Gui.Button("OK", new Vector2(GroupButtonWidth, 0)))
                Gui.CloseCurrentPopup();
            Gui.SameLine();
            if (Gui.Button("Cancel", new Vector2(GroupButtonWidth, 0)))
                Gui.CloseCurrentPopup();
            Gui.EndPopup();
        }

        Gui.Button("Hover or right click me");
        if (Gui.IsItemHovered())
            Gui.SetTooltip("A tooltip");
        if (Gui.BeginPopupContextItem())
        {
            if (Gui.MenuItem("Copy", "Ctrl+C"))
                s_clicks = 0;
            Gui.MenuItem("Paste", "Ctrl+V", false, false);
            Gui.EndPopup();
        }
    }
}
