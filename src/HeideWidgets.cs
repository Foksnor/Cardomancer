using Godot;

namespace Cardomancer.Game;

/// <summary>
/// Layered paper-cut heath behind the board: dusk sky, moon, church spire, rolling hills,
/// sparse trees and drifting fog with slow fireflies. Purely decorative.
/// </summary>
public partial class HeathBackdrop : Control
{
    private const float Width = 1280f;
    private const float Height = 412f;

    private static readonly (float X, float Y, float Size)[] Stars =
    {
        (64, 44, 3f), (148, 88, 2.2f), (232, 34, 2.6f), (310, 104, 2f), (392, 58, 2.8f),
        (470, 122, 2f), (548, 30, 2.4f), (622, 86, 3f), (706, 48, 2.2f), (780, 110, 2.6f),
        (846, 36, 2f), (920, 78, 2.8f), (1012, 40, 2.2f), (1128, 64, 3f), (1196, 112, 2f),
        (1246, 48, 2.4f), (188, 140, 1.8f), (672, 154, 2f), (964, 146, 1.8f), (1120, 156, 2.2f)
    };

    private static readonly (float X, float Y, float Phase, float Speed)[] Fireflies =
    {
        (120, 300, 0.4f, 0.55f), (210, 260, 1.7f, 0.42f), (286, 336, 2.9f, 0.5f), (348, 232, 0.9f, 0.38f),
        (430, 310, 4.1f, 0.6f), (512, 250, 2.2f, 0.45f), (590, 344, 5.3f, 0.52f), (668, 286, 1.2f, 0.4f),
        (760, 330, 3.4f, 0.58f), (842, 246, 0.2f, 0.44f), (920, 318, 4.6f, 0.5f), (1002, 270, 2.6f, 0.36f),
        (1084, 330, 5.8f, 0.54f), (1152, 292, 1.4f, 0.4f), (1224, 344, 3.8f, 0.48f), (62, 348, 2.4f, 0.42f)
    };

    private double _time;
    private Vector2[] _farHill = System.Array.Empty<Vector2>();
    private Vector2[] _midHill = System.Array.Empty<Vector2>();
    private Vector2[] _nearHill = System.Array.Empty<Vector2>();
    private Vector2[] _foreHill = System.Array.Empty<Vector2>();

