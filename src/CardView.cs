using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// Draws a card as a little painted devotional tile: bone face, stitched frame, arched folk-art
/// window, rarity pips, serif name and clean sans effect lines.
/// </summary>
public partial class CardView : Control
{
    public CardDef Def { get; private set; } = null!;
    public bool Compact { get; private set; }
    public bool Selected { get; set; }

    public event System.Action<CardView>? Hovered;
    public event System.Action<CardView>? Unhovered;
    public event System.Action<CardView>? Clicked;

    private CardText _text = null!;
    private Color _rarityColor = HeideStyle.Moss;
    private float _faceScale = 1f;
    private float _highlight;
    private float _lift;
    private bool _hoverVisual;
    private bool _hoverEffects = true;
    private Tween? _hoverTween;

    public static readonly Vector2 FullSize = new(108, 164);
    public static readonly Vector2 CompactSize = new(142, 84);

    /// <summary>When false, hover does not highlight or lift the card (for example while dragging).</summary>
    public bool HoverEffects
    {
        get => _hoverEffects;
        set
        {
            if (_hoverEffects == value) return;
            _hoverEffects = value;
            if (!value) SetHoverVisual(false);
        }
    }

    /// <summary>Pixels the card drawing shifts up on hover. Zero for slotted cards (the slot slides them).</summary>
    public float HoverLift { get; set; } = (float)Anim.CardHoverLift;

