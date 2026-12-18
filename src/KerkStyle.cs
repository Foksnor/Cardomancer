using System;
using Godot;

namespace Cardomancer.Game;

/// <summary>Palette and fonts for the "Kerk in Kaarslicht" concept: candlelit oak, stone, brass and stained glass.</summary>
public static class Kerk
{
    public static readonly Color Ink = new("#0b0709");
    public static readonly Color OakDark = new("#150e0c");
    public static readonly Color Oak = new("#2a1b14");
    public static readonly Color OakLit = new("#3b271b");
    public static readonly Color OakEdge = new("#6d4a2a");
    public static readonly Color Stone = new("#2b262a");
    public static readonly Color Brass = new("#c9a45c");
    public static readonly Color Gold = new("#e8c36a");
    public static readonly Color GoldBright = new("#ffe6a8");
    public static readonly Color GoldDeep = new("#8b6631");
    public static readonly Color Ivory = new("#f4e8cf");
    public static readonly Color Parchment = new("#dccba6");
    public static readonly Color Muted = new("#b5a58c");
    public static readonly Color Faint = new("#81725f");
    public static readonly Color Crimson = new("#7d1c2a");
    public static readonly Color CrimsonBright = new("#c64a4a");
    public static readonly Color Violet = new("#4b2d73");
    public static readonly Color Candle = new("#ffb65c");
    public static readonly Color Flame = new("#fff0b8");
    public static readonly Color WaxSeal = new("#8f1f27");

    private static Font? _title;
    private static Font? _heading;
    private static Font? _headingBold;
    private static Font? _body;
    private static Font? _bodyBold;

    public static Font Title() => _title ??= Load("res://assets/fonts/pirataone/PirataOne-Regular.ttf");
    public static Font Heading() => _heading ??= Load("res://assets/fonts/cinzel/Cinzel-Variable.ttf");
    public static Font HeadingBold() => _headingBold ??= Embolden(Heading(), 0.55f);
    public static Font Body() => _body ??= Load("res://assets/fonts/ebgaramond/EBGaramond-Variable.ttf");
    public static Font BodyBold() => _bodyBold ??= Embolden(Body(), 0.85f);

    private static Font Load(string path)
    {
        if (ResourceLoader.Exists(path)) return GD.Load<Font>(path);
        return ThemeDB.FallbackFont;
    }

    private static Font Embolden(Font baseFont, float amount)
    {
        return new FontVariation { BaseFont = baseFont, VariationEmbolden = amount };
    }

    public static Color WithAlpha(Color color, float alpha) => new(color.R, color.G, color.B, alpha);

    public static Color Mix(Color a, Color b, float t) => a.Lerp(b, t);
}

/// <summary>Shared procedural ornaments: glows, gilt rules, diamonds and gothic arched outlines.</summary>
public static class KerkDraw
{
    public static void Glow(CanvasItem canvas, Vector2 center, float radius, Color color, int steps = 24)
    {
        for (int i = steps; i >= 1; i--)
        {
            float t = i / (float)steps;
            float a = color.A * (1f - t) * (1f - t) * 0.9f;
            if (a < 0.0015f) continue;
            canvas.DrawCircle(center, radius * t, new Color(color.R, color.G, color.B, a));
        }
    }

    public static void Diamond(CanvasItem canvas, Vector2 center, float radius, Color fill, Color? edge = null, float edgeWidth = 1f)
    {
        Vector2[] pts =
        {
            center + new Vector2(0, -radius), center + new Vector2(radius, 0),
            center + new Vector2(0, radius), center + new Vector2(-radius, 0)
        };
        canvas.DrawColoredPolygon(pts, fill);
        if (edge.HasValue)
        {
            var closed = new Vector2[5];
            Array.Copy(pts, closed, 4);
            closed[4] = pts[0];
            canvas.DrawPolyline(closed, edge.Value, edgeWidth, true);
        }
    }

