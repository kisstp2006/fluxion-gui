// SPDX-License-Identifier: BSD-2-Clause
using System.Runtime.InteropServices;
using Fluxion.Rhi;
using Fluxion.ShaderCompiler;

namespace Fluxion.Gui;

/// <summary>What the renderer's pipeline draws into: the colour format of the target and how many samples it has.</summary>
/// <param name="ColorFormat">The format of the texture or the surface; a plain one, not sRGB, since the colours of the UI are sRGB already.</param>
/// <param name="Samples">The samples of the target; 0 and 1 are one.</param>
public sealed record GuiRhiRendererOptions(Format ColorFormat = Format.Rgba8Unorm, uint Samples = 0);

/// <summary>Where a frame of the UI goes: a texture or a surface, and a colour to clear it to first; none draws over what is there.</summary>
public readonly record struct GuiRhiTarget(Texture Texture = default, Surface Surface = default, Color4? Clear = null);

/// <summary>What the last <see cref="GuiRhiRenderer.Render"/> drew.</summary>
public readonly record struct GuiRhiStats(int DrawCalls, int Vertices, int Indices);

/// <summary>
/// Draws the draw data of Fluxion GUI over Fluxion RHI: one vertex and one index buffer for the frame, a scissor and a texture per command, and
/// the font atlas uploaded when it changes. Images are <see cref="Texture"/>s; <see cref="TextureId"/> names one for <see cref="Gui.Image"/>.
/// </summary>
public sealed class GuiRhiRenderer : IDisposable
{
    private const string ShaderResource = "Fluxion.Gui.Rhi.gui.fxs";
    private const string Label = "fluxion gui";
    private const int InitialVertices = 1 << 14;
    private const int InitialIndices = 1 << 15;
    private const int InitialCommands = 64;
    private const int ColorAttachment = 0;
    private const uint TextureSlot = 0;
    private const uint FrameSlot = 0;

    private readonly Device _device;
    private readonly Fluxion.Rhi.Shader _shader;
    private readonly Pipeline _pipeline;
    private readonly GpuBuffer _frame;
    private readonly Sampler _linearSampler;
    private readonly Sampler _pointSampler;
    private readonly CommandList _commands = new(InitialCommands);
    private GpuBuffer _vertexBuffer;
    private GpuBuffer _indexBuffer;
    private int _vertexCapacity = InitialVertices;
    private int _indexCapacity = InitialIndices;
    private GuiDrawVert[] _vertices = new GuiDrawVert[InitialVertices];
    private uint[] _indices = new uint[InitialIndices];
    private Texture _fontTexture;
    private Texture _retiredFontTexture;
    private GuiFontAtlas? _fontAtlas;
    private int _fontVersion = -1;
    private bool _fontPointFiltering;

    /// <summary>Compiles the shader for the device's backend and makes the pipeline, the buffers and the samplers.</summary>
    public GuiRhiRenderer(Device device, GuiRhiRendererOptions? options = null)
    {
        options ??= new GuiRhiRendererOptions();
        _device = device;
        var module = Compile(device.Backend);
        _shader = CreateShader(device, module);
        _pipeline = device.CreatePipeline(new PipelineSetup
        {
            Shader = _shader,
            Attributes =
            [
                new(0, VertexFormat.Float2, (uint)Marshal.OffsetOf<GuiDrawVert>(nameof(GuiDrawVert.Pos))),
                new(1, VertexFormat.Float2, (uint)Marshal.OffsetOf<GuiDrawVert>(nameof(GuiDrawVert.Uv))),
                new(2, VertexFormat.UByte4Norm, (uint)Marshal.OffsetOf<GuiDrawVert>(nameof(GuiDrawVert.Col))),
            ],
            Buffers = [new(GuiDrawVert.Size)],
            Topology = Topology.Triangles,
            Blend = BlendState.Alpha,
            UniformBlocks = [.. module.Blocks.Select(block => block.Name)],
            Textures = [.. module.Textures.Select(texture => texture.Name)],
            ColorFormats = [options.ColorFormat],
            Samples = options.Samples,
            Label = Label,
        });
        _frame = device.CreateBuffer(BufferKind.Uniform, (nuint)Marshal.SizeOf<Vector4>(), true, Label);
        _vertexBuffer = device.CreateBuffer(BufferKind.Vertex, (nuint)(InitialVertices * GuiDrawVert.Size), true, Label);
        _indexBuffer = device.CreateBuffer(BufferKind.Index, (nuint)(InitialIndices * sizeof(uint)), true, Label);
        _linearSampler = device.CreateSampler(new SamplerDesc { MinFilter = Filter.Linear, MagFilter = Filter.Linear });
        _pointSampler = device.CreateSampler(new SamplerDesc { MinFilter = Filter.Nearest, MagFilter = Filter.Nearest });
    }

