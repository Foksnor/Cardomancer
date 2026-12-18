using System;
using System.Collections.Generic;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// The "Nachtrit" look: ink on parchment under a deep midnight sky. Holds the palette, the
/// open-licence fonts and the procedural woodcut drawing helpers used by every view.
/// </summary>
public static class Nachtrit
{
    // Ink and night.
    public static readonly Color Ink = new("#16110c");
    public static readonly Color InkSoft = new("#2c2217");
    public static readonly Color Midnight = new("#070c17");
    public static readonly Color MidnightLow = new("#0d1628");
    public static readonly Color MidnightHigh = new("#22365a");
    public static readonly Color NightPanel = new("#0b1220");
    public static readonly Color NightPanelLight = new("#121d32");

    // Paper and bone.
    public static readonly Color Parchment = new("#e7d5ab");
    public static readonly Color ParchmentLight = new("#f4e8c8");
    public static readonly Color ParchmentDark = new("#c6ab76");
    public static readonly Color ParchmentShade = new("#a88c58");
    public static readonly Color Bone = new("#f7eed6");

    // The one strong accent: vermilion letterpress ink / wax seal.
    public static readonly Color SealRed = new("#c8381d");
    public static readonly Color SealRedDark = new("#8c2111");
    public static readonly Color SealRedBright = new("#e5532f");

    // Moonlight.
    public static readonly Color Moon = new("#f7ecc9");
    public static readonly Color MoonHalo = new("#9fb2cf");
    public static readonly Color Starlight = new("#e9e2c8");

    private static Font? _display;
    private static Font? _body;
    private static Font? _bodyItalic;
    private static Font? _smallCaps;
    private static Font? _bodyBold;
    private static Font? _smallCapsBold;

    /// <summary>Blackletter-flavoured display face (Pirata One, SIL OFL 1.1).</summary>
    public static Font Display => _display ??= LoadFont("res://assets/fonts/PirataOne-Regular.ttf");

    /// <summary>Old-style serif body face with clear lining numerals (Alegreya, SIL OFL 1.1).</summary>
    public static Font Body => _body ??= LoadFont("res://assets/fonts/Alegreya-Regular.ttf", liningFigures: true);

    public static Font BodyItalic => _bodyItalic ??= LoadFont("res://assets/fonts/Alegreya-Italic.ttf", liningFigures: true);

    /// <summary>Small-caps old-style serif for card names and labels (IM Fell English SC, SIL OFL 1.1).</summary>
    public static Font SmallCaps => _smallCaps ??= LoadFont("res://assets/fonts/IMFellEnglishSC-Regular.ttf");

    public static Font BodyBold => _bodyBold ??= new FontVariation { BaseFont = Body, VariationEmbolden = 0.85f };

    public static Font SmallCapsBold => _smallCapsBold ??= new FontVariation { BaseFont = SmallCaps, VariationEmbolden = 0.75f };

    private static Font LoadFont(string path, bool liningFigures = false)
    {
        if (Godot.FileAccess.FileExists(path))
        {
            var file = new FontFile();
            if (file.LoadDynamicFont(path) == Error.Ok)
            {
                if (!liningFigures) return file;
                // Alegreya defaults to old-style figures; lining figures keep HP, XP and counts clear.
                return new FontVariation
                {
                    BaseFont = file,
                    OpentypeFeatures = new Godot.Collections.Dictionary { { "lnum", 1 } }
                };
            }
        }
        return ThemeDB.FallbackFont;
    }

    public static Color WithAlpha(Color color, float alpha) => new(color.R, color.G, color.B, color.A * alpha);

    // ------------------------------------------------------------------ deterministic jitter

    public static float Hash(int n)
    {
        uint x = (uint)n * 374761393u + 668265263u;
        x = (x ^ (x >> 13)) * 1274126177u;
        x ^= x >> 16;
        return (x & 0xFFFFFF) / 16777216f;
    }

    public static float Jitter(int seed, float amount) => (Hash(seed) * 2f - 1f) * amount;