    public HeathBackdrop()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Position = Vector2.Zero;
        Size = new Vector2(Width, Height);
        _farHill = BuildHill(268f, 26f, 0.0042f, 0.4f);
        _midHill = BuildHill(306f, 30f, 0.0052f, 2.1f);
        _nearHill = BuildHill(346f, 28f, 0.0062f, 4.0f);
        _foreHill = BuildHill(374f, 13f, 0.0075f, 1.3f);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        QueueRedraw();
    }

    private static Vector2[] BuildHill(float baseY, float amp, float freq, float phase)
    {
        int count = (int)(Width / 24f) + 1;
        var points = new Vector2[count + 2];
        for (int i = 0; i < count; i++)
        {
            float x = i * (Width / (count - 1));
            float y = baseY
                + Mathf.Sin(x * freq + phase) * amp
                + Mathf.Sin(x * freq * 2.3f + phase * 1.7f) * amp * 0.34f
                + Mathf.Sin(x * freq * 0.45f + phase * 0.6f) * amp * 0.5f;
            points[i] = new Vector2(x, y);
        }
        points[count] = new Vector2(Width, Height);
        points[count + 1] = new Vector2(0f, Height);
        return points;
    }

    public override void _Draw()
    {
        DrawSky();
        DrawStars();
        DrawMoon();
        DrawFarLayer();
        DrawMidLayer();
        DrawFogBands(0.42f, 0.55f);
        DrawNearLayer();
        DrawForeground();
        DrawFogBands(0.0f, 0.42f);
        DrawFireflies();
    }

    private void DrawSky()
    {
        Color top = new("#2c2a3c");
        Color mid = new("#555b70");
        Color low = new("#9ca79f");
        Color horizon = new("#c6cec2");
        const int bands = 36;
        float bandH = Height / bands;
        for (int i = 0; i < bands; i++)
        {
            float t = i / (float)(bands - 1);
            Color c = t < 0.45f ? top.Lerp(mid, t / 0.45f) : t < 0.8f ? mid.Lerp(low, (t - 0.45f) / 0.35f) : low.Lerp(horizon, (t - 0.8f) / 0.2f);
            DrawRect(new Rect2(0f, i * bandH, Width, bandH + 1f), c);
        }
    }

    private void DrawStars()
    {
        for (int i = 0; i < Stars.Length; i++)
        {
            var (x, y, size) = Stars[i];
            float twinkle = 0.45f + 0.4f * HeideStyle.Pulse(_time, 0.9f, i * 1.37f);
            Color c = HeideStyle.WithAlpha(HeideStyle.Bone, twinkle);
            HeideStyle.StitchStar(this, new Vector2(x, y), size, c, 1.4f);
        }
    }

    private void DrawMoon()
    {
        Vector2 center = new(1058f, 92f);
        DrawCircle(center, 82f, new Color(0.95f, 0.87f, 0.68f, 0.07f), true, -1f, true);
        DrawCircle(center, 62f, new Color(0.95f, 0.87f, 0.68f, 0.10f), true, -1f, true);
        DrawCircle(center, 44f, new Color(0.97f, 0.90f, 0.76f, 0.96f), true, -1f, true);
        // Soft folk marks on the moon.
        DrawCircle(center + new Vector2(-14f, -10f), 9f, new Color(0.82f, 0.72f, 0.55f, 0.5f), true, -1f, true);
        DrawCircle(center + new Vector2(12f, 12f), 6f, new Color(0.82f, 0.72f, 0.55f, 0.42f), true, -1f, true);
        DrawCircle(center + new Vector2(16f, -16f), 4f, new Color(0.82f, 0.72f, 0.55f, 0.38f), true, -1f, true);
        HeideStyle.StitchedFrame(this, new Rect2(center - new Vector2(54f, 54f), new Vector2(108f, 108f)), new Color(0.96f, 0.9f, 0.78f, 0.22f), 6f, 7f, 1.2f);
    }

    private void DrawFarLayer()
    {
        DrawColoredPolygon(_farHill, new Color("#6a6b80"));
        DrawChurch(new Vector2(1136f, 268f));
    }

    private void DrawChurch(Vector2 foot)
    {
        Color stone = new("#3c3a4e");
        Color stoneDark = new("#322f42");
        // Nave, tower and tall spire pointing at the moonlit sky.
        DrawRect(new Rect2(foot.X - 66f, foot.Y - 46f, 78f, 46f), stone);
        DrawColoredPolygon(new[]
        {
            new Vector2(foot.X - 72f, foot.Y - 46f), new Vector2(foot.X - 27f, foot.Y - 70f), new Vector2(foot.X + 18f, foot.Y - 46f)
        }, stoneDark);
        DrawRect(new Rect2(foot.X - 12f, foot.Y - 104f, 28f, 104f), stoneDark);
        DrawColoredPolygon(new[]
        {
            new Vector2(foot.X - 18f, foot.Y - 102f), new Vector2(foot.X + 2f, foot.Y - 166f), new Vector2(foot.X + 22f, foot.Y - 102f)
        }, stone);
        DrawLine(new Vector2(foot.X + 2f, foot.Y - 166f), new Vector2(foot.X + 2f, foot.Y - 182f), stone, 3f, true);
        DrawLine(new Vector2(foot.X - 5f, foot.Y - 175f), new Vector2(foot.X + 9f, foot.Y - 175f), stone, 3f, true);
        // One warm candle-lit window, the only ochre in the distance.
        float glow = 0.72f + 0.28f * HeideStyle.Pulse(_time, 1.6f);
        DrawCircle(new Vector2(foot.X + 2f, foot.Y - 76f), 8f, new Color(0.95f, 0.74f, 0.36f, 0.16f * glow), true, -1f, true);
        DrawRect(new Rect2(foot.X - 2f, foot.Y - 84f, 8f, 14f), new Color(0.95f, 0.76f, 0.4f, 0.88f * glow));
        // Churchyard wall.
        DrawRect(new Rect2(foot.X - 92f, foot.Y - 12f, 150f, 6f), stoneDark);
    }

    private void DrawMidLayer()
    {
        DrawColoredPolygon(_midHill, new Color("#5d5b74"));
        DrawTree(new Vector2(110f, 318f), 1.0f, new Color("#3f3d55"), 1f);
        DrawTree(new Vector2(176f, 310f), 0.72f, new Color("#444158"), 1f);
        DrawTree(new Vector2(1198f, 306f), 0.86f, new Color("#3f3d55"), 1f);
        DrawTree(new Vector2(1250f, 316f), 0.62f, new Color("#444158"), 1f);
    }

    private void DrawNearLayer()
    {
        DrawColoredPolygon(_nearHill, new Color("#44554a"));
        DrawTree(new Vector2(46f, 372f), 1.25f, new Color("#2e3b34"), 1.1f);
        DrawTree(new Vector2(240f, 372f), 0.9f, new Color("#2e3b34"), 1f);
        DrawTree(new Vector2(1104f, 372f), 1.05f, new Color("#2e3b34"), 1f);
        DrawTree(new Vector2(1246f, 366f), 0.74f, new Color("#2e3b34"), 1f);
    }

    private void DrawTree(Vector2 foot, float scale, Color color, float widthScale)
    {
        // Slender folk tree: trunk, antler-like branches and a few leaf tufts.
        float h = 92f * scale;
        Vector2 top = foot + new Vector2(4f * scale, -h);
        DrawLine(foot, top, color, 5f * widthScale * scale + 1.5f, true);
        DrawLine(foot + new Vector2(2f * scale, -h * 0.42f), foot + new Vector2(-22f * scale, -h * 0.72f), color, 3f * widthScale * scale + 1f, true);
        DrawLine(foot + new Vector2(3f * scale, -h * 0.56f), foot + new Vector2(28f * scale, -h * 0.84f), color, 3f * widthScale * scale + 1f, true);
        DrawLine(foot + new Vector2(-8f * scale, -h * 0.6f), foot + new Vector2(-18f * scale, -h * 0.94f), color, 2.4f * widthScale * scale + 0.8f, true);
        DrawLine(foot + new Vector2(14f * scale, -h * 0.72f), foot + new Vector2(16f * scale, -h * 1.04f), color, 2.4f * widthScale * scale + 0.8f, true);
        DrawCircle(top + new Vector2(-20f * scale, -h * 0.18f), 9f * scale, new Color(color, 0.82f), true, -1f, true);
        DrawCircle(top + new Vector2(18f * scale, -h * 0.02f), 8f * scale, new Color(color, 0.82f), true, -1f, true);
        DrawCircle(top + new Vector2(-2f * scale, -h * 0.12f), 11f * scale, new Color(color, 0.9f), true, -1f, true);
    }

    private void DrawFogBands(float start, float end)
    {
        const int bandCount = 3;
        for (int i = 0; i < bandCount; i++)
        {
            float t = (i + 0.5f) / bandCount;
            if (t < start || t > end) continue;
            float baseY = 236f + i * 34f;
            float thickness = 34f + i * 10f;
            float speed = 14f + i * 6f;
            float w = 520f + i * 120f;
            float span = Width + w;
            float x = ((float)_time * speed + i * 470f) % span - w;
            DrawFogBand(x, baseY, w, thickness, new Color(HeideStyle.Fog, 0.085f + i * 0.012f), i * 1.9f);
        }
    }

    private void DrawFogBand(float x, float baseY, float w, float thickness, Color color, float phase)
    {
        const int points = 14;
        var poly = new Vector2[points * 2];
        for (int i = 0; i < points; i++)
        {
            float u = i / (float)(points - 1);
            float px = x + u * w;
            float wave = Mathf.Sin(u * 5.2f + phase + (float)_time * 0.35f) * thickness * 0.22f;
            float taper = Mathf.Sin(u * Mathf.Pi);
            poly[i] = new Vector2(px, baseY + wave - taper * thickness * 0.35f);
            poly[points * 2 - 1 - i] = new Vector2(px, baseY + thickness + wave + taper * thickness * 0.3f);
        }
        DrawColoredPolygon(poly, color);
    }

    private void DrawForeground()
    {
        DrawColoredPolygon(_foreHill, new Color("#2a2a2c"));
        Color stem = new Color("#1f2420");
        for (int i = 0; i < 26; i++)
        {
            float x = 18f + i * 50f + ((i * 37) % 23);
            float y = 404f - (i * 13 % 11);
            Color bloom = i % 3 == 0 ? HeideStyle.Ochre : HeideStyle.HeatherLight;
            HeideStyle.HeatherSprig(this, new Vector2(x, y), 18f + (i * 7 % 9), stem, HeideStyle.WithAlpha(bloom, 0.8f), 1.4f);
        }
    }

    private void DrawFireflies()
    {
        for (int i = 0; i < Fireflies.Length; i++)
        {
            var (x, y, phase, speed) = Fireflies[i];
            float t = (float)_time * speed + phase;
            Vector2 pos = new Vector2(x + Mathf.Sin(t * 0.7f) * 26f, y + Mathf.Cos(t * 0.9f) * 16f - ((float)_time * 3f + i * 5f) % 26f + 13f);
            float glow = 0.35f + 0.65f * HeideStyle.Pulse(_time, 1.3f, phase * 3f);
            DrawCircle(pos, 6f, new Color(0.98f, 0.82f, 0.46f, 0.1f * glow), true, -1f, true);
            DrawCircle(pos, 1.8f, new Color(0.99f, 0.88f, 0.6f, 0.9f * glow), true, -1f, true);
        }
    }
}