    /// <summary>What the last frame drew.</summary>
    public GuiRhiStats Stats { get; private set; }

    /// <summary>The texture of the font atlas, none before the first frame.</summary>
    public Texture FontTexture => _fontTexture;

    /// <summary>The id that <see cref="Gui.Image"/> and the draw lists take for a texture.</summary>
    public static GuiTextureId TextureId(Texture texture) => new(texture.Bits);

    /// <summary>The texture an id names.</summary>
    public static Texture TextureOf(GuiTextureId id) => new(id.Value);

    /// <summary>Destroys the pipeline, the buffers, the samplers and the font texture.</summary>
    public void Dispose()
    {
        if (!_fontTexture.IsNone)
            _device.Destroy(_fontTexture);
        if (_fontAtlas is not null)
            _fontAtlas.TextureId = default;
        _device.Destroy(_pointSampler);
        _device.Destroy(_linearSampler);
        _device.Destroy(_indexBuffer);
        _device.Destroy(_vertexBuffer);
        _device.Destroy(_frame);
        _device.Destroy(_pipeline);
        _device.Destroy(_shader);
    }

    /// <summary>
    /// Uploads the atlas as a texture when it changed since the last upload, and sets its <see cref="GuiFontAtlas.TextureId"/>. <see cref="Render"/>
    /// does it for the atlas of the draw data; call it before the first frame for the first frame's text to name the texture.
    /// </summary>
    public void UpdateFontTexture(GuiFontAtlas atlas)
    {
        if (!atlas.IsBuilt)
            atlas.Build();
        _fontPointFiltering = atlas.PreferPointFiltering;
        if (atlas == _fontAtlas && atlas.Version == _fontVersion && !_fontTexture.IsNone)
            return;
        var (width, height) = ((uint)atlas.TexWidth, (uint)atlas.TexHeight);
        if (!_fontTexture.IsNone && _device.InfoOf(_fontTexture) is var info && info.Width == width && info.Height == height)
        {
            _device.WriteTexture(_fontTexture, atlas.TexPixelsRGBA32);
        }
        else
        {
            if (!_retiredFontTexture.IsNone)
                _device.Destroy(_retiredFontTexture);
            _retiredFontTexture = _fontTexture;
            _fontTexture = _device.CreateTexture(
                new TextureDesc { Width = width, Height = height, Format = Format.Rgba8Unorm, Usage = Usage.Sampled }, atlas.TexPixelsRGBA32, Label);
        }

        if (_fontAtlas is not null && _fontAtlas != atlas)
            _fontAtlas.TextureId = default;
        (_fontAtlas, _fontVersion) = (atlas, atlas.Version);
        atlas.TextureId = TextureId(_fontTexture);
    }

