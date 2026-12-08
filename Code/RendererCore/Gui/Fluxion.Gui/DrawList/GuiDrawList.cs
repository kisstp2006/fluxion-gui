// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>
/// The triangles of one window or layer: vertices with positions in pixels, 32 bit indices and the draw commands, each with a clip rectangle
/// and a texture. Shapes are added with the <c>Add</c> functions or with the path functions; clip rectangles and textures form stacks.
/// </summary>
public sealed partial class GuiDrawList : IDisposable
{
    /// <summary>One half, for centers and half sizes.</summary>
    internal const float Half = 0.5f;

    private const float PixelCenter = 0.5f;

    private readonly GuiDrawListSharedData _data;
    private readonly GuiList<Vector4> _clipRectStack = new();
    private readonly GuiList<GuiTextureId> _textureIdStack = new();
    private readonly GuiList<Vector2> _path = new();
    private readonly GuiList<Vector2> _normals = new();
    private Vector4 _currentClipRect;
    private GuiTextureId _currentTextureId;

    /// <summary>Creates an empty draw list that uses the shared data of a context.</summary>
    public GuiDrawList(GuiDrawListSharedData data, string ownerName = "")
    {
        _data = data;
        OwnerName = ownerName;
        ResetForNewFrame();
    }

    /// <summary>The draw commands.</summary>
    public GuiList<GuiDrawCmd> CmdBuffer { get; private set; } = new();

    /// <summary>The indices, three per triangle.</summary>
    public GuiList<uint> IdxBuffer { get; private set; } = new();

    /// <summary>The vertices.</summary>
    public GuiList<GuiDrawVert> VtxBuffer { get; } = new();

    /// <summary>How shapes are drawn.</summary>
    public GuiDrawListFlags Flags { get; set; }

    /// <summary>The name of the window that owns the list, for debugging.</summary>
    public string OwnerName { get; set; }

    /// <summary>The shared data of the context.</summary>
    public GuiDrawListSharedData SharedData => _data;

    /// <summary>The scale of the anti-aliasing fringe; 1 is one pixel.</summary>
    public float FringeScale { get; set; } = 1;

    /// <summary>The number of points of the current path.</summary>
    public int PathCount => _path.Count;

    /// <summary>Removes everything and starts with one command that clips to the whole display.</summary>
    public void ResetForNewFrame()
    {
        CmdBuffer.Clear();
        IdxBuffer.Clear();
        VtxBuffer.Clear();
        _clipRectStack.Clear();
        _textureIdStack.Clear();
        _path.Clear();
        (_channelCount, _channelCurrent) = (1, 0);
        Flags = _data.InitialFlags;
        _currentClipRect = _data.ClipRectFullscreen;
        _currentTextureId = default;
        AddDrawCmd();
    }

    /// <summary>Starts a new draw command with the current clip rectangle and texture, for example to draw custom geometry.</summary>
    public void AddDrawCmd() => CmdBuffer.Add(new GuiDrawCmd { ClipRect = _currentClipRect, TextureId = _currentTextureId, IdxOffset = (uint)IdxBuffer.Count });

    /// <summary>Clips everything that follows to the rectangle; with <paramref name="intersectWithCurrentClipRect"/> also to the current clip rectangle.</summary>
    public void PushClipRect(Vector2 clipRectMin, Vector2 clipRectMax, bool intersectWithCurrentClipRect = false)
    {
        var rect = new Vector4(clipRectMin.X, clipRectMin.Y, clipRectMax.X, clipRectMax.Y);
        if (intersectWithCurrentClipRect)
        {
            var current = _currentClipRect;
            rect = new Vector4(float.Max(rect.X, current.X), float.Max(rect.Y, current.Y), float.Min(rect.Z, current.Z), float.Min(rect.W, current.W));
        }

        rect.Z = float.Max(rect.X, rect.Z);
        rect.W = float.Max(rect.Y, rect.W);
        _clipRectStack.Add(rect);
        _currentClipRect = rect;
        OnChangedHeader();
    }

    /// <summary>Clips to the whole display.</summary>
    public void PushClipRectFullScreen()
    {
        var full = _data.ClipRectFullscreen;
        PushClipRect(new Vector2(full.X, full.Y), new Vector2(full.Z, full.W));
    }

    /// <summary>Restores the clip rectangle before the last <see cref="PushClipRect"/>.</summary>
    public void PopClipRect()
    {
        if (_clipRectStack.IsEmpty)
            return;
        _clipRectStack.RemoveLast();
        _currentClipRect = _clipRectStack.IsEmpty ? _data.ClipRectFullscreen : _clipRectStack.Last();
        OnChangedHeader();
    }

    /// <summary>The top left corner of the current clip rectangle.</summary>
    public Vector2 GetClipRectMin() => new(_currentClipRect.X, _currentClipRect.Y);

    /// <summary>The bottom right corner of the current clip rectangle.</summary>
    public Vector2 GetClipRectMax() => new(_currentClipRect.Z, _currentClipRect.W);

    /// <summary>Draws everything that follows with the texture.</summary>
    public void PushTextureId(GuiTextureId textureId)
    {
        _textureIdStack.Add(textureId);
        _currentTextureId = textureId;
        OnChangedHeader();
    }

