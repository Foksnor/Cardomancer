using System;
using System.Collections.Generic;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// Shared look for the "Het Register" concept: 18th-century paperwork, iron-gall ink,
/// sealing wax, ledger ruling and stamped impressions. Fonts ship in assets/fonts under the OFL.
/// </summary>
public static class RegisterTheme
{
    // Paper and ink.
    public static readonly Color Ink = new("#2c1e12");
    public static readonly Color InkSoft = new("#5a442d");
    public static readonly Color InkFaint = new("#8a7457");
    public static readonly Color Parchment = new("#ecdbb6");
    public static readonly Color ParchmentLight = new("#f5e8c9");
    public static readonly Color ParchmentDark = new("#d9c398");
    public static readonly Color LedgerPaper = new("#e4d2a9");
    public static readonly Color LedgerRule = new("#b6a079");
    public static readonly Color Cloth = new("#d5bf92");
    public static readonly Color ClothDark = new("#c2a771");
    public static readonly Color DeskDark = new("#23170f");
    public static readonly Color CreamText = new("#f7ecd2");
    public static readonly Color CardPaper = new("#f0e1bd");
    public static readonly Color CardPaperDark = new("#e1cc9f");

    // Stamp inks and wax.
    public static readonly Color WaxRed = new("#9a2f24");
    public static readonly Color WaxRedDark = new("#6f1e17");
    public static readonly Color WaxRedLight = new("#c2503c");
    public static readonly Color StampBlue = new("#3e6178");
    public static readonly Color StampBlueDark = new("#2b475b");
    public static readonly Color Ochre = new("#a6782f");
    public static readonly Color OchreDark = new("#7d5a22");
    public static readonly Color OchreLight = new("#d7b262");
    public static readonly Color Olive = new("#556747");
    public static readonly Color Verdigris = new("#3f6b66");
    public static readonly Color Violet = new("#5c466f");
    public static readonly Color Soot = new("#4c4238");
    public static readonly Color ThreadRed = new("#a33227");

    private static readonly Dictionary<string, Font> FontCache = new();

    public static Font TitleFont => LoadFont("IMFellEnglishSC.ttf");
    public static Font BodyFont => LoadFont("EBGaramond.ttf");
    public static Font BodyItalicFont => LoadFont("EBGaramond-Italic.ttf");
    public static Font TypewriterFont => LoadFont("CourierPrime-Regular.ttf");
    public static Font TypewriterBoldFont => LoadFont("CourierPrime-Bold.ttf");
    public static Font HandFont => LoadFont("Caveat.ttf");

    public static Font BodyBoldFont
    {
        get
        {
            const string key = "body-bold";
            if (FontCache.TryGetValue(key, out var cached)) return cached;
            var bold = new FontVariation
            {
                BaseFont = BodyFont,
                VariationEmbolden = 0.72f
            };
            FontCache[key] = bold;
            return bold;
        }
    }

    private static Font LoadFont(string file)
    {
        if (FontCache.TryGetValue(file, out var cached)) return cached;
        var font = new FontFile();
        Error err = font.LoadDynamicFont("res://assets/fonts/" + file);
        if (err != Error.Ok)
        {
            GD.PushError($"Could not load theme font {file}: {err}");
            FontCache[file] = ThemeDB.FallbackFont;
            return ThemeDB.FallbackFont;
        }
        FontCache[file] = font;
        return font;
    }

    // ---------------------------------------------------------------- deterministic noise

    public static float Hash01(int seed)
    {
        unchecked
        {
            uint x = (uint)seed;
            x ^= x >> 16;
            x *= 0x7feb352dU;
            x ^= x >> 15;
            x *= 0x846ca68bU;
            x ^= x >> 16;
            return (x & 0xFFFFFF) / 16777216f;
        }
    }

    public static int SeedOf(string text)
    {
        unchecked
        {
            int h = 17;
            foreach (char c in text) h = h * 31 + c;
            return h;
        }
    }

    // ---------------------------------------------------------------- deckled paper shapes