/// <summary>Bottom paper-cut UI panel that holds the slots, hand and buttons.</summary>
public partial class HeathPanel : Control
{
    public HeathPanel()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Position = new Vector2(0f, 412f);
        Size = new Vector2(1280f, 308f);
    }

    public override void _Draw()
    {
        float w = Size.X;
        float h = Size.Y;
        // Layered deep peat bands.
        Color top = new("#2d2926");
        Color bottom = new("#1d1a1e");
        const int bands = 16;
        float bandH = h / bands;
        for (int i = 0; i < bands; i++)
        {
            float t = i / (float)(bands - 1);
            DrawRect(new Rect2(0f, i * bandH, w, bandH + 1f), top.Lerp(bottom, t));
        }
        // Soft heather glow behind the hand row.
        DrawRect(new Rect2(0f, 96f, w, 150f), new Color(0.48f, 0.37f, 0.59f, 0.08f));
        DrawRect(new Rect2(0f, 124f, w, 90f), new Color(0.48f, 0.37f, 0.59f, 0.07f));

        // Folk embroidery band along the top edge, starting at the hand column so the
        // slot title keeps a clean field on the left.
        const float bandLeft = 326f;
        DrawRect(new Rect2(bandLeft, 0f, w - bandLeft, 14f), new Color("#231f24"));
        DrawRect(new Rect2(bandLeft, 0f, w - bandLeft, 2f), new Color("#3a353c"));
        HeideStyle.Stitches(this, new Vector2(14f, 20f), new Vector2(304f, 20f), HeideStyle.WithAlpha(HeideStyle.PeatLight, 0.6f), 5f, 4f, 1.3f);
        for (float x = bandLeft + 14f; x < w - 10f; x += 26f)
        {
            int i = (int)(x / 26f);
            Color mark = i % 4 == 0 ? HeideStyle.Ochre : i % 4 == 2 ? HeideStyle.HeatherLight : HeideStyle.MossLight;
            HeideStyle.CrossStitch(this, new Vector2(x, 8f), 3.2f, HeideStyle.WithAlpha(mark, 0.78f), 1.7f);
            if (i % 2 == 0)
                HeideStyle.Diamond(this, new Vector2(x + 13f, 8f), 2.2f, HeideStyle.WithAlpha(mark, 0.5f));
        }
        DrawRect(new Rect2(bandLeft, 14f, w - bandLeft, 1.5f), new Color(HeideStyle.Ochre, 0.35f));
    }
}