    /// <summary>Restores the texture before the last <see cref="PushTextureId"/>.</summary>
    public void PopTextureId()
    {
        if (_textureIdStack.IsEmpty)
            return;
        _textureIdStack.RemoveLast();
        _currentTextureId = _textureIdStack.IsEmpty ? default : _textureIdStack.Last();
        OnChangedHeader();
    }

    /// <summary>Reserves indices and vertices in the current draw command and returns them for writing, with the index of the first vertex.</summary>
    public uint PrimReserve(int indexCount, int vertexCount, out Span<uint> indices, out Span<GuiDrawVert> vertices)
    {
        var firstVertex = VtxBuffer.Count;
        var firstIndex = IdxBuffer.Count;
        VtxBuffer.SetCount(firstVertex + vertexCount);
        IdxBuffer.SetCount(firstIndex + indexCount);
        CmdBuffer.Last().ElemCount += (uint)indexCount;
        vertices = VtxBuffer.AsSpan().Slice(firstVertex, vertexCount);
        indices = IdxBuffer.AsSpan().Slice(firstIndex, indexCount);
        return (uint)firstVertex;
    }

    /// <summary>Gives back the last reserved indices and vertices that were not written.</summary>
    public void PrimUnreserve(int indexCount, int vertexCount)
    {
        if (indexCount == 0 && vertexCount == 0)
            return;
        VtxBuffer.SetCount(VtxBuffer.Count - vertexCount);
        IdxBuffer.SetCount(IdxBuffer.Count - indexCount);
        CmdBuffer.Last().ElemCount -= (uint)indexCount;
    }

    /// <summary>Adds a solid axis aligned rectangle from <paramref name="a"/> to <paramref name="c"/>.</summary>
    public void PrimRect(Vector2 topLeft, Vector2 bottomRight, uint col)
    {
        var uv = _data.TexUvWhitePixel;
        PrimRectUV(topLeft, bottomRight, uv, uv, col);
    }

    /// <summary>Adds a textured axis aligned rectangle.</summary>
    public void PrimRectUV(Vector2 topLeft, Vector2 bottomRight, Vector2 uvTopLeft, Vector2 uvBottomRight, uint col) =>
        PrimQuadUV(topLeft, new Vector2(bottomRight.X, topLeft.Y), bottomRight, new Vector2(topLeft.X, bottomRight.Y), uvTopLeft, new Vector2(uvBottomRight.X, uvTopLeft.Y), uvBottomRight, new Vector2(uvTopLeft.X, uvBottomRight.Y), col);

    /// <summary>Adds a textured quad.</summary>
    public void PrimQuadUV(Vector2 corner1, Vector2 corner2, Vector2 corner3, Vector2 corner4, Vector2 uv1, Vector2 uv2, Vector2 uv3, Vector2 uv4, uint col)
    {
        var first = PrimReserve(QuadIndices, QuadVertices, out var indices, out var vertices);
        vertices[0] = new GuiDrawVert(corner1, uv1, col);
        vertices[1] = new GuiDrawVert(corner2, uv2, col);
        vertices[2] = new GuiDrawVert(corner3, uv3, col);
        vertices[QuadVertices - 1] = new GuiDrawVert(corner4, uv4, col);
        WriteQuad(indices, first, first + 1, first + 2, first + QuadVertices - 1);
    }

    /// <summary>Removes the empty command at the end; the context calls it before the list is rendered.</summary>
    public void FinishFrame()
    {
        if (CmdBuffer.Count > 0 && CmdBuffer.Last().ElemCount == 0 && CmdBuffer.Last().UserCallback is null)
            CmdBuffer.RemoveLast();
    }

    /// <summary>Releases the memory of the list.</summary>
    public void Dispose()
    {
        CmdBuffer.Dispose();
        IdxBuffer.Dispose();
        VtxBuffer.Dispose();
        _clipRectStack.Dispose();
        _textureIdStack.Dispose();
        _path.Dispose();
        _normals.Dispose();
        _triangulation.Dispose();
        foreach (var channel in _channels)
            channel.Dispose();
        _channels.Dispose();
    }

    /// <summary>Writes the six indices of the quad <paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/>, <paramref name="d"/> as two triangles.</summary>
    public static void WriteQuad(Span<uint> indices, uint first, uint second, uint third, uint fourth)
    {
        indices[0] = first;
        indices[1] = second;
        indices[2] = third;
        indices[QuadVertices - 1] = first;
        indices[QuadVertices] = third;
        indices[QuadIndices - 1] = fourth;
    }

    private void OnChangedHeader()
    {
        ref var command = ref CmdBuffer.Last();
        if (command.ElemCount != 0 || command.UserCallback is not null)
        {
            if (command.ClipRect != _currentClipRect || command.TextureId != _currentTextureId)
                AddDrawCmd();
            return;
        }

        command.ClipRect = _currentClipRect;
        command.TextureId = _currentTextureId;
        if (CmdBuffer.Count < 2)
            return;
        var previous = CmdBuffer[CmdBuffer.Count - 2];
        if (previous.ClipRect == _currentClipRect && previous.TextureId == _currentTextureId && previous.IdxOffset + previous.ElemCount == command.IdxOffset && previous.UserCallback is null)
            CmdBuffer.RemoveLast();
    }

    private const int QuadVertices = 4;
    private const int QuadIndices = 6;
}
