// SPDX-License-Identifier: BSD-2-Clause
namespace Fluxion.Gui;

/// <summary>Data that all draw lists of a context share: the font, the white pixel, the tessellation settings and a table of points on the unit circle.</summary>
public sealed class GuiDrawListSharedData
{
    /// <summary>The number of points on the unit circle in <see cref="ArcFastVertices"/>.</summary>
    public const int ArcFastSampleCount = 48;

    private const int SegmentTableSize = 64;
    private const int MinCircleSegments = 4;
    private const int MaxCircleSegments = 512;

    private static readonly Vector2[] s_arcFast = CreateArcFast();

    private readonly byte[] _circleSegments = new byte[SegmentTableSize];
    private float _circleMaxError = -1;

    /// <summary>The texture coordinate of a white pixel of the font atlas, for solid shapes.</summary>
    public Vector2 TexUvWhitePixel;

    /// <summary>The font of <see cref="GuiDrawList.AddText(Vector2, uint, System.ReadOnlySpan{char})"/>.</summary>
    public GuiFont? Font;

    /// <summary>The size of <see cref="Font"/>.</summary>
    public float FontSize;

    /// <summary>The largest distance in pixels between a curve and its lines.</summary>
    public float CurveTessellationTol = 1;

    /// <summary>The clip rectangle of the whole display.</summary>
    public Vector4 ClipRectFullscreen;

    /// <summary>The flags of new frames of the draw lists.</summary>
    public GuiDrawListFlags InitialFlags = GuiDrawListFlags.AntiAliasedLines | GuiDrawListFlags.AntiAliasedFill;

    /// <summary>Points on the unit circle, starting at angle zero and turning clockwise on screen.</summary>
    public static System.ReadOnlySpan<Vector2> ArcFastVertices => s_arcFast;

    /// <summary>Sets the largest distance between a circle and its polygon, which decides the number of segments.</summary>
    public void SetCircleTessellationMaxError(float maxError)
    {
        if (_circleMaxError == maxError)
            return;
        _circleMaxError = maxError;
        for (var radius = 0; radius < SegmentTableSize; ++radius)
            _circleSegments[radius] = (byte)int.Min(byte.MaxValue, ComputeSegmentCount(radius, maxError));
    }

    /// <summary>The number of segments of a circle with the radius.</summary>
    public int GetCircleSegmentCount(float radius)
    {
        var index = (int)radius;
        return index >= 0 && index < SegmentTableSize ? _circleSegments[index] : ComputeSegmentCount(radius, _circleMaxError);
    }

    private static int ComputeSegmentCount(float radius, float maxError)
    {
        if (radius <= 0 || maxError <= 0)
            return MinCircleSegments;
        var segments = (int)float.Ceiling(float.Pi / float.Acos(1 - (float.Min(maxError, radius) / radius)));
        segments += segments & 1;
        return int.Clamp(segments, MinCircleSegments, MaxCircleSegments);
    }

    private static Vector2[] CreateArcFast()
    {
        var points = new Vector2[ArcFastSampleCount];
        for (var index = 0; index < points.Length; ++index)
        {
            var angle = index * float.Tau / ArcFastSampleCount;
            points[index] = new Vector2(float.Cos(angle), float.Sin(angle));
        }

        return points;
    }
}