    // ------------------------------------------------------------------ rough woodcut shapes

    /// <summary>Rectangle outline with small hand-printed wobble.</summary>
    public static Vector2[] RoughRect(Rect2 rect, int seed, float amp = 1.2f, float step = 16f)
    {
        var points = new List<Vector2>();
        int i = 0;
        float x0 = rect.Position.X, y0 = rect.Position.Y, x1 = rect.End.X, y1 = rect.End.Y;
        for (float x = x0; x < x1; x += step) points.Add(new Vector2(x, y0 + Jitter(seed + i++, amp)));
        points.Add(new Vector2(x1, y0 + Jitter(seed + i++, amp)));
        for (float y = y0 + step; y < y1; y += step) points.Add(new Vector2(x1 + Jitter(seed + i++, amp), y));
        points.Add(new Vector2(x1 + Jitter(seed + i++, amp), y1 + Jitter(seed + i, amp)));
        for (float x = x1 - step; x > x0; x -= step) points.Add(new Vector2(x, y1 + Jitter(seed + i++, amp)));
        points.Add(new Vector2(x0 + Jitter(seed + i++, amp), y1 + Jitter(seed + i++, amp)));
        for (float y = y1 - step; y > y0; y -= step) points.Add(new Vector2(x0 + Jitter(seed + i++, amp), y));
        return points.ToArray();
    }

    public static void DrawRoughRect(CanvasItem c, Rect2 rect, Color fill, Color stroke, float strokeWidth, int seed, float amp = 1.2f, float step = 18f)
    {
        var pts = RoughRect(rect, seed, amp, step);
        if (fill.A > 0f) c.DrawColoredPolygon(pts, fill);
        if (stroke.A > 0f && strokeWidth > 0f) c.DrawPolyline(Closed(pts), stroke, strokeWidth, true);
    }

    public static Vector2[] Closed(Vector2[] points)
    {
        var closed = new Vector2[points.Length + 1];
        Array.Copy(points, closed, points.Length);
        closed[^1] = points[0];
        return closed;
    }

    /// <summary>Horizontal engraving hatch clipped to a rectangle.</summary>
    public static void HatchRect(CanvasItem c, Rect2 rect, Color color, float spacing, float width = 1f, int seed = 0)
    {
        if (spacing <= 0.5f) return;
        int row = 0;
        for (float y = rect.Position.Y + spacing * 0.5f; y < rect.End.Y; y += spacing, row++)
        {
            float wobble = Jitter(seed + row * 7, 1.4f);
            c.DrawLine(new Vector2(rect.Position.X + 1f, y + wobble), new Vector2(rect.End.X - 1f, y - wobble), color, width, true);
        }
    }

    /// <summary>Vertical engraving hatch clipped to a rectangle.</summary>
    public static void HatchRectVertical(CanvasItem c, Rect2 rect, Color color, float spacing, float width = 1f)
    {
        if (spacing <= 0.5f) return;
        for (float x = rect.Position.X + spacing * 0.5f; x < rect.End.X; x += spacing)
            c.DrawLine(new Vector2(x, rect.Position.Y + 1f), new Vector2(x + 0.5f, rect.End.Y - 1f), color, width, true);
    }

    /// <summary>Horizontal hatch clipped to a circle.</summary>
    public static void HatchCircle(CanvasItem c, Vector2 center, float radius, Color color, float spacing, float width = 1f)
    {
        if (spacing <= 0.5f) return;
        for (float y = center.Y - radius + spacing * 0.5f; y < center.Y + radius; y += spacing)
        {
            float dy = y - center.Y;
            float half = Mathf.Sqrt(Mathf.Max(0f, radius * radius - dy * dy));
            if (half > 1f) c.DrawLine(new Vector2(center.X - half, y), new Vector2(center.X + half, y), color, width, true);
        }
    }