    /// <summary>Draws a frame of the UI into the target, in one pass submitted at once.</summary>
    public void Render(GuiDrawData drawData, in GuiRhiTarget target)
    {
        if (drawData.FontAtlas is { } atlas)
            UpdateFontTexture(atlas);
        var framebufferSize = drawData.DisplaySize * drawData.FramebufferScale;
        var (width, height) = ((uint)float.Max(framebufferSize.X, 0), (uint)float.Max(framebufferSize.Y, 0));
        // Nothing to draw and nothing to clear: no pass at all, so a closed interface costs the GPU nothing.
        if (width == 0 || height == 0 || ((!drawData.Valid || drawData.TotalVtxCount == 0) && target.Clear is null))
        {
            Stats = default;
            return;
        }

        Upload(drawData);
        _commands.Clear();
        var pass = new PassDesc { ColorCount = 1 };
        pass.Colors[ColorAttachment] = new ColorAttachment
        {
            Texture = target.Texture,
            Surface = target.Surface,
            Load = target.Clear is null ? LoadOp.Keep : LoadOp.Clear,
            ClearColor = target.Clear ?? Color4.Black,
        };
        _commands.BeginPass(pass);
        var drawCalls = drawData.Valid && drawData.TotalIdxCount > 0 ? RecordDraws(drawData, width, height) : 0;
        _commands.EndPass();
        _device.Submit(_commands);
        Stats = new GuiRhiStats(drawCalls, drawData.TotalVtxCount, drawData.TotalIdxCount);
    }

    /// <summary>The command list the UI is recorded into, for draw callbacks that record drawing of their own between the UI's triangles.</summary>
    public CommandList CommandList => _commands;

    private void SetRenderState(uint width, uint height)
    {
        _commands.SetViewport(new Viewport(0, 0, width, height));
        _commands.SetPipeline(_pipeline);
        _commands.SetUniformBuffer(FrameSlot, _frame);
        _commands.SetVertexBuffer(0, _vertexBuffer);
        _commands.SetIndexBuffer(_indexBuffer, IndexFormat.U32);
    }

    private int RecordDraws(GuiDrawData drawData, uint width, uint height)
    {
        var displayPos = drawData.DisplayPos;
        var displaySize = drawData.DisplaySize;
        var scale = new Vector2(2, -2) / displaySize;
        Span<Vector4> transform = [new Vector4(scale, -1 - (displayPos.X * scale.X), 1 - (displayPos.Y * scale.Y))];
        _device.UpdateBuffer<Vector4>(_frame, 0, transform);
        SetRenderState(width, height);
        var framebufferScale = drawData.FramebufferScale;
        var bound = ulong.MaxValue;
        var (drawCalls, firstVertex, firstIndex) = (0, 0, 0);
        foreach (var list in drawData.CmdLists)
        {
            foreach (ref readonly var command in list.CmdBuffer.AsSpan())
            {
                if (command.UserCallback is { } callback)
                {
                    if (callback == GuiDrawList.ResetRenderState)
                        SetRenderState(width, height);
                    else
                        callback(list, command);
                    bound = ulong.MaxValue;
                    continue;
                }

                if (command.ElemCount == 0)
                    continue;
                var min = Vector2.Max((new Vector2(command.ClipRect.X, command.ClipRect.Y) - displayPos) * framebufferScale, Vector2.Zero);
                var max = Vector2.Min((new Vector2(command.ClipRect.Z, command.ClipRect.W) - displayPos) * framebufferScale, new Vector2(width, height));
                if (max.X <= min.X || max.Y <= min.Y)
                    continue;
                var texture = command.TextureId.IsValid && command.TextureId.Value != _retiredFontTexture.Bits ? TextureOf(command.TextureId) : _fontTexture;
                if (texture.Bits != bound)
                {
                    var sampler = texture == _fontTexture && _fontPointFiltering ? _pointSampler : _linearSampler;
                    _commands.SetTexture(TextureSlot, texture, sampler);
                    bound = texture.Bits;
                }

                var (left, top) = ((int)min.X, (int)min.Y);
                _commands.SetScissor(new Fluxion.Rhi.Rect(left, top, (uint)((int)float.Ceiling(max.X) - left), (uint)((int)float.Ceiling(max.Y) - top)));
                _commands.DrawIndexed(command.ElemCount, 1, (uint)firstIndex + command.IdxOffset, firstVertex);
                ++drawCalls;
            }

            firstVertex += list.VtxBuffer.Count;
            firstIndex += list.IdxBuffer.Count;
        }

        return drawCalls;
    }