    public static Vector2[] DeckledPoints(Rect2 rect, int seed, float jitter, float step = 8f)
    {
        var pts = new List<Vector2>();
        Vector2 tl = rect.Position;
        Vector2 tr = new(rect.End.X, rect.Position.Y);
        Vector2 br = rect.End;
        Vector2 bl = new(rect.Position.X, rect.End.Y);
        AddDeckleEdge(pts, tl, tr, new Vector2(0, 1), seed, jitter, step);
        AddDeckleEdge(pts, tr, br, new Vector2(-1, 0), seed + 101, jitter, step);
        AddDeckleEdge(pts, br, bl, new Vector2(0, -1), seed + 211, jitter, step);
        AddDeckleEdge(pts, bl, tl, new Vector2(1, 0), seed + 307, jitter, step);
        return pts.ToArray();
    }

    private static void AddDeckleEdge(List<Vector2> pts, Vector2 a, Vector2 b, Vector2 inward, int seed, float jitter, float step)
    {
        float len = a.DistanceTo(b);
        if (len < 0.5f) return;
        int n = Math.Max(2, Mathf.CeilToInt(len / step));
        Vector2 dir = (b - a) / len;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float depth = jitter * (0.12f + 0.88f * Hash01(seed + i * 37));
            float slide = (Hash01(seed + i * 91 + 5) - 0.5f) * 1.6f;
            pts.Add(a.Lerp(b, t) + inward * depth + dir * slide);
        }
    }

    public static Vector2[] Closed(Vector2[] points)
    {
        var closed = new Vector2[points.Length + 1];
        Array.Copy(points, closed, points.Length);
        closed[^1] = points[0];
        return closed;
    }

    public static void DrawDeckled(CanvasItem ci, Rect2 rect, Color fill, int seed, float jitter, float step = 8f)
    {
        ci.DrawColoredPolygon(DeckledPoints(rect, seed, jitter, step), fill);
    }

    public static void DrawDeckledOutline(CanvasItem ci, Rect2 rect, Color color, float width, int seed, float jitter, float step = 8f)
    {
        var pts = DeckledPoints(rect, seed, jitter, step);
        ci.DrawPolyline(Closed(pts), color, width, true);
    }

    public static void DrawPaperSpecks(CanvasItem ci, Rect2 rect, int seed, int count, Color color, float maxRadius = 1.4f)
    {
        for (int i = 0; i < count; i++)
        {
            float x = rect.Position.X + Hash01(seed + i * 13) * rect.Size.X;
            float y = rect.Position.Y + Hash01(seed + i * 29 + 7) * rect.Size.Y;
            float r = 0.4f + Hash01(seed + i * 47 + 3) * maxRadius;
            float a = color.A * (0.25f + 0.75f * Hash01(seed + i * 71 + 11));
            ci.DrawCircle(new Vector2(x, y), r, new Color(color, a));
        }
    }

    // ---------------------------------------------------------------- text helpers

    public static string FitText(string text, Font font, int size, float width)
    {
        if (width <= 10f) return text;
        if (font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X <= width) return text;
        string t = text;
        while (t.Length > 1 && font.GetStringSize(t + "...", HorizontalAlignment.Left, -1, size).X > width)
            t = t[..^1];
        return t + "...";
    }

    public static void DrawCenteredText(CanvasItem ci, Font font, string text, Vector2 center, int size, Color color)
    {
        float w = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        float baseline = center.Y + (font.GetAscent(size) - font.GetDescent(size)) * 0.5f - 0.5f;
        ci.DrawString(font, new Vector2(center.X - w * 0.5f, baseline), text, HorizontalAlignment.Left, -1, size, color);
    }

    public static void DrawTag(CanvasItem ci, string text, Font font, int fontSize, Vector2 center, Color fill, Color border, Color textColor, float padX = 7f, float height = 18f)
    {
        float tw = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X;
        float w = tw + padX * 2f;
        var rect = new Rect2(Mathf.Round(center.X - w * 0.5f), Mathf.Round(center.Y - height * 0.5f), Mathf.Round(w), height);
        ci.DrawRect(rect, fill);
        ci.DrawRect(rect, border, false, 1f);
        float baseline = center.Y + (font.GetAscent(fontSize) - font.GetDescent(fontSize)) * 0.5f - 0.5f;
        ci.DrawString(font, new Vector2(rect.Position.X + padX, baseline), text, HorizontalAlignment.Left, -1, fontSize, textColor);
    }

    // ---------------------------------------------------------------- wax, pins, threads

    public static void DrawWaxSeal(CanvasItem ci, Vector2 center, float radius, Color color, int markCount = 1, bool ribbon = false, bool goldRing = false, bool buck = false, int seed = 7, float ribbonLen = 1.35f)
    {
        Color rim = color.Darkened(0.35f);
        Color cream = CreamText;
        if (ribbon)
        {
            float r = radius;
            float len = ribbonLen;
            Vector2[] left =
            {
                center + new Vector2(-0.34f * r, 0.45f * r),
                center + new Vector2(-0.62f * r, len * r),
                center + new Vector2(-0.18f * r, len * r - 0.24f * r),
                center + new Vector2(0.02f * r, len * r),
                center + new Vector2(-0.02f * r, 0.55f * r)
            };
            Vector2[] right =
            {
                center + new Vector2(0.34f * r, 0.45f * r),
                center + new Vector2(0.62f * r, len * r),
                center + new Vector2(0.18f * r, len * r - 0.24f * r),
                center + new Vector2(-0.02f * r, len * r),
                center + new Vector2(0.02f * r, 0.55f * r)
            };
            Color ribbonColor = color.Darkened(0.12f);
            ci.DrawColoredPolygon(left, ribbonColor);
            ci.DrawColoredPolygon(right, ribbonColor.Darkened(0.08f));
            ci.DrawPolyline(Closed(left), new Color(rim, 0.7f), 1f, true);
            ci.DrawPolyline(Closed(right), new Color(rim, 0.7f), 1f, true);
        }

        int n = 28;
        var pts = new Vector2[n];
        for (int k = 0; k < n; k++)
        {
            float a = k * Mathf.Tau / n;
            float wobble = 0.93f + 0.09f * Hash01(seed + k * 53);
            pts[k] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * wobble;
        }
        ci.DrawColoredPolygon(pts, color);
        ci.DrawPolyline(Closed(pts), rim, 1.5f, true);
        ci.DrawArc(center, radius * 0.7f, 0, Mathf.Tau, 28, new Color(1f, 0.95f, 0.85f, 0.45f), 1.1f, true);
        ci.DrawArc(center, radius * 0.84f, Mathf.Pi * 1.05f, Mathf.Pi * 1.55f, 12, new Color(1f, 0.97f, 0.9f, 0.35f), Mathf.Max(1.2f, radius * 0.14f), true);
        if (goldRing)
            ci.DrawArc(center, radius * 0.96f, 0, Mathf.Tau, 32, new Color(OchreLight, 0.9f), 1.5f, true);

        if (buck)
        {
            DrawBuckMark(ci, center - new Vector2(0, radius * 0.08f), radius * 0.62f, cream);
            return;
        }

        if (markCount == 1)
        {
            DrawDiamond(ci, center, radius * 0.28f, new Color(cream, 0.9f));
        }
        else if (markCount == 2)
        {
            ci.DrawCircle(center + new Vector2(-radius * 0.22f, 0), radius * 0.16f, new Color(cream, 0.9f));
            ci.DrawCircle(center + new Vector2(radius * 0.22f, 0), radius * 0.16f, new Color(cream, 0.9f));
        }
        else
        {
            ci.DrawCircle(center + new Vector2(0, -radius * 0.24f), radius * 0.14f, new Color(cream, 0.9f));
            ci.DrawCircle(center + new Vector2(-radius * 0.24f, radius * 0.2f), radius * 0.14f, new Color(cream, 0.9f));
            ci.DrawCircle(center + new Vector2(radius * 0.24f, radius * 0.2f), radius * 0.14f, new Color(cream, 0.9f));
        }
    }

    public static void DrawBuckMark(CanvasItem ci, Vector2 c, float r, Color color)
    {
        float w = Mathf.Max(1.4f, r * 0.13f);
        // Antlers.
        ci.DrawLine(c + new Vector2(-0.18f * r, -0.1f * r), c + new Vector2(-0.6f * r, -0.85f * r), color, w, true);
        ci.DrawLine(c + new Vector2(-0.42f * r, -0.5f * r), c + new Vector2(-0.95f * r, -0.55f * r), color, w, true);
        ci.DrawLine(c + new Vector2(-0.6f * r, -0.85f * r), c + new Vector2(-0.62f * r, -1.25f * r), color, w, true);
        ci.DrawLine(c + new Vector2(0.18f * r, -0.1f * r), c + new Vector2(0.6f * r, -0.85f * r), color, w, true);
        ci.DrawLine(c + new Vector2(0.42f * r, -0.5f * r), c + new Vector2(0.95f * r, -0.55f * r), color, w, true);
        ci.DrawLine(c + new Vector2(0.6f * r, -0.85f * r), c + new Vector2(0.62f * r, -1.25f * r), color, w, true);
        // Head.
        Vector2[] head =
        {
            c + new Vector2(-0.3f * r, 0.18f * r),
            c + new Vector2(-0.2f * r, -0.08f * r),
            c + new Vector2(0.2f * r, -0.08f * r),
            c + new Vector2(0.3f * r, 0.18f * r),
            c + new Vector2(0.2f * r, 0.72f * r),
            c + new Vector2(0, 0.98f * r),
            c + new Vector2(-0.2f * r, 0.72f * r)
        };
        ci.DrawColoredPolygon(head, color);
        ci.DrawCircle(c + new Vector2(-0.42f * r, 0.05f * r), 0.15f * r, color);
        ci.DrawCircle(c + new Vector2(0.42f * r, 0.05f * r), 0.15f * r, color);
    }

    public static void DrawDiamond(CanvasItem ci, Vector2 center, float radius, Color color)
    {
        Vector2[] pts =
        {
            center + new Vector2(0, -radius),
            center + new Vector2(radius, 0),
            center + new Vector2(0, radius),
            center + new Vector2(-radius, 0)
        };
        ci.DrawColoredPolygon(pts, color);
    }

    public static void DrawDashedPolyline(CanvasItem ci, IReadOnlyList<Vector2> points, Color color, float width, float dash = 7f, float gap = 5f, bool closed = false)
    {
        if (points.Count < 2) return;
        float pattern = dash + gap;
        float phase = 0f;
        int segments = closed ? points.Count : points.Count - 1;
        for (int s = 0; s < segments; s++)
        {
            Vector2 a = points[s];
            Vector2 b = points[(s + 1) % points.Count];
            Vector2 delta = b - a;
            float len = delta.Length();
            if (len < 0.01f) continue;
            Vector2 dir = delta / len;
            float pos = 0f;
            while (pos < len - 0.01f)
            {
                float inPattern = phase % pattern;
                if (inPattern < dash)
                {
                    float run = Math.Min(dash - inPattern, len - pos);
                    ci.DrawLine(a + dir * pos, a + dir * (pos + run), color, width, true);
                    pos += run;
                    phase += run;
                }
                else
                {
                    float skip = Math.Min(pattern - inPattern, len - pos);
                    pos += skip;
                    phase += skip;
                }
            }
        }
    }

    public static void DrawDashedRect(CanvasItem ci, Rect2 rect, Color color, float width, float dash = 7f, float gap = 5f)
    {
        Vector2[] pts =
        {
            rect.Position, new Vector2(rect.End.X, rect.Position.Y), rect.End, new Vector2(rect.Position.X, rect.End.Y)
        };
        DrawDashedPolyline(ci, pts, color, width, dash, gap, closed: true);
    }

    public static StyleBoxFlat SlipStyle()
    {
        return new StyleBoxFlat
        {
            BgColor = ParchmentLight,
            BorderColor = new Color(Ink, 0.75f),
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 2,
            CornerRadiusTopRight = 2,
            CornerRadiusBottomLeft = 2,
            CornerRadiusBottomRight = 2,
            ShadowColor = new Color(0.08f, 0.05f, 0.03f, 0.35f),
            ShadowSize = 3,
            ShadowOffset = new Vector2(1.5f, 2.5f)
        };
    }
}