/// <summary>Top-left painted plate behind the HUD text.</summary>
public partial class HudPlate : Control
{
    public HudPlate()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Position = new Vector2(10f, 8f);
        Size = new Vector2(308f, 34f);
    }

    public override void _Draw()
    {
        var rect = new Rect2(Vector2.Zero, Size);
        HeideStyle.FillRound(this, new Rect2(0f, 3f, Size.X, Size.Y), 10f, new Color(0.05f, 0.04f, 0.06f, 0.25f));
        HeideStyle.FillRound(this, rect, 10f, new Color(0.13f, 0.11f, 0.13f, 0.86f));
        HeideStyle.StrokeRound(this, rect.Grow(-1f), 9f, HeideStyle.WithAlpha(HeideStyle.Ochre, 0.55f), 1.6f);
        HeideStyle.CrossStitch(this, new Vector2(14f, 17f), 3.4f, HeideStyle.Ochre, 1.8f);
        HeideStyle.CrossStitch(this, new Vector2(Size.X - 14f, 17f), 3.4f, HeideStyle.Ochre, 1.8f);
    }
}

/// <summary>Folk emblem for the start screen: a moon disc with an antlered buck and stitched ring.</summary>
public partial class HeathEmblem : Control
{
    public HeathEmblem()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(604f, 82f);
        Size = new Vector2(604f, 82f);
    }

    public override void _Draw()
    {
        Vector2 c = new(Size.X * 0.5f, 42f);
        // Stitched ring and moon disc.
        DrawCircle(c, 38f, new Color(HeideStyle.Ochre, 0.12f), true, -1f, true);
        DrawCircle(c, 31f, HeideStyle.Bone, true, -1f, true);
        DrawArc(c, 36f, 0f, Mathf.Tau, 48, HeideStyle.WithAlpha(HeideStyle.Ochre, 0.8f), 1.8f, true);
        // Buck head silhouette in the moon.
        Color ink = HeideStyle.HeatherDeep;
        DrawColoredPolygon(new[]
        {
            c + new Vector2(-10f, 2f), c + new Vector2(-7f, -12f), c + new Vector2(0f, -8f), c + new Vector2(7f, -12f),
            c + new Vector2(10f, 2f), c + new Vector2(6f, 18f), c + new Vector2(0f, 23f), c + new Vector2(-6f, 18f)
        }, ink);
        DrawCircle(c + new Vector2(-4f, 4f), 1.8f, HeideStyle.Bone, true, -1f, true);
        DrawCircle(c + new Vector2(4f, 4f), 1.8f, HeideStyle.Bone, true, -1f, true);
        HeideStyle.Antlers(this, c + new Vector2(0f, -9f), 22f, ink, 2.4f);
        // Side heather sprigs and cross-stitches.
        HeideStyle.HeatherSprig(this, c + new Vector2(-160f, 46f), 38f, HeideStyle.Moss, HeideStyle.HeatherLight, 2f);
        HeideStyle.HeatherSprig(this, c + new Vector2(-126f, 46f), 28f, HeideStyle.Moss, HeideStyle.Heather, 1.8f);
        HeideStyle.HeatherSprig(this, c + new Vector2(160f, 46f), 38f, HeideStyle.Moss, HeideStyle.HeatherLight, 2f);
        HeideStyle.HeatherSprig(this, c + new Vector2(126f, 46f), 28f, HeideStyle.Moss, HeideStyle.Heather, 1.8f);
        HeideStyle.Stitches(this, c + new Vector2(-236f, 42f), c + new Vector2(-74f, 42f), HeideStyle.WithAlpha(HeideStyle.Ochre, 0.7f), 6f, 5f, 1.6f);
        HeideStyle.Stitches(this, c + new Vector2(74f, 42f), c + new Vector2(236f, 42f), HeideStyle.WithAlpha(HeideStyle.Ochre, 0.7f), 6f, 5f, 1.6f);
    }
}