    public static void WaxSeal(CanvasItem canvas, Vector2 center, float radius, Color color, bool highlight = true)
    {
        canvas.DrawCircle(center + new Vector2(0.8f, 1.2f), radius + 0.6f, new Color(0f, 0f, 0f, 0.55f));
        canvas.DrawCircle(center, radius, color.Darkened(0.25f));
        canvas.DrawCircle(center, radius - 0.8f, color);
        canvas.DrawCircle(center, radius, Kerk.Brass, false, 1.1f);
        if (!highlight) return;
        canvas.DrawCircle(center + new Vector2(-radius * 0.28f, -radius * 0.3f), radius * 0.28f, new Color(1f, 1f, 1f, 0.22f));
        Diamond(canvas, center, radius * 0.45f, new Color(0f, 0f, 0f, 0.22f));
    }

    /// <summary>Gilt rule with a centre diamond and small finials. Works on horizontal or vertical rules.</summary>
    public static void OrnamentRule(CanvasItem canvas, Vector2 a, Vector2 b, Color color, float width = 1.2f)
    {
        Vector2 mid = (a + b) * 0.5f;
        Vector2 dir = b - a;
        if (dir.Length() < 0.01f) return;
        dir = dir.Normalized();
        float r = 3.5f;
        canvas.DrawLine(a, mid - dir * (r + 3f), color, width, true);
        canvas.DrawLine(mid + dir * (r + 3f), b, color, width, true);
        Diamond(canvas, mid, r + 1.5f, color);
        canvas.DrawCircle(a, 1.4f, color);
        canvas.DrawCircle(b, 1.4f, color);
    }

    public static Vector2[] ArchPoints(Rect2 rect, float shoulder = 0.34f, int curveSteps = 6)
    {
        // A pointed gothic arch: vertical jambs, shoulders, then two curves to the apex.
        float left = rect.Position.X;
        float right = rect.Position.X + rect.Size.X;
        float top = rect.Position.Y;
        float bottom = rect.Position.Y + rect.Size.Y;
        float cx = rect.Position.X + rect.Size.X * 0.5f;
        float shoulderY = top + rect.Size.Y * shoulder;
        var pts = new System.Collections.Generic.List<Vector2>
        {
            new(left, bottom),
            new(left, shoulderY)
        };
        Vector2 leftShoulder = new(left, shoulderY);
        Vector2 apex = new(cx, top);
        Vector2 rightShoulder = new(right, shoulderY);
        Vector2 leftControl = new(left + rect.Size.X * 0.04f, top + rect.Size.Y * shoulder * 0.34f);
        Vector2 rightControl = new(right - rect.Size.X * 0.04f, top + rect.Size.Y * shoulder * 0.34f);
        for (int i = 1; i <= curveSteps; i++)
        {
            float t = i / (float)curveSteps;
            pts.Add(leftShoulder.Lerp(leftControl, t).Lerp(leftControl.Lerp(apex, t), t));
        }
        for (int i = 1; i <= curveSteps; i++)
        {
            float t = i / (float)curveSteps;
            pts.Add(apex.Lerp(rightControl, t).Lerp(rightControl.Lerp(rightShoulder, t), t));
        }
        pts.Add(new(right, bottom));
        return pts.ToArray();
    }

    public static void Arch(CanvasItem canvas, Rect2 rect, Color fill, Color? edge = null, float edgeWidth = 1.2f, float shoulder = 0.34f)
    {
        Vector2[] pts = ArchPoints(rect, shoulder);
        canvas.DrawColoredPolygon(pts, fill);
        if (!edge.HasValue) return;
        var closed = new Vector2[pts.Length + 1];
        Array.Copy(pts, closed, pts.Length);
        closed[^1] = pts[0];
        canvas.DrawPolyline(closed, edge.Value, edgeWidth, true);
    }

