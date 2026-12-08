// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

public static partial class GuiDemo
{
    private const string NamePayload = "DEMO_NAME";
    private const float DropButtonWidth = 90;
    private const int DropColumns = 3;
    private const float MinFontSize = 8;
    private const float MaxFontSize = 48;
    private const float AtlasPreviewWidth = 256;
    private const float CanvasHeight = 70;
    private const float EllipseRadiusX = 30;
    private const float EllipseRadiusY = 14;
    private const float EllipseTurnsPerSecond = 0.8f;
    private const float ShapeSpacing = 75;
    private const float ShapeHalf = 25;
    private const float ImageRounding = 8;
    private const int StarPoints = 5;
    private const float StarInnerRadius = 0.45f;
    private const int BackgroundChannel = 0;
    private const int ForegroundChannel = 1;

    private static readonly string[] s_tabNames = ["Scene", "Assets", "Console", "Profiler", "Shaders", "Audio"];
    private static readonly bool[] s_tabOpen = [true, true, true, true, false, false];
    private static readonly string[] s_dropNames = ["Albedo", "Normal", "Roughness", "Metallic", "Height", "Emission"];
    private static readonly Vector2[] s_starShape = CreateStar();

    private static bool s_tabsReorderable = true;
    private static bool s_tabsListButton = true;
    private static bool s_tabsScroll;
    private static bool s_sceneUnsaved = true;
    private static float s_fontSize = 24;

    private static void ShowTabs()
    {
        Gui.Checkbox("Reorderable", ref s_tabsReorderable);
        Gui.SameLine();
        Gui.Checkbox("List button", ref s_tabsListButton);
        Gui.SameLine();
        Gui.Checkbox("Scroll", ref s_tabsScroll);
        var flags = GuiTabBarFlags.AutoSelectNewTabs | (s_tabsScroll ? GuiTabBarFlags.FittingPolicyScroll : GuiTabBarFlags.FittingPolicyShrink);
        if (s_tabsReorderable)
            flags |= GuiTabBarFlags.Reorderable;
        if (s_tabsListButton)
            flags |= GuiTabBarFlags.TabListPopupButton;
        if (!Gui.BeginTabBar("##tabs", flags))
            return;
        if (Gui.TabItemButton("+", GuiTabItemFlags.Trailing | GuiTabItemFlags.NoTooltip))
        {
            var closed = Array.IndexOf(s_tabOpen, false);
            if (closed >= 0)
                s_tabOpen[closed] = true;
        }

        for (var index = 0; index < s_tabNames.Length; ++index)
        {
            if (!s_tabOpen[index])
                continue;
            var unsaved = index == 0 && s_sceneUnsaved;
            if (!Gui.BeginTabItem(s_tabNames[index], ref s_tabOpen[index], unsaved ? GuiTabItemFlags.UnsavedDocument : GuiTabItemFlags.None))
                continue;
            Gui.Text($"The {s_tabNames[index]} tab. Drag tabs to reorder them, + opens a closed one.");
            if (index == 0)
                Gui.Checkbox("Unsaved changes", ref s_sceneUnsaved);
            Gui.EndTabItem();
        }

        Gui.EndTabBar();
    }

    private static void ShowDragAndDrop()
    {
        Gui.TextDisabled("Drag a name onto another to swap them.");
        for (var index = 0; index < s_dropNames.Length; ++index)
        {
            Gui.PushID(index);
            if (index % DropColumns != 0)
                Gui.SameLine();
            Gui.Button(s_dropNames[index], new Vector2(DropButtonWidth, 0));
            if (Gui.BeginDragDropSource())
            {
                Gui.SetDragDropPayload(NamePayload, index);
                Gui.Text($"Swap {s_dropNames[index]}");
                Gui.EndDragDropSource();
            }

            if (Gui.BeginDragDropTarget())
            {
                if (Gui.AcceptDragDropPayload(NamePayload) is { } payload)
                {
                    var source = payload.Read<int>();
                    (s_dropNames[source], s_dropNames[index]) = (s_dropNames[index], s_dropNames[source]);
                }

                Gui.EndDragDropTarget();
            }

            Gui.PopID();
        }
    }

    private static void ShowFonts()
    {
        var atlas = Gui.GetFont().ContainerAtlas;
        Gui.Text($"{atlas.Fonts.Length} fonts in a {atlas.TexWidth} x {atlas.TexHeight} atlas; glyphs are added when text first uses them.");
        Gui.SliderFloat("Size", ref s_fontSize, MinFontSize, MaxFontSize, "%.0f px");
        Gui.PushFont(null, s_fontSize);
        Gui.Text("Árvíztűrő tükörfúrógép");
        Gui.PopFont();
        if (!Gui.TreeNode("Atlas texture"))
            return;
        var width = float.Min(AtlasPreviewWidth, Gui.GetContentRegionAvail().X);
        Gui.Image(atlas.TextureId, new Vector2(width, width * atlas.TexHeight / atlas.TexWidth));
        Gui.TreePop();
    }

    private static void ShowCustomDrawing()
    {
        var drawList = Gui.GetWindowDrawList();
        var origin = Gui.GetCursorScreenPos();
        Gui.Dummy(new Vector2(ShapeSpacing * 4, CanvasHeight));
        var center = origin + new Vector2(ShapeSpacing * Gui.Half, CanvasHeight * Gui.Half);
        var rotation = (float)(Gui.GetTime() * EllipseTurnsPerSecond * float.Tau);
        drawList.AddEllipseFilled(center, new Vector2(EllipseRadiusX, EllipseRadiusY), Gui.GetColorU32(s_drawingRed), rotation);
        center.X += ShapeSpacing;
        drawList.AddBezierQuadratic(center + new Vector2(-ShapeHalf, ShapeHalf), center + new Vector2(0, -ShapeHalf * 2), center + new Vector2(ShapeHalf, ShapeHalf),
            Gui.GetColorU32(s_drawingGreen), DrawingThickness);
        center.X += ShapeSpacing;
        Span<Vector2> star = stackalloc Vector2[s_starShape.Length];
        for (var index = 0; index < star.Length; ++index)
            star[index] = center + (s_starShape[index] * ShapeHalf);
        drawList.AddConcavePolyFilled(star, Gui.GetColorU32(s_drawingBlue));
        center.X += ShapeSpacing;
        drawList.AddImageRounded(Gui.GetFont().ContainerAtlas.TextureId, center - new Vector2(ShapeHalf), center + new Vector2(ShapeHalf), Vector2.Zero, Vector2.One,
            GuiColor.White, ImageRounding);

        drawList.ChannelsSplit(ForegroundChannel + 1);
        drawList.ChannelsSetCurrent(ForegroundChannel);
        Gui.Text("Drawn first, shown over the frame drawn after it.");
        drawList.ChannelsSetCurrent(BackgroundChannel);
        drawList.AddRectFilled(Gui.GetItemRectMin(), Gui.GetItemRectMax(), Gui.GetColorU32(GuiCol.FrameBgActive), DrawingRounding);
        drawList.ChannelsMerge();
    }

    private static Vector2[] CreateStar()
    {
        var shape = new Vector2[StarPoints * 2];
        for (var index = 0; index < shape.Length; ++index)
        {
            var angle = (index * float.Pi / StarPoints) - (float.Pi * Gui.Half);
            var radius = index % 2 == 0 ? 1 : StarInnerRadius;
            shape[index] = new Vector2(float.Cos(angle), float.Sin(angle)) * radius;
        }

        return shape;
    }
}
