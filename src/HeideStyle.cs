using Godot;

namespace Cardomancer.Game;

/// <summary>
/// "Heide &amp; Nevel" (Heath and Mist) palette, fonts and shared folk-art drawing helpers.
/// One place for the look of the Bokkenrijders-inspired heathland theme.
/// </summary>
public static class HeideStyle
{
    // Mist.
    public static readonly Color Mist = new("#c7d0c7");
    public static readonly Color MistDim = new("#98a69c");
    public static readonly Color Fog = new("#dde3da");

    // Paper, bone and ink.
    public static readonly Color Bone = new("#f4ecd8");
    public static readonly Color Ink = new("#241f26");

    // Peat, moss, heather and the one warm ochre accent.
    public static readonly Color PeatDeep = new("#211d20");
    public static readonly Color Peat = new("#3a302b");
    public static readonly Color PeatLight = new("#6b5a4a");
    public static readonly Color Moss = new("#5f7a55");
    public static readonly Color MossLight = new("#8ea57f");
    public static readonly Color MossDeep = new("#39493a");
    public static readonly Color Heather = new("#7a5f97");
    public static readonly Color HeatherLight = new("#a58cbe");
    public static readonly Color HeatherDeep = new("#4c3a63");
    public static readonly Color Ochre = new("#d3a045");
    public static readonly Color OchreLight = new("#f0cd85");
    public static readonly Color OchreDeep = new("#a5772b");

    public static readonly Color PanelRaised = new("#2f2b30");

    public static Color WithAlpha(Color color, float alpha) => new(color.R, color.G, color.B, alpha);

    public static float Pulse(double time, float speed, float phase = 0f)
    {
        return 0.5f + 0.5f * Mathf.Sin((float)time * speed + phase);
    }

    // ------------------------------------------------------------------ fonts

    private static Font? _title;
    private static Font? _titleBold;
    private static Font? _body;
    private static Font? _bodyBold;

    /// <summary>Bookish serif for titles and card names (Fraunces, SIL OFL).</summary>
    public static Font Title => _title ??= LoadSerif("res://assets/fonts/Fraunces.ttf", 560, new[] { "Georgia", "Cambria", "Times New Roman", "DejaVu Serif", "Liberation Serif", "serif" });

    public static Font TitleBold => _titleBold ??= LoadSerif("res://assets/fonts/Fraunces.ttf", 720, new[] { "Georgia", "Cambria", "Times New Roman", "DejaVu Serif", "Liberation Serif", "serif" });

    /// <summary>Clean sans for body text and numbers (Alegreya Sans, SIL OFL).</summary>
    public static Font Body => _body ??= LoadPlain("res://assets/fonts/AlegreyaSans-Regular.ttf", 400, new[] { "Segoe UI", "Verdana", "DejaVu Sans", "Liberation Sans", "sans-serif" });

    public static Font BodyBold => _bodyBold ??= LoadPlain("res://assets/fonts/AlegreyaSans-Bold.ttf", 700, new[] { "Segoe UI", "Verdana", "DejaVu Sans", "Liberation Sans", "sans-serif" });

    private static Font LoadPlain(string resPath, int weight, string[] fallbackNames)
    {
        FontFile? file = LoadFile(resPath);
        if (file != null) return MaybeWeight(file, weight);
        return new SystemFont { FontNames = fallbackNames, FontWeight = weight };
    }

    private static Font LoadSerif(string resPath, int weight, string[] fallbackNames)
    {
        FontFile? file = LoadFile(resPath);
        if (file != null) return MaybeWeight(file, weight);
        return new SystemFont { FontNames = fallbackNames, FontWeight = weight };
    }

    private static FontFile? LoadFile(string resPath)
    {
        string path = ProjectSettings.GlobalizePath(resPath);
        if (!System.IO.File.Exists(path)) return null;
        var file = new FontFile();
        return file.LoadDynamicFont(path) == Error.Ok ? file : null;
    }

    private static Font MaybeWeight(FontFile file, int weight)
    {
        var variation = new FontVariation { BaseFont = file };
        TextServer? server = TextServerManager.GetPrimaryInterface();
        if (server == null) return file;
        variation.VariationOpentype = new Godot.Collections.Dictionary
        {
            { (long)server.NameToTag("wght"), weight }
        };
        return variation;
    }

    // ------------------------------------------------------------------ drawing helpers