    public static void CornerFleuron(CanvasItem canvas, Vector2 corner, float sx, float sy, float size, Color color, float width = 1.4f)
    {
        // Small scrolling flourish that points into the panel from a corner.
        Vector2 p0 = corner;
        Vector2 p1 = corner + new Vector2(sx * size, 0f);
        Vector2 p2 = corner + new Vector2(0f, sy * size);
        canvas.DrawLine(p0, p1, color, width, true);
        canvas.DrawLine(p0, p2, color, width, true);
        Vector2 diag = corner + new Vector2(sx * size * 0.42f, sy * size * 0.42f);
        canvas.DrawLine(corner + new Vector2(sx * size * 0.42f, 0f), diag, color, width, true);
        canvas.DrawLine(corner + new Vector2(0f, sy * size * 0.42f), diag, color, width, true);
        Diamond(canvas, diag, size * 0.12f, color);
        canvas.DrawCircle(corner + new Vector2(sx * size, 0f), size * 0.06f, color);
        canvas.DrawCircle(corner + new Vector2(0f, sy * size), size * 0.06f, color);
    }

    public static void Candle(CanvasItem canvas, Vector2 baseCenter, float height, float flamePhase, float glowScale = 1f)
    {
        float waxW = Mathf.Max(3.2f, height * 0.26f);
        var body = new Rect2(baseCenter.X - waxW * 0.5f, baseCenter.Y - height, waxW, height);
        canvas.DrawRect(body, new Color("#e7d6b4"));
        canvas.DrawRect(new Rect2(body.Position.X + waxW * 0.62f, body.Position.Y, waxW * 0.38f, height), new Color("#a58a63"));
        canvas.DrawRect(new Rect2(body.Position.X - 1f, body.Position.Y + height - 2f, waxW + 2f, 2.5f), Kerk.Brass);
        Vector2 flameBase = new(baseCenter.X, body.Position.Y - 1.2f);
        float sway = Mathf.Sin(flamePhase) * 0.7f;
        float stretch = 1f + Mathf.Sin(flamePhase * 1.7f + 0.8f) * 0.12f;
        Vector2 tip = flameBase + new Vector2(sway, -height * 0.62f * stretch - 4f);
        float flare = 3.2f + glowScale * 1.2f;
        KerkDraw.Glow(canvas, flameBase + new Vector2(0, -height * 0.3f), 24f * glowScale, new Color(Kerk.Candle, 0.28f), 6);
        canvas.DrawColoredPolygon(new[]
        {
            flameBase + new Vector2(-flare, -1f), flameBase + new Vector2(-flare * 0.55f, -height * 0.34f),
            tip, flameBase + new Vector2(flare * 0.55f, -height * 0.34f), flameBase + new Vector2(flare, -1f)
        }, new Color(Kerk.Candle, 0.95f));
        canvas.DrawColoredPolygon(new[]
        {
            flameBase + new Vector2(-flare * 0.45f, -1.5f), tip.Lerp(flameBase, 0.35f),
            flameBase + new Vector2(flare * 0.45f, -1.5f)
        }, Kerk.Flame);
    }
}