    /// <summary>Irregular hand-inked circle, good for seals and stamps.</summary>
    public static Vector2[] RoughCircle(Vector2 center, float radius, int points, int seed, float amp = 0.06f)
    {
        var pts = new Vector2[points];
        for (int i = 0; i < points; i++)
        {
            float angle = Mathf.Tau * i / points;
            float r = radius * (1f + Jitter(seed + i * 3, amp));
            pts[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
        }
        return pts;
    }

    public static void DrawSeal(CanvasItem c, Vector2 center, float radius, Color ink, Color paper, int seed, bool ring = false)
    {
        DrawInkBlot(c, center, radius, ink, seed);
        if (ring)
            c.DrawPolyline(Closed(RoughCircle(center, radius + 2.2f, 18, seed + 5, 0.09f)), ink, 1.4f, true);
        DrawBuckSkull(c, center + new Vector2(0f, radius * 0.08f), radius / 16f, paper, ink);
    }

    public static void DrawInkBlot(CanvasItem c, Vector2 center, float radius, Color color, int seed)
    {
        c.DrawColoredPolygon(RoughCircle(center, radius, 16, seed, 0.1f), color);
    }

    public static void DrawStar(CanvasItem c, Vector2 pos, float size, Color color)
    {
        float s = size;
        c.DrawLine(pos + new Vector2(-s, 0), pos + new Vector2(s, 0), color, 1f, true);
        c.DrawLine(pos + new Vector2(0, -s), pos + new Vector2(0, s), color, 1f, true);
        if (s > 3f)
        {
            float d = s * 0.55f;
            c.DrawLine(pos + new Vector2(-d, -d), pos + new Vector2(d, d), color, 0.8f, true);
            c.DrawLine(pos + new Vector2(-d, d), pos + new Vector2(d, -d), color, 0.8f, true);
        }
    }

    // ------------------------------------------------------------------ woodcut emblems

    /// <summary>Buck skull with branching antlers. Scale 1 draws about 64 px wide.</summary>
    public static void DrawBuckSkull(CanvasItem c, Vector2 center, float scale, Color ink, Color cut)
    {
        float s = scale;
        // Antlers: rough branching strokes, left and right.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 p0 = center + new Vector2(side * 5f * s, -5f * s);
            Vector2 p1 = center + new Vector2(side * 13f * s, -16f * s);
            Vector2 p2 = center + new Vector2(side * 21f * s, -25f * s);
            Vector2 p3 = center + new Vector2(side * 25f * s, -35f * s);
            c.DrawPolyline(new[] { p0, p1, p2, p3 }, ink, 2.6f * s, true);
            c.DrawLine(p1, p1 + new Vector2(side * 9f * s, -3f * s), ink, 2.2f * s, true);
            c.DrawLine(p2, p2 + new Vector2(side * 2f * s, -11f * s), ink, 2.2f * s, true);
            c.DrawLine(p0 + new Vector2(side * 2f * s, -6f * s), p0 + new Vector2(side * -5f * s, -14f * s), ink, 2f * s, true);
            c.DrawCircle(p3, 1.7f * s, ink);
            c.DrawCircle(p2 + new Vector2(side * 2f * s, -11f * s), 1.4f * s, ink);
        }
        // Skull: wide crown, long snout.
        var skull = new[]
        {
            center + new Vector2(-10f, -7f) * s, center + new Vector2(10f, -7f) * s,
            center + new Vector2(11f, 0f) * s, center + new Vector2(7f, 6f) * s,
            center + new Vector2(5f, 14f) * s, center + new Vector2(0f, 19f) * s,
            center + new Vector2(-5f, 14f) * s, center + new Vector2(-7f, 6f) * s,
            center + new Vector2(-11f, 0f) * s
        };
        c.DrawColoredPolygon(skull, ink);
        // Eye sockets and nasal cut.
        c.DrawColoredPolygon(RoughCircle(center + new Vector2(-5f, 1f) * s, 3.4f * s, 9, 11, 0.12f), cut);
        c.DrawColoredPolygon(RoughCircle(center + new Vector2(5f, 1f) * s, 3.4f * s, 9, 17, 0.12f), cut);
        c.DrawColoredPolygon(new[]
        {
            center + new Vector2(0f, 5f) * s, center + new Vector2(2f, 11f) * s, center + new Vector2(-2f, 11f) * s
        }, cut);
        // Teeth strokes.
        c.DrawLine(center + new Vector2(-3f, 14f) * s, center + new Vector2(-3f, 18f) * s, cut, 1f * s, true);
        c.DrawLine(center + new Vector2(0f, 14f) * s, center + new Vector2(0f, 19f) * s, cut, 1f * s, true);
        c.DrawLine(center + new Vector2(3f, 14f) * s, center + new Vector2(3f, 18f) * s, cut, 1f * s, true);
    }