/// <summary>The ledger sheet and desk behind the board, slots and hand.</summary>
public partial class RegisterBackdrop : Control
{
    public const float LedgerTop = 414f;

    public override void _Draw()
    {
        float w = Size.X;
        float h = Size.Y;
        DrawRect(new Rect2(0, 0, w, h), RegisterTheme.DeskDark);

        // Ledger paper sheet.
        var sheet = new Rect2(0, LedgerTop, w, h - LedgerTop);
        DrawRect(sheet, RegisterTheme.LedgerPaper);

        // Age bands and foxing.
        DrawRect(new Rect2(0, LedgerTop, w, 14), new Color(RegisterTheme.OchreDark, 0.10f));
        DrawRect(new Rect2(0, h - 22, w, 22), new Color(RegisterTheme.Ink, 0.08f));
        DrawRect(new Rect2(w - 16, LedgerTop, 16, h - LedgerTop), new Color(RegisterTheme.Ink, 0.07f));
        RegisterTheme.DrawPaperSpecks(this, sheet, 91, 150, new Color(RegisterTheme.InkSoft, 0.16f), 1.8f);

        // Coffee ring on the ledger.
        DrawArc(new Vector2(905, 655), 46f, 0.2f, Mathf.Tau - 0.5f, 40, new Color(RegisterTheme.InkSoft, 0.10f), 4f, true);
        DrawArc(new Vector2(905, 655), 42f, 0.6f, Mathf.Tau - 0.2f, 40, new Color(RegisterTheme.InkSoft, 0.06f), 2f, true);

        // Ruled ledger lines.
        for (float y = 443f; y < h - 2f; y += 24f)
            DrawLine(new Vector2(0, y), new Vector2(w, y), new Color(RegisterTheme.LedgerRule, 0.30f), 1f);

        // Double red margin between the slot register and the loose hand slips.
        DrawLine(new Vector2(320, LedgerTop + 6), new Vector2(320, h), new Color(RegisterTheme.ThreadRed, 0.50f), 1.4f);
        DrawLine(new Vector2(324, LedgerTop + 6), new Vector2(324, h), new Color(RegisterTheme.ThreadRed, 0.22f), 1f);

        // Header rule under the "Active Slots" heading and a faint column line between slot columns.
        DrawLine(new Vector2(10, 441), new Vector2(314, 441), new Color(RegisterTheme.Ink, 0.55f), 1.5f);
        DrawLine(new Vector2(10, 444), new Vector2(314, 444), new Color(RegisterTheme.Ink, 0.28f), 1f);
        DrawLine(new Vector2(160, 447), new Vector2(160, 686), new Color(RegisterTheme.LedgerRule, 0.40f), 1f);

        // Top-right corner of the sheet: stitched thread corner and a small crossed-out tally.
        RegisterTheme.DrawDashedPolyline(this, new[]
        {
            new Vector2(w - 150, LedgerTop + 8), new Vector2(w - 14, LedgerTop + 8), new Vector2(w - 14, LedgerTop + 54)
        }, new Color(RegisterTheme.ThreadRed, 0.42f), 1.6f, 6f, 5f);
        Color tally = new(RegisterTheme.InkSoft, 0.40f);
        for (int i = 0; i < 4; i++)
            DrawLine(new Vector2(w - 78 + i * 8, 424), new Vector2(w - 80 + i * 8, 446), tally, 1.8f, true);
        DrawLine(new Vector2(w - 90, 440), new Vector2(w - 48, 428), new Color(RegisterTheme.ThreadRed, 0.55f), 2f, true);
    }
}