/// <summary>Mini card-back stack drawn inside the draw and discard pile buttons.</summary>
public partial class PileArt : Control
{
    public bool IsDraw { get; set; }

    public PileArt()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(34f, 26f);
    }

    public override void _Draw()
    {
        float w = 17f;
        float h = 24f;
        if (IsDraw)
        {
            HeideStyle.CardBack(this, new Rect2(14f, 1f, w, h), 3f);
            HeideStyle.CardBack(this, new Rect2(8f, 1f, w, h), 3f);
            HeideStyle.CardBack(this, new Rect2(2f, 1f, w, h), 3f);
        }
        else
        {
            HeideStyle.FillRound(this, new Rect2(3f, 3f, w, h), 3f, new Color(0.1f, 0.08f, 0.1f, 0.5f));
            var def = new Rect2(6f, 1f, w, h);
            HeideStyle.FillRound(this, def, 3f, HeideStyle.Peat);
            HeideStyle.StrokeRound(this, def.Grow(-1f), 2.5f, HeideStyle.MistDim, 1.6f);
            HeideStyle.CrossStitch(this, def.Position + new Vector2(w * 0.5f, h * 0.5f), 4f, HeideStyle.WithAlpha(HeideStyle.Mist, 0.75f), 1.6f);
        }
    }
}