    /// <summary>Rounded rectangle outline points, clockwise from the top left corner.</summary>
    public static Vector2[] RoundedPoints(Rect2 rect, float radius, int segments = 5)
    {
        float r = Mathf.Min(radius, Mathf.Min(rect.Size.X, rect.Size.Y) * 0.5f);
        if (r <= 0.01f)
        {
            return new[]
            {
                rect.Position,
                new Vector2(rect.End.X, rect.Position.Y),
                rect.End,
                new Vector2(rect.Position.X, rect.End.Y)
            };
        }
        var points = new Vector2[(segments + 1) * 4];
        int idx = 0;
        float x0 = rect.Position.X;
        float y0 = rect.Position.Y;
        float x1 = rect.End.X;
        float y1 = rect.End.Y;
        // Top-left, top-right, bottom-right, bottom-left arcs.
        AddArc(points, ref idx, new Vector2(x0 + r, y0 + r), r, Mathf.Pi, Mathf.Pi * 1.5f, segments, false);
        AddArc(points, ref idx, new Vector2(x1 - r, y0 + r), r, Mathf.Pi * 1.5f, Mathf.Pi * 2f, segments, true);
        AddArc(points, ref idx, new Vector2(x1 - r, y1 - r), r, 0f, Mathf.Pi * 0.5f, segments, true);
        AddArc(points, ref idx, new Vector2(x0 + r, y1 - r), r, Mathf.Pi * 0.5f, Mathf.Pi, segments, true);
        return points;
    }

    private static void AddArc(Vector2[] points, ref int idx, Vector2 center, float radius, float from, float to, int segments, bool skipFirst)
    {
        for (int i = skipFirst ? 1 : 0; i <= segments; i++)
        {
            float a = Mathf.Lerp(from, to, i / (float)segments);
            points[idx++] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }
    }

    public static Vector2[] Closed(Vector2[] points)
    {
        var closed = new Vector2[points.Length + 1];
        System.Array.Copy(points, closed, points.Length);
        closed[^1] = points[0];
        return closed;
    }

    public static void FillRound(CanvasItem ci, Rect2 rect, float radius, Color color)
    {
        ci.DrawColoredPolygon(RoundedPoints(rect, radius), color);
    }

    public static void StrokeRound(CanvasItem ci, Rect2 rect, float radius, Color color, float width)
    {
        ci.DrawPolyline(Closed(RoundedPoints(rect, radius)), color, width, true);
    }

    /// <summary>Rounded tile with soft drop shadow, used for cards and panels drawn by hand.</summary>
    public static void Tile(CanvasItem ci, Rect2 rect, float radius, Color fill, Color border, float borderWidth, bool shadow = true)
    {
        if (shadow)
            FillRound(ci, new Rect2(rect.Position + new Vector2(0f, 3f), rect.Size), radius, new Color(0.05f, 0.04f, 0.06f, 0.28f));
        FillRound(ci, rect, radius, fill);
        if (borderWidth > 0f)
            StrokeRound(ci, rect.Grow(-borderWidth * 0.5f), radius, border, borderWidth);
    }

    /// <summary>Dashed hand-stitch line between two points.</summary>
    public static void Stitches(CanvasItem ci, Vector2 from, Vector2 to, Color color, float dash = 5f, float gap = 4f, float width = 1.5f)
    {
        Vector2 delta = to - from;
        float length = delta.Length();
        if (length < 0.5f) return;
        Vector2 dir = delta / length;
        float pos = 0f;
        while (pos < length)
        {
            float end = Mathf.Min(pos + dash, length);
            ci.DrawLine(from + dir * pos, from + dir * end, color, width, true);
            pos += dash + gap;
        }
    }

    /// <summary>Stitched frame just inside a rectangle.</summary>
    public static void StitchedFrame(CanvasItem ci, Rect2 rect, Color color, float dash = 5f, float gap = 4f, float width = 1.4f)
    {
        Stitches(ci, new Vector2(rect.Position.X, rect.Position.Y), new Vector2(rect.End.X, rect.Position.Y), color, dash, gap, width);
        Stitches(ci, new Vector2(rect.End.X, rect.Position.Y), new Vector2(rect.End.X, rect.End.Y), color, dash, gap, width);
        Stitches(ci, new Vector2(rect.End.X, rect.End.Y), new Vector2(rect.Position.X, rect.End.Y), color, dash, gap, width);
        Stitches(ci, new Vector2(rect.Position.X, rect.End.Y), new Vector2(rect.Position.X, rect.Position.Y), color, dash, gap, width);
    }

    /// <summary>A little cross-stitch X, the folk embroidery mark.</summary>
    public static void CrossStitch(CanvasItem ci, Vector2 center, float size, Color color, float width = 1.6f)
    {
        ci.DrawLine(center + new Vector2(-size, -size), center + new Vector2(size, size), color, width, true);
        ci.DrawLine(center + new Vector2(-size, size), center + new Vector2(size, -size), color, width, true);
    }

    public static void Diamond(CanvasItem ci, Vector2 center, float half, Color color)
    {
        ci.DrawColoredPolygon(new[]
        {
            center + new Vector2(0f, -half),
            center + new Vector2(half, 0f),
            center + new Vector2(0f, half),
            center + new Vector2(-half, 0f)
        }, color);
    }

