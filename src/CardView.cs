using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// A "Nachtrit" chapbook card: bone paper with a crooked hand-printed frame, a woodcut art
/// medallion in midnight ink, stamp-black text and a vermilion rarity seal.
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
    private float _faceScale = 1f;
    private float _highlight;
    private float _lift;
    private bool _hoverVisual;
    private bool _hoverEffects = true;
    private Tween? _hoverTween;
    private int _seed;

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
        _seed = (int)((uint)def.Id.GetHashCode() % 997);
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

        var rect = new Rect2(Vector2.Zero, logical);

        // Drop shadow, then the torn bone-paper card with its crooked ink rule.
        DrawColoredPolygon(Nachtrit.TornEdge(new Rect2(2.5f, 3f, w, h), _seed + 41, 1.0f), new Color(0f, 0f, 0f, 0.42f));
        Vector2[] page = Nachtrit.TornEdge(rect, _seed + 7, 0.9f);
        DrawColoredPolygon(page, Nachtrit.ParchmentLight);
        // Paper flecks.
        for (int i = 0; i < 7; i++)
        {
            float sx = 8f + Nachtrit.Hash(_seed + i * 13) * (w - 16f);
            float sy = 8f + Nachtrit.Hash(_seed + i * 29 + 3) * (h - 16f);
            DrawCircle(new Vector2(sx, sy), 0.8f, Nachtrit.WithAlpha(Nachtrit.InkSoft, 0.16f));
        }
        DrawPolyline(Nachtrit.Closed(Nachtrit.RoughRect(rect.Grow(-4.5f), _seed + 19, 0.9f, 14f)), Nachtrit.Ink, 2.2f, true);
        DrawPolyline(Nachtrit.Closed(Nachtrit.RoughRect(rect.Grow(-7.5f), _seed + 53, 0.7f, 15f)), Nachtrit.WithAlpha(Nachtrit.Ink, 0.55f), 1f, true);
        DrawRarityFrame(rect);

        if (Selected)
            DrawPolyline(Nachtrit.Closed(Nachtrit.RoughRect(rect.Grow(-1.5f), _seed + 77, 1.2f, 16f)), Nachtrit.SealRed, 2.6f, true);

        Font nameFont = Nachtrit.SmallCapsBold;
        Font bodyFont = Nachtrit.Body;
        string name = _text.Name(Def);

        if (Compact)
        {
            // Compact face: art medallion on the left, name and short steps on the right.
            DrawArtMedallion(new Rect2(8f, 12f, 32f, 32f), _seed + 3, small: true);
            DrawFittedName(nameFont, name, 46f, 22f, w - 52f, 15, 10, HorizontalAlignment.Left, Nachtrit.Ink);
            DrawLine(new Vector2(46f, 27f), new Vector2(w - 9f, 27f), Nachtrit.WithAlpha(Nachtrit.SealRed, 0.8f), 1.4f, true);
            float ty = 42f;
            foreach (var step in Def.Steps)
            {
                if (ty > h - 5f) break;
                var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction));
                DrawTextureRect(icon, new Rect2(47f, ty - 9f, 12f, 12f), false, Nachtrit.Ink);
                DrawString(bodyFont, new Vector2(62f, ty), Fit(_text.ShortStep(step), bodyFont, 11, w - 68f), HorizontalAlignment.Left, w - 68f, 11, Nachtrit.InkSoft);
                ty += 15f;
            }
            if (Def.Steps.Count == 0)
                DrawString(bodyFont, new Vector2(46f, 43f), _text.TargetLine(Def), HorizontalAlignment.Left, w - 52f, 10, Nachtrit.InkSoft);
            DrawRaritySeal(new Vector2(w - 14f, 14f), 4.6f);
            DrawHoverInk(rect);
            return;
        }

        // Full portrait face used by the hand, piles, reward cards and slots.
        DrawFittedName(nameFont, name, 8f, 21f, w - 18f, 14, 9, HorizontalAlignment.Center, Nachtrit.Ink);
        DrawLine(new Vector2(14f, 25f), new Vector2(w - 14f, 25f), Nachtrit.WithAlpha(Nachtrit.SealRed, 0.75f), 1.5f, true);
        Nachtrit.DrawStar(this, new Vector2(w * 0.5f, 25f), 3.2f, Nachtrit.SealRed);

        // Woodcut art medallion.
        DrawArtMedallion(new Rect2(w / 2f - 26f, 30f, 52f, 50f), _seed + 11, small: false);

        // Step lines: ink icons and old-style serif.
        float stepY = 97f;
        foreach (var step in Def.Steps)
        {
            if (stepY > h - 10f) break;
            var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction));
            DrawTextureRect(icon, new Rect2(9f, stepY - 11f, 14f, 14f), false, Nachtrit.Ink);
            DrawString(bodyFont, new Vector2(26f, stepY), Fit(_text.ShortStep(step), bodyFont, 11, w - 34f), HorizontalAlignment.Left, w - 34f, 11, Nachtrit.Ink);
            stepY += 17f;
        }
        if (stepY > h - 10f)
            DrawString(bodyFont, new Vector2(6f, h - 7f), "...", HorizontalAlignment.Right, w - 12f, 11, Nachtrit.InkSoft);

        // Rarity seal stamped in the lower-right corner, with a small printer's mark at the left.
        DrawRaritySeal(new Vector2(w - 15f, h - 12f), Def.Rarity == "rare" ? 5.2f : 4.5f);
        Nachtrit.DrawStar(this, new Vector2(15f, h - 11f), 3f, Nachtrit.WithAlpha(Nachtrit.SealRed, 0.8f));
        DrawLine(new Vector2(24f, h - 11f), new Vector2(w - 30f, h - 11f), Nachtrit.WithAlpha(Nachtrit.Ink, 0.3f), 1.1f, true);
        DrawHoverInk(rect);
    }

    private void DrawArtMedallion(Rect2 rect, int seed, bool small)
    {
        // Dark midnight window with an arched top, moon and cross-hatching.
        var arch = new[]
        {
            new Vector2(rect.Position.X, rect.End.Y), new Vector2(rect.Position.X, rect.Position.Y + 8f),
            new Vector2(rect.Position.X + 8f, rect.Position.Y), new Vector2(rect.End.X - 8f, rect.Position.Y),
            new Vector2(rect.End.X, rect.Position.Y + 8f), new Vector2(rect.End.X, rect.End.Y)
        };
        DrawColoredPolygon(arch, new Color("#15233c"));
        Nachtrit.HatchRect(this, new Rect2(rect.Position.X + 3f, rect.Position.Y + 6f, rect.Size.X - 6f, rect.Size.Y - 9f), Nachtrit.WithAlpha(Nachtrit.Midnight, 0.55f), small ? 5f : 6f, 1f, seed);
        // Pale moon disc in the corner of the art window.
        DrawCircle(rect.Position + new Vector2(rect.Size.X - 11f, 11f), small ? 4f : 6.5f, Nachtrit.WithAlpha(Nachtrit.Moon, 0.85f));
        // Vermilion stamp halo behind the icon.
        Color accent = ArtAccent(Def.Art);
        DrawCircle(rect.GetCenter(), rect.Size.X * 0.3f, Nachtrit.WithAlpha(accent, 0.7f));
        DrawPolyline(Nachtrit.Closed(arch), Nachtrit.Ink, 2.2f, true);
        DrawPolyline(Nachtrit.Closed(Nachtrit.RoughRect(rect.Grow(-2.5f), seed + 9, 0.7f, 10f)), Nachtrit.WithAlpha(Nachtrit.Bone, 0.4f), 1f, true);
        DrawTextureRect(IconLibrary.Get(Def.Art), rect.Grow(small ? -7f : -10f), false, Nachtrit.Bone);
    }

    private void DrawRarityFrame(Rect2 rect)
    {
        string rarity = (Def.Rarity ?? "").ToLowerInvariant();
        if (rarity == "uncommon")
        {
            // Vermilion corner ticks on the printed frame.
            DrawCornerTicks(rect.Grow(-3f), Nachtrit.SealRed, 7f);
        }
        else if (rarity == "rare")
        {
            DrawPolyline(Nachtrit.Closed(Nachtrit.RoughRect(rect.Grow(-6f), _seed + 97, 0.6f, 14f)), Nachtrit.SealRed, 1.6f, true);
            DrawCornerTicks(rect.Grow(-2.5f), Nachtrit.SealRed, 9f);
        }
    }

    private void DrawCornerTicks(Rect2 rect, Color color, float len)
    {
        float x0 = rect.Position.X, y0 = rect.Position.Y, x1 = rect.End.X, y1 = rect.End.Y;
        DrawLine(new Vector2(x0, y0), new Vector2(x0 + len, y0), color, 2f, true);
        DrawLine(new Vector2(x0, y0), new Vector2(x0, y0 + len), color, 2f, true);
        DrawLine(new Vector2(x1, y0), new Vector2(x1 - len, y0), color, 2f, true);
        DrawLine(new Vector2(x1, y0), new Vector2(x1, y0 + len), color, 2f, true);
        DrawLine(new Vector2(x0, y1), new Vector2(x0 + len, y1), color, 2f, true);
        DrawLine(new Vector2(x0, y1), new Vector2(x0, y1 - len), color, 2f, true);
        DrawLine(new Vector2(x1, y1), new Vector2(x1 - len, y1), color, 2f, true);
        DrawLine(new Vector2(x1, y1), new Vector2(x1, y1 - len), color, 2f, true);
    }

    private void DrawRaritySeal(Vector2 center, float radius)
    {
        string rarity = (Def.Rarity ?? "").ToLowerInvariant();
        if (rarity == "rare")
        {
            // Rare: vermilion wax seal with a double ring and short inked rays.
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Tau * i / 8f;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                DrawLine(center + d * (radius + 1f), center + d * (radius + 3.6f), Nachtrit.SealRedDark, 1.3f, true);
            }
            Nachtrit.DrawSeal(this, center, radius, Nachtrit.SealRed, Nachtrit.Bone, _seed + 5, ring: true);
        }
        else if (rarity == "uncommon")
        {
            // Uncommon: a single vermilion seal ring.
            Nachtrit.DrawSeal(this, center, radius, Nachtrit.SealRed, Nachtrit.Bone, _seed + 5, ring: false);
            DrawArc(center, radius + 1.8f, 0f, Mathf.Tau, 20, Nachtrit.SealRed, 1.3f, true);
        }
        else
        {
            // Common: a plain stamp-black ink mark.
            Nachtrit.DrawInkBlot(this, center, radius, Nachtrit.Ink, _seed + 5);
            DrawCircle(center + new Vector2(-radius * 0.25f, -radius * 0.2f), radius * 0.22f, Nachtrit.ParchmentLight);
        }
    }

    private void DrawHoverInk(Rect2 rect)
    {
        if (_highlight <= 0.001f) return;
        float a = _highlight;
        float w = rect.Size.X, h = rect.Size.Y;
        DrawPolyline(Nachtrit.Closed(Nachtrit.RoughRect(new Rect2(-4f, -4f, w + 8f, h + 8f), _seed + 131, 1.4f, 16f)), Nachtrit.WithAlpha(Anim.CardHoverColor, Anim.CardHoverHaloAlpha * a * 2.2f), Anim.CardHoverHaloWidth, true);
        DrawPolyline(Nachtrit.Closed(Nachtrit.RoughRect(new Rect2(-1f, -1f, w + 2f, h + 2f), _seed + 151, 1.1f, 16f)), new Color(Nachtrit.SealRed, a), Anim.CardHoverBorderWidth, true);
    }

    private void DrawFittedName(Font font, string name, float x, float y, float width, int preferred, int minimum, HorizontalAlignment align, Color color)
    {
        int size = preferred;
        while (size > minimum && font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > width)
            size--;
        DrawString(font, new Vector2(x, y), Fit(name, font, size, width), align, width, size, color);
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

    private static Color ArtAccent(string art)
    {
        return art switch
        {
            "damage" => Nachtrit.SealRed,
            "cleave" => new Color("#d1542c"),
            "move" or "move_forward" or "move_left" or "move_right" => new Color("#3a6b96"),
            "heal" => new Color("#4f7d55"),
            "corpse" => new Color("#7d7361"),
            "fire" => new Color("#d8622f"),
            "shock" => new Color("#b98a2a"),
            "retrigger" => new Color("#6d5a9c"),
            "draw" => new Color("#3a6b96"),
            _ => new Color("#4a5a78")
        };
    }
}