    /// <summary>Leaping buck silhouette with antlers. Scale 1 is about 56 px across.</summary>
    public static void DrawFlyingBuck(CanvasItem c, Vector2 pos, float scale, Color color, bool facingRight = true)
    {
        float d = facingRight ? 1f : -1f;
        Vector2 P(float x, float y) => pos + new Vector2(x * d * scale, y * scale);

        // Body.
        var body = new[]
        {
            P(-14, -2), P(-9, -6), P(2, -6), P(11, -4), P(15, 0), P(11, 5), P(0, 6), P(-10, 4), P(-15, 2)
        };
        c.DrawColoredPolygon(body, color);
        // Neck and head.
        var neck = new[] { P(9, -5), P(14, -12), P(20, -13), P(22, -9), P(17, -5), P(13, 0) };
        c.DrawColoredPolygon(neck, color);
        var head = new[] { P(19, -14), P(26, -13), P(29, -10), P(25, -7), P(19, -8) };
        c.DrawColoredPolygon(head, color);
        // Antlers.
        c.DrawPolyline(new[] { P(21, -14), P(20, -22), P(16, -28) }, color, 1.8f * scale, true);
        c.DrawLine(P(20, -20), P(25, -25), color, 1.6f * scale, true);
        c.DrawLine(P(21, -17), P(28, -20), color, 1.6f * scale, true);
        c.DrawLine(P(18, -24), P(11, -26), color, 1.5f * scale, true);
        // Front legs stretched forward, back legs stretched back.
        c.DrawPolyline(new[] { P(10, 3), P(18, 8), P(24, 12) }, color, 2.6f * scale, true);
        c.DrawPolyline(new[] { P(8, 5), P(14, 12), P(17, 16) }, color, 2.4f * scale, true);
        c.DrawPolyline(new[] { P(-10, 3), P(-18, 8), P(-25, 10) }, color, 2.6f * scale, true);
        c.DrawPolyline(new[] { P(-8, 5), P(-15, 12), P(-22, 15) }, color, 2.4f * scale, true);
        // Tail and a cut line in the body.
        c.DrawLine(P(-14, -2), P(-18, -7), color, 1.8f * scale, true);
        c.DrawLine(P(-6, -3), P(6, -2), color, 1.2f * scale, true);
    }

    /// <summary>Distant church spire with a cross and one lit window.</summary>
    public static void DrawChurchSpire(CanvasItem c, Vector2 basePos, float scale, Color ink, Color window)
    {
        float s = scale;
        Vector2 P(float x, float y) => basePos + new Vector2(x * s, -y * s);
        var tower = new[] { P(-16, 0), P(-13, 58), P(13, 58), P(16, 0) };
        c.DrawColoredPolygon(tower, ink);
        var spire = new[] { P(-14, 58), P(0, 128), P(14, 58) };
        c.DrawColoredPolygon(spire, ink);
        c.DrawLine(P(0, 126), P(0, 154), ink, 2.6f * s, true);
        c.DrawLine(P(-8, 140), P(8, 140), ink, 2.2f * s, true);
        // Buttresses.
        c.DrawColoredPolygon(new[] { P(-23, 0), P(-23, 24), P(-15, 34), P(-15, 0) }, ink);
        c.DrawColoredPolygon(new[] { P(23, 0), P(23, 24), P(15, 34), P(15, 0) }, ink);
        // Lit window (the one warm point in the night).
        c.DrawColoredPolygon(new[] { P(-3, 26), P(-3, 40), P(0, 46), P(3, 40), P(3, 26) }, window);
        // Hatch lines on the tower.
        for (int i = 0; i < 4; i++)
            c.DrawLine(P(-10 + i * 5, 2), P(-10 + i * 5, 52), WithAlpha(MoonHalo, 0.25f), 1f, true);
    }

