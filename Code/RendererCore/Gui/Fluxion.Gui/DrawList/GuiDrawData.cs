// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>What a UI produced for one frame: the draw lists in the order they are drawn, back to front.</summary>
public sealed class GuiDrawData
{
    /// <summary>True when the lists are complete for the frame.</summary>
    public bool Valid { get; set; }

    /// <summary>The draw lists, back to front.</summary>
    public GuiList<GuiDrawList> CmdLists { get; } = new();

    /// <summary>The number of draw lists.</summary>
    public int CmdListsCount => CmdLists.Count;

    /// <summary>The number of vertices of all lists.</summary>
    public int TotalVtxCount { get; set; }

    /// <summary>The number of indices of all lists.</summary>
    public int TotalIdxCount { get; set; }

    /// <summary>The top left corner of the display, usually 0.</summary>
    public Vector2 DisplayPos { get; set; }

    /// <summary>The size of the display in pixels.</summary>
    public Vector2 DisplaySize { get; set; }

    /// <summary>The pixels of the framebuffer to a pixel of the display, from <see cref="GuiIO.DisplayFramebufferScale"/>.</summary>
    public Vector2 FramebufferScale { get; set; } = Vector2.One;

    /// <summary>The fonts the text was drawn with: the renderer uploads its texture again when its <see cref="GuiFontAtlas.Version"/> changes.</summary>
    public GuiFontAtlas? FontAtlas { get; set; }

    /// <summary>Removes the lists and marks the data as not valid.</summary>
    public void Clear()
    {
        Valid = false;
        CmdLists.Clear();
        TotalVtxCount = 0;
        TotalIdxCount = 0;
    }

    /// <summary>Finishes the frame of the list and adds it when it has commands.</summary>
    public void Add(GuiDrawList list)
    {
        list.FinishFrame();
        if (list.CmdBuffer.IsEmpty)
            return;
        CmdLists.Add(list);
        TotalVtxCount += list.VtxBuffer.Count;
        TotalIdxCount += list.IdxBuffer.Count;
    }
}