    private void Upload(GuiDrawData drawData)
    {
        var (vertexCount, indexCount) = (drawData.TotalVtxCount, drawData.TotalIdxCount);
        if (indexCount == 0)
            return;
        Grow(ref _vertices, vertexCount);
        Grow(ref _indices, indexCount);
        var (vertexAt, indexAt) = (0, 0);
        foreach (var list in drawData.CmdLists)
        {
            list.VtxBuffer.AsSpan().CopyTo(_vertices.AsSpan(vertexAt));
            list.IdxBuffer.AsSpan().CopyTo(_indices.AsSpan(indexAt));
            vertexAt += list.VtxBuffer.Count;
            indexAt += list.IdxBuffer.Count;
        }

        Reserve(ref _vertexBuffer, ref _vertexCapacity, vertexCount, BufferKind.Vertex, (int)GuiDrawVert.Size);
        Reserve(ref _indexBuffer, ref _indexCapacity, indexCount, BufferKind.Index, sizeof(uint));
        _device.UpdateBuffer<GuiDrawVert>(_vertexBuffer, 0, _vertices.AsSpan(0, vertexCount));
        _device.UpdateBuffer<uint>(_indexBuffer, 0, _indices.AsSpan(0, indexCount));
    }

    private static void Grow<T>(ref T[] array, int wanted)
    {
        if (array.Length < wanted)
            array = new T[System.Numerics.BitOperations.RoundUpToPowerOf2((uint)wanted)];
    }

    private void Reserve(ref GpuBuffer buffer, ref int capacity, int wanted, BufferKind kind, int stride)
    {
        if (wanted <= capacity)
            return;
        var grown = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)wanted);
        var bigger = _device.CreateBuffer(kind, (nuint)(grown * stride), true, Label);
        _device.Destroy(buffer);
        (buffer, capacity) = (bigger, grown);
    }

    internal static CompiledShader Compile(Backend backend)
    {
        using var stream = typeof(GuiRhiRenderer).Assembly.GetManifestResourceStream(ShaderResource)
            ?? throw new InvalidOperationException($"no {ShaderResource} in the assembly");
        using var reader = new StreamReader(stream);
        var compiled = ShaderCompiler.ShaderCompiler.Compile(reader.ReadToEnd(), new ShaderOptions { Targets = TargetsOf(backend) });
        return compiled.Ok ? compiled : throw new ShaderException(compiled.Status, $"{ShaderResource}:\n{compiled.Log}");
    }

    private static ShaderTargets TargetsOf(Backend backend) => backend switch
    {
        Backend.Gl => ShaderTargets.Glsl330,
        Backend.Gles or Backend.WebGl => ShaderTargets.GlslEs300,
        Backend.D3D11 or Backend.D3D12 => ShaderTargets.Hlsl50,
        Backend.Vulkan => ShaderTargets.SpirvVulkan,
        _ => ShaderTargets.All,
    };

    private static Fluxion.Rhi.Shader CreateShader(Device device, CompiledShader module)
    {
        ShaderOutput glsl = module[ShaderTarget.Glsl330], es = module[ShaderTarget.GlslEs300], hlsl = module[ShaderTarget.Hlsl50], spirv = module[ShaderTarget.SpirvVulkan];
        return device.CreateShader(new ShaderSources
        {
            GlslVertex = glsl.VertexText,
            GlslFragment = glsl.FragmentText,
            GlslEsVertex = es.VertexText,
            GlslEsFragment = es.FragmentText,
            HlslVertex = hlsl.VertexText,
            HlslFragment = hlsl.FragmentText,
            SpirvVertex = spirv.VertexWords,
            SpirvFragment = spirv.FragmentWords,
            Label = Label,
        });
    }
}