    /// <summary>Gallows on the heath silhouette.</summary>
    public static void DrawGallows(CanvasItem c, Vector2 basePos, float scale, Color ink)
    {
        float s = scale;
        Vector2 P(float x, float y) => basePos + new Vector2(x * s, -y * s);
        Color rim = WithAlpha(MoonHalo, 0.4f);
        c.DrawLine(P(2.2f, 0), P(2.2f, 86), rim, 1.4f * s, true);
        c.DrawLine(P(2, 88.2f), P(46, 88.2f), rim, 1.4f * s, true);
        c.DrawLine(P(0, 0), P(0, 88), ink, 5f * s, true);
        c.DrawLine(P(0, 86), P(46, 86), ink, 5f * s, true);
        c.DrawLine(P(4, 70), P(26, 86), ink, 3f * s, true);
        c.DrawLine(P(34, 86), P(34, 66), ink, 2f * s, true);
        c.DrawPolyline(new[] { P(34, 66), P(34, 60), P(38, 58), P(35, 52), P(31, 56), P(34, 60) }, ink, 2.2f * s, true);
        // Crows.
        c.DrawPolyline(new[] { P(52, 96), P(57, 92), P(61, 96), P(65, 92), P(70, 96) }, ink, 1.6f * s, true);
    }

    /// <summary>Small woodcut crow in flight (two bent wing strokes).</summary>
    public static void DrawCrow(CanvasItem c, Vector2 pos, float size, Color color)
    {
        c.DrawPolyline(new[]
        {
            pos + new Vector2(-size, -size * 0.15f), pos + new Vector2(-size * 0.4f, -size * 0.5f),
            pos, pos + new Vector2(size * 0.4f, -size * 0.5f), pos + new Vector2(size, -size * 0.15f)
        }, color, 1.6f, true);
    }

    /// <summary>Hand-printed pin / nail head.</summary>
    public static void DrawPin(CanvasItem c, Vector2 pos, float radius, int seed)
    {
        c.DrawCircle(pos + new Vector2(1.6f, 2.2f), radius + 0.5f, new Color(0f, 0f, 0f, 0.35f));
        c.DrawColoredPolygon(RoughCircle(pos, radius, 10, seed, 0.12f), SealRed);
        c.DrawPolyline(Closed(RoughCircle(pos, radius, 10, seed, 0.12f)), Ink, 1.4f, true);
        c.DrawCircle(pos + new Vector2(-radius * 0.3f, -radius * 0.3f), radius * 0.22f, WithAlpha(Bone, 0.8f));
    }