    public CardView()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += () =>
        {
            if (HoverEffects) SetHoverVisual(true);
            Hovered?.Invoke(this);
        };
        MouseExited += () =>
        {
            SetHoverVisual(false);
            Unhovered?.Invoke(this);
        };
    }

    public void Setup(CardDef def, CardText text, bool compact, float faceScale = 1f)
    {
        Def = def;
        _text = text;
        Compact = compact;
        _faceScale = compact ? 1f : faceScale;
        _rarityColor = IconLibrary.RarityColor(def.Rarity);
        Vector2 size = compact ? CompactSize : FullSize * _faceScale;
        CustomMinimumSize = size;
        Size = size;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        QueueRedraw();
    }

    private void SetHoverVisual(bool on)
    {
        if (_hoverVisual == on) return;
        _hoverVisual = on;
        _hoverTween?.Kill();
        float targetHighlight = on ? 1f : 0f;
        float targetLift = on ? HoverLift : 0f;
        _hoverTween = CreateTween();
        _hoverTween.SetParallel(true);
        _hoverTween.TweenMethod(Callable.From<float>(SetHighlightValue), _highlight, targetHighlight, Anim.CardHoverTime)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _hoverTween.TweenMethod(Callable.From<float>(SetLiftValue), _lift, targetLift, Anim.CardHoverTime)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    private void SetHighlightValue(float value)
    {
        _highlight = value;
        QueueRedraw();
    }

    private void SetLiftValue(float value)
    {
        _lift = value;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed)
        {
            Clicked?.Invoke(this);
            AcceptEvent();
        }
    }

    public override void _Draw()
    {
        if (Def == null) return;

        Vector2 logical = Compact ? Size : FullSize;
        float w = logical.X;
        float h = logical.Y;
        if (!Mathf.IsEqualApprox(_faceScale, 1f) || Mathf.Abs(_lift) > 0.001f)
            DrawSetTransform(new Vector2(0f, -_lift), 0f, Vector2.One * _faceScale);

        if (Compact)
        {
            DrawCompact(w, h);
            return;
        }

        var rect = new Rect2(Vector2.Zero, logical);
        FractionalPips(rect);

        int rarityPips = RarityPips();
        float pipSpacing = 9f;
        float pipStart = w * 0.5f - 1f * pipSpacing;
        for (int i = 0; i < 3; i++)
        {
            Vector2 p = new(pipStart + i * pipSpacing, 15f);
            if (i < rarityPips) HeideStyle.Diamond(this, p, 3.4f, _rarityColor);
            else HeideStyle.DiamondOutline(this, p, 3.4f, HeideStyle.WithAlpha(HeideStyle.Peat, 0.35f), 1.1f);
        }

        string name = _text.Name(Def);
        DrawFittedName(HeideStyle.TitleBold, name, 6f, 33f, w - 12f, 16, 9, HorizontalAlignment.Center, HeideStyle.Ink, false);

        // Arched folk-art window with a moon, heath hill and the card's pictogram.
        Color deep = ArtDeep(Def.Art);
        Color accent = ArtAccent(Def.Art);
        var art = new Rect2(24f, 40f, 60f, 53f);
        FillArch(art, 24f, 7f, deep);
        Vector2 moon = new(art.Position.X + 42f, art.Position.Y + 17f);
        DrawCircle(moon, 8.5f, new Color(HeideStyle.OchreLight, 0.9f), true, -1f, true);
        DrawCircle(moon + new Vector2(3.5f, -1.5f), 7f, new Color(deep, 0.92f), true, -1f, true);
        DrawHeathSilhouette(art, new Color(0f, 0f, 0f, 0.22f), 0.62f);
        DrawTextureRect(IconLibrary.Get(Def.Art), art.Grow(-8f), false, HeideStyle.Bone);
        StrokeArch(art, 24f, 7f, HeideStyle.WithAlpha(_rarityColor, 0.95f), 1.6f);
        DrawLine(new Vector2(art.Position.X + 6f, art.End.Y + 4f), new Vector2(art.End.X - 6f, art.End.Y + 4f), HeideStyle.WithAlpha(accent, 0.85f), 1.6f, true);
        HeideStyle.Diamond(this, new Vector2(w * 0.5f, art.End.Y + 4f), 3f, accent);

        // Effect rows.
        Font stepFont = HeideStyle.BodyBold;
        float sy = 111f;
        foreach (var step in Def.Steps)
        {
            if (sy > h - 13f) break;
            var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction));
            DrawTextureRect(icon, new Rect2(10f, sy - 11f, 13f, 13f), false, accent);
            DrawString(stepFont, new Vector2(26f, sy), Fit(_text.ShortStep(step), stepFont, 11, w - 34f), HorizontalAlignment.Left, w - 34f, 11, HeideStyle.Ink);
            sy += 16f;
        }
        if (sy > h - 13f && Def.Steps.Count > 0)
            DrawString(stepFont, new Vector2(5f, h - 10f), "...", HorizontalAlignment.Right, w - 12f, 10, HeideStyle.PeatLight);

        // Stitched foot line.
        float footY = h - 9f;
        HeideStyle.Stitches(this, new Vector2(18f, footY), new Vector2(w * 0.5f - 7f, footY), HeideStyle.WithAlpha(_rarityColor, 0.8f), 4f, 3f, 1.4f);
        HeideStyle.Stitches(this, new Vector2(w * 0.5f + 7f, footY), new Vector2(w - 18f, footY), HeideStyle.WithAlpha(_rarityColor, 0.8f), 4f, 3f, 1.4f);
        HeideStyle.Diamond(this, new Vector2(w * 0.5f, footY), 2.8f, _rarityColor);

        if (Selected)
            HeideStyle.StrokeRound(this, rect.Grow(-4f), 7f, HeideStyle.Ochre, 2.4f);

        if (_highlight > 0.001f)
        {
            float a = _highlight;
            HeideStyle.StrokeRound(this, rect.Grow(1f), 11f, new Color(Anim.CardHoverColor, Anim.CardHoverHaloAlpha * a), Anim.CardHoverHaloWidth);
            HeideStyle.StrokeRound(this, rect.Grow(1f), 11f, new Color(Anim.CardHoverColor, a), Anim.CardHoverBorderWidth);
            HeideStyle.StrokeRound(this, rect.Grow(-3f), 8f, new Color(Anim.CardHoverInnerColor, Anim.CardHoverInnerAlpha * a), 1.2f);
        }
    }

    /// <summary>Base tile shared by the full and compact faces.</summary>
    private void FractionalPips(Rect2 rect)
    {
        var shadow = new Rect2(new Vector2(rect.Position.X, rect.Position.Y + 3f), rect.Size);
        if (Compact) HeideStyle.FillRound(this, shadow, 8f, new Color(0.05f, 0.04f, 0.06f, 0.25f));
        else HeideStyle.FillRound(this, shadow, 10f, new Color(0.05f, 0.04f, 0.06f, 0.3f));
        HeideStyle.FillRound(this, rect, Compact ? 8f : 10f, HeideStyle.Bone);
        // Warm inner parchment field.
        var inner = rect.Grow(-4f);
        HeideStyle.FillRound(this, inner, Compact ? 6f : 7.5f, new Color("#efe3c8"));
        HeideStyle.StitchedFrame(this, inner.Grow(-3.5f), HeideStyle.WithAlpha(HeideStyle.Peat, 0.32f), 4f, 3.5f, 1.1f);
        HeideStyle.StrokeRound(this, rect.Grow(-1.2f), Compact ? 7f : 9f, _rarityColor, 2.4f);
        // Tiny cross-stitch corners.
        Color mark = HeideStyle.WithAlpha(_rarityColor, 0.85f);
        float m = Compact ? 10f : 11.5f;
        Vector2[] corners =
        {
            new(rect.Position.X + m, rect.Position.Y + m),
            new(rect.End.X - m, rect.Position.Y + m),
            new(rect.Position.X + m, rect.End.Y - m),
            new(rect.End.X - m, rect.End.Y - m)
        };
        foreach (var c in corners) HeideStyle.CrossStitch(this, c, 2.6f, mark, 1.3f);
    }

    private void DrawCompact(float w, float h)
    {
        var rect = new Rect2(Vector2.Zero, new Vector2(w, h));
        FractionalPips(rect);
        string name = _text.Name(Def);
        Color deep = ArtDeep(Def.Art);
        Color accent = ArtAccent(Def.Art);
        var art = new Rect2(12f, 12f, 26f, 26f);
        HandleArt(art, deep, accent);
        DrawFittedName(HeideStyle.TitleBold, name, 44f, 26f, w - 52f, 15, 10, HorizontalAlignment.Left, HeideStyle.Ink, false);
        Font stepFont = HeideStyle.BodyBold;
        float y = 43f;
        foreach (var step in Def.Steps)
        {
            if (y > h - 9f) break;
            var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction));
            DrawTextureRect(icon, new Rect2(14f, y - 11f, 12f, 12f), false, accent);
            DrawString(stepFont, new Vector2(31f, y), Fit(_text.ShortStep(step), stepFont, 11, w - 38f), HorizontalAlignment.Left, w - 38f, 11, HeideStyle.Ink);
            y += 16f;
        }
        if (Def.Steps.Count == 0)
            DrawString(HeideStyle.Body, new Vector2(44f, 44f), _text.TargetLine(Def), HorizontalAlignment.Left, w - 52f, 10, HeideStyle.PeatLight);
    }

    private void HandleArt(Rect2 art, Color deep, Color accent)
    {
        HeideStyle.FillRound(this, art, 6f, deep);
        DrawCircle(art.Position + new Vector2(art.Size.X * 0.72f, art.Size.Y * 0.3f), 5.5f, new Color(HeideStyle.OchreLight, 0.9f), true, -1f, true);
        DrawTextureRect(IconLibrary.Get(Def.Art), art.Grow(-4f), false, HeideStyle.Bone);
        HeideStyle.StrokeRound(this, art.Grow(-0.8f), 5.5f, accent, 1.5f);
    }

    private void DrawHeathSilhouette(Rect2 art, Color color, float yFraction)
    {
        float baseY = art.Position.Y + art.Size.Y * yFraction + 8f;
        var pts = new[]
        {
            new Vector2(art.Position.X, art.End.Y),
            new Vector2(art.Position.X, baseY + 4f),
            new Vector2(art.Position.X + 12f, baseY - 2f),
            new Vector2(art.Position.X + 24f, baseY + 3f),
            new Vector2(art.Position.X + 38f, baseY - 4f),
            new Vector2(art.Position.X + 50f, baseY + 2f),
            new Vector2(art.End.X, baseY - 1f),
            new Vector2(art.End.X, art.End.Y)
        };
        // Clip the hill roughly to the arched window by staying inside its bottom half.
        DrawColoredPolygon(pts, color);
    }

    private int RarityPips()
    {
        return (Def.Rarity ?? "").ToLowerInvariant() switch
        {
            "rare" => 3,
            "uncommon" => 2,
            _ => 1
        };
    }

    private static Vector2[] ArchPoints(Rect2 rect, float topRadius, float bottomRadius, int segments = 5)
    {
        float tr = Mathf.Min(topRadius, rect.Size.X * 0.5f);
        float br = Mathf.Min(bottomRadius, rect.Size.X * 0.5f);
        float x0 = rect.Position.X, y0 = rect.Position.Y, x1 = rect.End.X, y1 = rect.End.Y;
        var pts = new Vector2[(segments + 1) * 4 + 2];
        int idx = 0;
        void Arc(Vector2 c, float r, float from, float to, bool skipFirst)
        {
            for (int i = skipFirst ? 1 : 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)segments);
                pts[idx++] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
        }
        Arc(new Vector2(x0 + tr, y0 + tr), tr, Mathf.Pi, Mathf.Pi * 1.5f, false);
        Arc(new Vector2(x1 - tr, y0 + tr), tr, Mathf.Pi * 1.5f, Mathf.Tau, true);
        Arc(new Vector2(x1 - br, y1 - br), br, 0f, Mathf.Pi * 0.5f, true);
        Arc(new Vector2(x0 + br, y1 - br), br, Mathf.Pi * 0.5f, Mathf.Pi, true);
        return pts[..idx];
    }

    private void FillArch(Rect2 rect, float topRadius, float bottomRadius, Color color)
    {
        DrawColoredPolygon(ArchPoints(rect, topRadius, bottomRadius), color);
    }

    private void StrokeArch(Rect2 rect, float topRadius, float bottomRadius, Color color, float width)
    {
        DrawPolyline(HeideStyle.Closed(ArchPoints(rect, topRadius, bottomRadius)), color, width, true);
    }

    private void DrawFittedName(Font font, string name, float x, float y, float width, int preferred, int minimum, HorizontalAlignment align, Color color, bool upper)
    {
        string text = upper ? name.ToUpperInvariant() : name;
        int size = preferred;
        while (size > minimum && font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X > width)
            size--;
        DrawString(font, new Vector2(x, y), Fit(text, font, size, width), align, width, size, color);
    }

    private static string Fit(string text, Font font, int size, float width)
    {
        if (width <= 10) return text;
        if (font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X <= width) return text;
        string t = text;
        while (t.Length > 1 && font.GetStringSize(t + "...", HorizontalAlignment.Left, -1, size).X > width)
            t = t[..^1];
        return t + "...";
    }

    private static Color ArtDeep(string art)
    {
        return art switch
        {
            "damage" => new Color("#6d3f4a"),
            "cleave" => new Color("#74463a"),
            "move" or "move_forward" or "move_left" or "move_right" => new Color("#415f69"),
            "heal" => new Color("#3f5c47"),
            "corpse" => new Color("#4a3d34"),
            "fire" => new Color("#794526"),
            "shock" => new Color("#6b5a28"),
            "retrigger" => new Color("#523f78"),
            "draw" => new Color("#3c5f60"),
            _ => new Color("#4a5a4b")
        };
    }

    private static Color ArtAccent(string art)
    {
        return art switch
        {
            "damage" => new Color("#a9503e"),
            "cleave" => new Color("#b4623f"),
            "move" or "move_forward" or "move_left" or "move_right" => new Color("#4a6470"),
            "heal" => new Color("#5f7a55"),
            "corpse" => new Color("#6b5a4a"),
            "fire" => new Color("#b56a2c"),
            "shock" => new Color("#a5842c"),
            "retrigger" => new Color("#7a5f97"),
            "draw" => new Color("#3f6a68"),
            _ => new Color("#5f7a55")
        };
    }
}