/// <summary>Double-ruled dossier frame, wax seal and watermark drawn over an overlay panel.</summary>
public partial class OverlayOrnament : Control
{
    public Color SealColor { get; set; } = RegisterTheme.WaxRed;
    public bool Ribbon { get; set; } = true;
    public bool ShowCrest { get; set; }

    public override void _Draw()
    {
        float w = Size.X;
        float h = Size.Y;
        if (w < 20f || h < 20f) return;

        // Inner double rule.
        DrawRect(new Rect2(8, 8, w - 16, h - 16), new Color(RegisterTheme.Ink, 0.55f), false, 1.6f);
        DrawRect(new Rect2(12, 12, w - 24, h - 24), new Color(RegisterTheme.Ink, 0.28f), false, 1f);

        // Corner ornaments.
        DrawCorner(new Vector2(20, 20), 1, 1);
        DrawCorner(new Vector2(w - 20, 20), -1, 1);
        DrawCorner(new Vector2(20, h - 20), 1, -1);
        DrawCorner(new Vector2(w - 20, h - 20), -1, -1);

        // Red thread stitched along the left edge.
        RegisterTheme.DrawDashedPolyline(this, new[]
        {
            new Vector2(3, 40), new Vector2(3, h - 40)
        }, new Color(RegisterTheme.ThreadRed, 0.75f), 2.2f, 8f, 5f);

        // Large title-page crest for the opening dossier.
        if (ShowCrest)
        {
            Vector2 c = new(w * 0.5f, h * 0.52f);
            Color ring = new(RegisterTheme.OchreDark, 0.34f);
            DrawArc(c, 60f, 0, Mathf.Tau, 56, ring, 2.6f, true);
            DrawArc(c, 54f, 0, Mathf.Tau, 48, new Color(RegisterTheme.OchreDark, 0.22f), 1.2f, true);
            for (int k = 0; k < 24; k++)
            {
                float a = k * Mathf.Tau / 24f;
                Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
                DrawLine(c + dir * 60f, c + dir * (k % 2 == 0 ? 68f : 64f), ring, 1.6f, true);
            }
            DrawCircle(c, 45f, new Color(RegisterTheme.ParchmentLight, 0.55f));
            RegisterTheme.DrawWaxSeal(this, c, 39f, SealColor, markCount: 3, ribbon: true, goldRing: true, buck: true, seed: 77, ribbonLen: 1.9f);
            foreach (int side in new[] { -1, 1 })
            {
                RegisterTheme.DrawDashedPolyline(this, new[]
                {
                    c + new Vector2(side * 82f, -8f), c + new Vector2(side * 142f, -8f)
                }, new Color(RegisterTheme.ThreadRed, 0.50f), 1.8f, 7f, 5f);
                RegisterTheme.DrawDiamond(this, c + new Vector2(side * 150f, -8f), 5f, new Color(RegisterTheme.OchreDark, 0.55f));
                RegisterTheme.DrawDiamond(this, c + new Vector2(side * 162f, -8f), 3.5f, new Color(RegisterTheme.OchreDark, 0.38f));
            }
        }

        // Wax seal holding the top-right corner.
        RegisterTheme.DrawWaxSeal(this, new Vector2(w - 12, 22), 21f, SealColor, markCount: 3, ribbon: Ribbon, goldRing: true, buck: true, seed: 43, ribbonLen: 2.0f);
    }

    private void DrawCorner(Vector2 origin, int sx, int sy)
    {
        Color ink = new(RegisterTheme.Ink, 0.55f);
        DrawLine(origin, origin + new Vector2(22 * sx, 0), ink, 1.8f);
        DrawLine(origin, origin + new Vector2(0, 22 * sy), ink, 1.8f);
        DrawLine(origin + new Vector2(8 * sx, 0), origin + new Vector2(8 * sx, 8 * sy), new Color(RegisterTheme.OchreDark, 0.6f), 1.5f);
        DrawLine(origin + new Vector2(0, 8 * sy), origin + new Vector2(8 * sx, 8 * sy), new Color(RegisterTheme.OchreDark, 0.6f), 1.5f);
    }
}