/// <summary>Full-screen chrome for the bottom console: carved oak, gilt moulding, arch niches and candle haze.</summary>
public partial class KerkChrome : Control
{
    public override void _Draw()
    {
        // Gilt outer frame around the whole window.
        DrawRect(new Rect2(1f, 1f, 1278f, 718f), Kerk.WithAlpha(Kerk.GoldDeep, 0.75f), false, 2f);
        DrawRect(new Rect2(5f, 5f, 1270f, 710f), Kerk.WithAlpha(Kerk.Gold, 0.16f), false, 1f);

        // Bottom console: dark carved oak with plank seams and warm candle haze.
        var panel = new Rect2(0f, 416f, 1280f, 304f);
        DrawRect(panel, Kerk.OakDark);
        DrawRect(new Rect2(0f, 416f, 1280f, 10f), new Color("#1d130f"));
        for (int y = 440; y < 720; y += 34)
            DrawLine(new Vector2(8f, y), new Vector2(1272f, y), new Color(0f, 0f, 0f, 0.22f), 1f);
        for (int x = 24; x < 1280; x += 196)
            DrawLine(new Vector2(x, 424f), new Vector2(x, 720f), new Color(0f, 0f, 0f, 0.16f), 1f);

        // Warm light pooling behind the hand and under each slot group.
        KerkDraw.Glow(this, new Vector2(700f, 690f), 420f, Kerk.WithAlpha(Kerk.Candle, 0.085f), 36);
        KerkDraw.Glow(this, new Vector2(154f, 560f), 240f, Kerk.WithAlpha(Kerk.Candle, 0.07f), 28);
        KerkDraw.Glow(this, new Vector2(1160f, 600f), 190f, Kerk.WithAlpha(Kerk.CrimsonBright, 0.06f), 24);

        // Gilt top moulding and carved arches over the slots and piles.
        DrawRect(new Rect2(0f, 410f, 1280f, 7f), new Color("#0d0908"));
        DrawRect(new Rect2(0f, 410f, 1280f, 1.5f), Kerk.WithAlpha(Kerk.Gold, 0.55f));
        DrawRect(new Rect2(0f, 416.5f, 1280f, 1.2f), Kerk.WithAlpha(Kerk.GoldDeep, 0.9f));
        KerkDraw.OrnamentRule(this, new Vector2(334f, 412f), new Vector2(700f, 412f), Kerk.WithAlpha(Kerk.Gold, 0.8f), 1.3f);
        KerkDraw.OrnamentRule(this, new Vector2(716f, 412f), new Vector2(1094f, 412f), Kerk.WithAlpha(Kerk.Gold, 0.8f), 1.3f);
        KerkDraw.Diamond(this, new Vector2(708f, 412f), 5f, Kerk.Gold, Kerk.OakDark, 1f);
        KerkDraw.Diamond(this, new Vector2(154f, 414f), 4f, Kerk.Gold, Kerk.OakDark, 1f);

        // Faint gothic niches carved into the wood behind the four slots.
        foreach (var origin in new[] { new Vector2(8f, 428f), new Vector2(160f, 428f), new Vector2(8f, 556f), new Vector2(160f, 556f) })
        {
            KerkDraw.Arch(this, new Rect2(origin.X + 2f, origin.Y + 2f, 150f, 124f), Kerk.WithAlpha(Kerk.Ink, 0.5f), Kerk.WithAlpha(Kerk.OakEdge, 0.75f), 1.4f, 0.2f);
        }

        // Side pilasters and bottom corner fleurons.
        DrawRect(new Rect2(4f, 422f, 3f, 294f), Kerk.WithAlpha(Kerk.GoldDeep, 0.8f));
        DrawRect(new Rect2(1273f, 422f, 3f, 294f), Kerk.WithAlpha(Kerk.GoldDeep, 0.8f));
        KerkDraw.CornerFleuron(this, new Vector2(10f, 710f), 1f, -1f, 26f, Kerk.WithAlpha(Kerk.Gold, 0.7f));
        KerkDraw.CornerFleuron(this, new Vector2(1270f, 710f), -1f, -1f, 26f, Kerk.WithAlpha(Kerk.Gold, 0.7f));

        // Gilded HUD plaque in the upper-left corner.
        var plaque = new Rect2(8f, 6f, 452f, 34f);
        DrawStyleBox(new StyleBoxFlat
        {
            BgColor = new Color(0.06f, 0.04f, 0.045f, 0.84f),
            BorderColor = Kerk.WithAlpha(Kerk.Gold, 0.7f),
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2
        }, plaque);
        DrawLine(new Vector2(16f, 38f), new Vector2(452f, 38f), Kerk.WithAlpha(Kerk.Gold, 0.35f), 1f);
        KerkDraw.Diamond(this, new Vector2(14f, 23f), 4f, Kerk.Gold, Kerk.OakDark, 1f);
        KerkDraw.Diamond(this, new Vector2(454f, 23f), 4f, Kerk.Gold, Kerk.OakDark, 1f);
    }
}