    /// <summary>
    /// A torn chapbook page: drop shadow, deckled outline with a few rips, stained paper,
    /// double ink rule and optional pins.
    /// </summary>
    public static void DrawTornPage(CanvasItem c, Rect2 rect, Color paper, Color ink, int seed, float innerInset = 8f, float stain = 0.08f)
    {
        Vector2[] edge = TornEdge(rect, seed, 2.2f);
        var shadow = new Vector2[edge.Length];
        for (int i = 0; i < edge.Length; i++) shadow[i] = edge[i] + new Vector2(5f, 6f);
        c.DrawColoredPolygon(shadow, new Color(0f, 0f, 0f, 0.42f));
        c.DrawColoredPolygon(edge, paper);

        // Paper grain: a few faint stains and flecks.
        var inner = rect.Grow(-innerInset - 3f);
        for (int i = 0; i < 5; i++)
        {
            float rx = inner.Position.X + Hash(seed + i * 13) * inner.Size.X;
            float ry = inner.Position.Y + Hash(seed + i * 29 + 7) * inner.Size.Y;
            c.DrawCircle(new Vector2(rx, ry), 8f + Hash(seed + i) * 14f, WithAlpha(ParchmentShade, stain * 0.7f));
        }
        for (int i = 0; i < 40; i++)
        {
            float fx = rect.Position.X + 6f + Hash(seed + i * 5 + 1) * (rect.Size.X - 12f);
            float fy = rect.Position.Y + 6f + Hash(seed + i * 7 + 3) * (rect.Size.Y - 12f);
            c.DrawCircle(new Vector2(fx, fy), 0.8f, WithAlpha(Ink, 0.16f));
        }

        // Ink rules.
        var outer = RoughRect(inner, seed + 101, 1.4f, 20f);
        c.DrawPolyline(Closed(outer), ink, 2.2f, true);
        var innerLine = RoughRect(inner.Grow(-4f), seed + 211, 1.0f, 22f);
        c.DrawPolyline(Closed(innerLine), WithAlpha(ink, 0.65f), 1f, true);
    }

    public static Vector2[] TornEdge(Rect2 rect, int seed, float amp)
    {
        var pts = new List<Vector2>();
        float x0 = rect.Position.X, y0 = rect.Position.Y, x1 = rect.End.X, y1 = rect.End.Y;
        int i = 0;
        float step = 18f;
        for (float x = x0; x < x1; x += step) pts.Add(new Vector2(x, y0 + Jitter(seed + i++ * 3, amp)));
        pts.Add(new Vector2(x1 - Jitter(seed + 900, amp), y0 + Jitter(seed + i++, amp * 1.6f)));
        for (float y = y0 + step; y < y1; y += step) pts.Add(new Vector2(x1 + Jitter(seed + i++ * 5, amp * 1.3f), y));
        // A small tear on the bottom-right corner.
        pts.Add(new Vector2(x1 - Jitter(seed + 910, amp * 3f), y1 + Jitter(seed + i++, amp)));
        for (float x = x1 - step; x > x0; x -= step) pts.Add(new Vector2(x, y1 + Jitter(seed + i++ * 7, amp * 1.2f)));
        pts.Add(new Vector2(x0 + Jitter(seed + 920, amp), y1 + Jitter(seed + i++, amp)));
        for (float y = y1 - step; y > y0; y -= step) pts.Add(new Vector2(x0 + Jitter(seed + i++ * 11, amp * 1.3f), y));
        return pts.ToArray();
    }

    /// <summary>Wax-sealed ribbon / stamp used for rarity marks and pile counters.</summary>
    public static void DrawRibbon(CanvasItem c, Rect2 rect, Color fill, Color ink, int seed)
    {
        // Swallow-tail ends.
        float notch = rect.Size.Y * 0.32f;
        var pts = new[]
        {
            new Vector2(rect.Position.X, rect.Position.Y),
            new Vector2(rect.End.X, rect.Position.Y + Jitter(seed, 1f)),
            new Vector2(rect.End.X, rect.End.Y + Jitter(seed + 1, 1f)),
            new Vector2(rect.Position.X + notch, rect.End.Y - rect.Size.Y * 0.5f),
            new Vector2(rect.Position.X, rect.End.Y),
            new Vector2(rect.Position.X + notch * 0.6f, rect.Position.Y + rect.Size.Y * 0.5f)
        };
        c.DrawColoredPolygon(pts, fill);
        c.DrawPolyline(Closed(pts), ink, 1.6f, true);
        c.DrawLine(new Vector2(rect.Position.X + 7f, rect.Position.Y + 3f), new Vector2(rect.End.X - 4f, rect.Position.Y + 3f + Jitter(seed + 4, 0.6f)), WithAlpha(ink, 0.35f), 1f, true);
    }
}
