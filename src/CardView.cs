using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>Draws a reliquary-plate card face: gilt frame, stained-glass icon window, wax-seal rarity and effect rows.</summary>
public partial class CardView : Control
{
    public CardDef Def { get; private set; } = null!;
    public bool Compact { get; private set; }
    public bool Selected { get; set; }

    public event System.Action<CardView>? Hovered;
    public event System.Action<CardView>? Unhovered;
    public event System.Action<CardView>? Clicked;

    private CardText _text = null!;
    private Color _rarityColor = Colors.Gray;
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

        if (Compact) DrawCompactFace(w, h);
        else DrawFullFace(w, h);

        if (_highlight > 0.001f)
        {
            float a = _highlight;
            var halo = new StyleBoxFlat
            {
                BgColor = new Color(0, 0, 0, 0),
                BorderColor = new Color(Anim.CardHoverColor, Anim.CardHoverHaloAlpha * a),
                BorderWidthLeft = 6, BorderWidthRight = 6, BorderWidthTop = 6, BorderWidthBottom = 6,
                CornerRadiusTopLeft = 9, CornerRadiusTopRight = 9, CornerRadiusBottomLeft = 9, CornerRadiusBottomRight = 9
            };
            DrawStyleBox(halo, new Rect2(-3f, -3f, w + 6f, h + 6f));
            var edge = new StyleBoxFlat
            {
                BgColor = new Color(0, 0, 0, 0),
                BorderColor = new Color(Anim.CardHoverColor, a),
                BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
                CornerRadiusTopLeft = 7, CornerRadiusTopRight = 7, CornerRadiusBottomLeft = 7, CornerRadiusBottomRight = 7
            };
            DrawStyleBox(edge, new Rect2(0.5f, 0.5f, w - 1f, h - 1f));
            var inner = new StyleBoxFlat
            {
                BgColor = new Color(0, 0, 0, 0),
                BorderColor = new Color(Anim.CardHoverInnerColor, Anim.CardHoverInnerAlpha * a),
                BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
                CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4
            };
            DrawStyleBox(inner, new Rect2(4f, 4f, w - 8f, h - 8f));
        }
    }

    private void DrawFullFace(float w, float h)
    {
        // Lacquered oak plate with a double gilt frame.
        DrawPlate(0f, 0f, w, h, 7, 2.4f);
        DrawRect(new Rect2(8f, 5f, w - 16f, 22f), new Color(0.32f, 0.07f, 0.10f, 0.55f));
        DrawLine(new Vector2(10f, 28f), new Vector2(w - 10f, 28f), Kerk.WithAlpha(Kerk.GoldDeep, 0.6f), 1f);

        // Rarity wax seal at the crown of the card.
        float sealR = Def.Rarity != null && Def.Rarity.Equals("Rare", System.StringComparison.OrdinalIgnoreCase) ? 7.2f
            : Def.Rarity != null && Def.Rarity.Equals("Uncommon", System.StringComparison.OrdinalIgnoreCase) ? 6.3f : 5.4f;
        KerkDraw.WaxSeal(this, new Vector2(w * 0.5f, 9.5f), sealR, _rarityColor);

        var nameFont = Kerk.HeadingBold();
        DrawFittedName(nameFont, _text.Name(Def), 5f, 25.5f, w - 10f, 11, 8, HorizontalAlignment.Center, Kerk.Ivory);

        // Stained-glass icon window in a pointed arch.
        Color accent = ArtAccent(Def.Art);
        var outerArch = new Rect2(19f, 31f, 70f, 57f);
        KerkDraw.Arch(this, outerArch.Grow(2f), new Color("#0a0709"), Kerk.Brass, 1.6f, 0.36f);
        var innerArch = new Rect2(22f, 34f, 64f, 51f);
        KerkDraw.Arch(this, innerArch, accent.Darkened(0.68f), Kerk.WithAlpha(Kerk.GoldDeep, 0.8f), 1f, 0.36f);
        DrawGlassPanes(innerArch, accent);
        DrawTextureRect(IconLibrary.Get(Def.Art), new Rect2(w * 0.5f - 18f, 44f, 36f, 36f), false, Kerk.Mix(Kerk.Ivory, accent, 0.18f));
        // Tiny finial above the arch.
        KerkDraw.Diamond(this, new Vector2(w * 0.5f, 30.2f), 2.6f, Kerk.GoldBright, Kerk.OakDark, 0.8f);

        float sy = 106f;
        var stepFont = Kerk.BodyBold();
        foreach (var step in Def.Steps)
        {
            if (sy > h - 9f) break;
            var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction));
            KerkDraw.Diamond(this, new Vector2(13.5f, sy - 3.3f), 6.8f, accent.Darkened(0.25f), Kerk.WithAlpha(Kerk.GoldDeep, 0.9f), 0.8f);
            DrawTextureRect(icon, new Rect2(8f, sy - 8.8f, 11f, 11f), false, Kerk.Ivory);
            DrawString(stepFont, new Vector2(24f, sy), Fit(_text.ShortStep(step), stepFont, 10, w - 31f), HorizontalAlignment.Left, w - 31f, 10, Kerk.Parchment);
            sy += 17f;
        }
        if (sy > h - 9f)
            DrawString(stepFont, new Vector2(5f, h - 8f), "...", HorizontalAlignment.Right, w - 12f, 11, Kerk.Muted);
        KerkDraw.Diamond(this, new Vector2(w * 0.5f, h - 8f), 2.4f, Kerk.WithAlpha(Kerk.Brass, 0.85f));
    }

    private void DrawCompactFace(float w, float h)
    {
        DrawPlate(0f, 0f, w, h, 5, 1.8f);
        Color accent = ArtAccent(Def.Art);
        var artWindow = new Rect2(8f, 10f, 30f, 31f);
        KerkDraw.Arch(this, artWindow, accent.Darkened(0.68f), Kerk.Brass, 1.2f, 0.36f);
        DrawGlassPanes(artWindow.Grow(-2f), accent);
        DrawTextureRect(IconLibrary.Get(Def.Art), artWindow.Grow(-6f), false, Kerk.Mix(Kerk.Ivory, accent, 0.18f));
        KerkDraw.WaxSeal(this, new Vector2(11f, 11f), 3.4f, _rarityColor, false);

        var nameFont = Kerk.HeadingBold();
        DrawFittedName(nameFont, _text.Name(Def), 46f, 20f, w - 51f, 12, 8, HorizontalAlignment.Left, Kerk.Ivory);
        DrawLine(new Vector2(46f, 25f), new Vector2(w - 8f, 25f), Kerk.WithAlpha(Kerk.GoldDeep, 0.6f), 1f);
        float y = 40f;
        var stepFont = Kerk.BodyBold();
        foreach (var step in Def.Steps)
        {
            if (y > h - 5f) break;
            var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction));
            DrawTextureRect(icon, new Rect2(46f, y - 10f, 12f, 12f), false, Kerk.Mix(Kerk.Ivory, accent, 0.2f));
            DrawString(stepFont, new Vector2(62f, y), Fit(_text.ShortStep(step), stepFont, 10, w - 68f), HorizontalAlignment.Left, w - 68f, 10, Kerk.Parchment);
            y += 15f;
        }
        if (Def.Steps.Count == 0)
            DrawString(stepFont, new Vector2(46f, 42f), _text.TargetLine(Def), HorizontalAlignment.Left, w - 52f, 9, Kerk.Muted);
    }

    private void DrawPlate(float x, float y, float w, float h, int radius, float border)
    {
        var shadow = new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0.45f),
            CornerRadiusTopLeft = radius + 1, CornerRadiusTopRight = radius + 1, CornerRadiusBottomLeft = radius + 1, CornerRadiusBottomRight = radius + 1
        };
        DrawStyleBox(shadow, new Rect2(x + 1.5f, y + 2.5f, w, h));
        var body = new StyleBoxFlat
        {
            BgColor = new Color("#1c1310"),
            BorderColor = Kerk.Brass,
            BorderWidthLeft = (int)System.MathF.Round(border), BorderWidthRight = (int)System.MathF.Round(border),
            BorderWidthTop = (int)System.MathF.Round(border), BorderWidthBottom = (int)System.MathF.Round(border),
            CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius, CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius
        };
        DrawStyleBox(body, new Rect2(x, y, w, h));
        // Warm inner sheen at the top and an inner gilt hairline.
        DrawRect(new Rect2(x + 5f, y + 4f, w - 10f, h * 0.34f), new Color(0.62f, 0.38f, 0.18f, 0.10f));
        var inner = new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0),
            BorderColor = Kerk.WithAlpha(Kerk.GoldDeep, 0.65f),
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = radius - 3, CornerRadiusTopRight = radius - 3, CornerRadiusBottomLeft = radius - 3, CornerRadiusBottomRight = radius - 3
        };
        DrawStyleBox(inner, new Rect2(x + 4f, y + 4f, w - 8f, h - 8f));
    }

    private void DrawGlassPanes(Rect2 rect, Color accent)
    {
        float left = rect.Position.X + 2f;
        float right = rect.Position.X + rect.Size.X - 2f;
        float top = rect.Position.Y + rect.Size.Y * 0.42f;
        float bottom = rect.Position.Y + rect.Size.Y - 2f;
        float w = right - left;
        Color c1 = accent.Darkened(0.22f);
        Color c2 = Kerk.Mix(accent, Kerk.Violet, 0.55f).Darkened(0.18f);
        Color c3 = Kerk.Mix(accent, Kerk.Candle, 0.45f).Darkened(0.2f);
        DrawRect(new Rect2(left, top, w, bottom - top), Kerk.WithAlpha(c1, 0.55f));
        DrawRect(new Rect2(left, top, w / 3f - 1f, bottom - top), Kerk.WithAlpha(c2, 0.6f));
        DrawRect(new Rect2(right - w / 3f + 1f, top, w / 3f - 1f, bottom - top), Kerk.WithAlpha(c3, 0.55f));
        // Lead cames.
        DrawLine(new Vector2(left + w / 3f, top), new Vector2(left + w / 3f, bottom), new Color(0.04f, 0.02f, 0.03f, 0.8f), 1.6f);
        DrawLine(new Vector2(right - w / 3f, top), new Vector2(right - w / 3f, bottom), new Color(0.04f, 0.02f, 0.03f, 0.8f), 1.6f);
        DrawLine(new Vector2(left, top + (bottom - top) * 0.5f), new Vector2(right, top + (bottom - top) * 0.5f), new Color(0.04f, 0.02f, 0.03f, 0.7f), 1.4f);
        DrawLine(new Vector2(left, top), new Vector2(right, top), new Color(0.04f, 0.02f, 0.03f, 0.7f), 1.4f);
        KerkDraw.Glow(this, new Vector2(rect.Position.X + rect.Size.X * 0.5f, rect.Position.Y + rect.Size.Y * 0.6f), rect.Size.X * 0.46f, Kerk.WithAlpha(Kerk.Flame, 0.10f), 5);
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
            "damage" => new Color("#d9534f"),
            "cleave" => new Color("#e07b39"),
            "move" or "move_forward" or "move_left" or "move_right" => new Color("#3f8fd1"),
            "heal" => new Color("#3fae6d"),
            "corpse" => new Color("#a49aa8"),
            "fire" => new Color("#f07a2f"),
            "shock" => new Color("#e8c22a"),
            "retrigger" => new Color("#9a7ee0"),
            "draw" => new Color("#3f9bb8"),
            _ => new Color("#b08a55")
        };
    }
}