    public static void DiamondOutline(CanvasItem ci, Vector2 center, float half, Color color, float width)
    {
        ci.DrawPolyline(Closed(new[]
        {
            center + new Vector2(0f, -half),
            center + new Vector2(half, 0f),
            center + new Vector2(0f, half),
            center + new Vector2(-half, 0f)
        }), color, width, true);
    }

    /// <summary>Small stylised antlers, the Bokkenrijders sign.</summary>
    public static void Antlers(CanvasItem ci, Vector2 baseCenter, float scale, Color color, float width = 2.2f)
    {
        Vector2 Up(float x, float y) => baseCenter + new Vector2(x * scale, -y * scale);
        // Left beam and tines.
        ci.DrawPolyline(new[] { Up(-0.05f, 0f), Up(-0.35f, 0.55f), Up(-0.72f, 0.95f), Up(-0.95f, 1.45f) }, color, width, true);
        ci.DrawLine(Up(-0.35f, 0.55f), Up(-0.78f, 0.50f), color, width, true);
        ci.DrawLine(Up(-0.62f, 0.84f), Up(-0.50f, 1.30f), color, width, true);
        // Right beam and tines.
        ci.DrawPolyline(new[] { Up(0.05f, 0f), Up(0.35f, 0.55f), Up(0.72f, 0.95f), Up(0.95f, 1.45f) }, color, width, true);
        ci.DrawLine(Up(0.35f, 0.55f), Up(0.78f, 0.50f), color, width, true);
        ci.DrawLine(Up(0.62f, 0.84f), Up(0.50f, 1.30f), color, width, true);
    }

    /// <summary>Heather sprig: thin stem with a cluster of tiny blooms.</summary>
    public static void HeatherSprig(CanvasItem ci, Vector2 basePoint, float height, Color stem, Color bloom, float width = 1.5f)
    {
        Vector2 top = basePoint + new Vector2(height * 0.12f, -height);
        ci.DrawLine(basePoint, top, stem, width, true);
        ci.DrawLine(basePoint + new Vector2(0f, -height * 0.35f), basePoint + new Vector2(-height * 0.28f, -height * 0.62f), stem, width, true);
        ci.DrawLine(basePoint + new Vector2(0f, -height * 0.5f), basePoint + new Vector2(height * 0.26f, -height * 0.74f), stem, width, true);
        float r = Mathf.Max(1.4f, height * 0.085f);
        ci.DrawCircle(top, r, bloom, true, -1f, true);
        ci.DrawCircle(top + new Vector2(-r * 1.6f, r * 1.4f), r * 0.85f, bloom, true, -1f, true);
        ci.DrawCircle(top + new Vector2(r * 1.6f, r * 1.6f), r * 0.85f, bloom, true, -1f, true);
        ci.DrawCircle(basePoint + new Vector2(-height * 0.28f, -height * 0.62f), r * 0.8f, bloom, true, -1f, true);
        ci.DrawCircle(basePoint + new Vector2(height * 0.26f, -height * 0.74f), r * 0.8f, bloom, true, -1f, true);
    }

    /// <summary>Cross-stitch star: a plus with a centre dot, used for stars and sparks.</summary>
    public static void StitchStar(CanvasItem ci, Vector2 center, float size, Color color, float width = 1.5f)
    {
        ci.DrawLine(center + new Vector2(-size, 0f), center + new Vector2(size, 0f), color, width, true);
        ci.DrawLine(center + new Vector2(0f, -size), center + new Vector2(0f, size), color, width, true);
        ci.DrawCircle(center, width * 0.8f, color, true, -1f, true);
    }

    /// <summary>Card back pattern: heather field with an ochre antler emblem and stitched frame.</summary>
    public static void CardBack(CanvasItem ci, Rect2 rect, float radius = 5f)
    {
        float w = rect.Size.X;
        float h = rect.Size.Y;
        FillRound(ci, new Rect2(rect.Position + new Vector2(0f, 2f), rect.Size), radius, new Color(0.05f, 0.04f, 0.06f, 0.25f));
        FillRound(ci, rect, radius, HeatherDeep);
        StrokeRound(ci, rect.Grow(-1.5f), Mathf.Max(1f, radius - 1.5f), Ochre, 2.2f);
        StitchedFrame(ci, rect.Grow(-Mathf.Min(4.5f, w * 0.16f)), WithAlpha(OchreLight, 0.65f), 3.5f, 3f, 1.2f);
        float scale = Mathf.Min(w, h) * 0.012f;
        Antlers(ci, rect.Position + new Vector2(w * 0.5f, h * 0.68f), scale, OchreLight, Mathf.Max(1.4f, w * 0.045f));
        Diamond(ci, rect.Position + new Vector2(w * 0.5f, h * 0.72f), Mathf.Min(w, h) * 0.07f, OchreLight);
    }
}
