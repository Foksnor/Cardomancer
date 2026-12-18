using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// Draws a card as a handwritten permit or tally slip: aged paper with a deckled edge,
/// an iron-gall double rule, a woodcut-style art stamp and a wax-seal rarity mark.
/// </summary>
public partial class CardView : Control
{
    public CardDef Def { get; private set; } = null!;
    public bool Compact { get; private set; }
    public bool Selected { get; set; }

    /// <summary>When true the card shows its leather-and-thread back (used for cards dealt from the draw pile).</summary>
    public bool Back { get; set; }

    /// <summary>Loose slips in the hand and piles rest at a small deterministic tilt, like papers laid on a ledger.</summary>
    public bool LoosePaper { get; set; }

    /// <summary>Seed for the loose-paper tilt. Hand cards pass their uid; others use the card id hash.</summary>
    public int LooseSeed { get; set; }

    public event System.Action<CardView>? Hovered;
    public event System.Action<CardView>? Unhovered;
    public event System.Action<CardView>? Clicked;

    private CardText _text = null!;
    private Color _rarityColor = RegisterTheme.Ochre;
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
        Back = false;
        _faceScale = compact ? 1f : faceScale;
        _rarityColor = IconLibrary.RarityColor(def.Rarity);
        if (LooseSeed == 0) LooseSeed = RegisterTheme.SeedOf(def.Id);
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

        float tilt = 0f;
        if (LoosePaper && !Compact)
        {
            float hsh = RegisterTheme.Hash01(LooseSeed * 31 + 11);
            tilt = (hsh - 0.5f) * 0.062f * (1f - _highlight);
        }

        if (!Mathf.IsEqualApprox(_faceScale, 1f) || Mathf.Abs(_lift) > 0.001f || Mathf.Abs(tilt) > 0.0001f)
        {
            Vector2 c = logical * 0.5f;
            float cs = Mathf.Cos(tilt);
            float sn = Mathf.Sin(tilt);
            Vector2 rotated = new Vector2(c.X * cs - c.Y * sn, c.X * sn + c.Y * cs) * _faceScale;
            DrawSetTransform(c * _faceScale + new Vector2(0f, -_lift) - rotated, tilt, Vector2.One * _faceScale);
        }

        int seed = RegisterTheme.SeedOf(Def.Id);
        var rect = new Rect2(Vector2.Zero, logical);
        if (Back)
        {
            DrawBack(w, h, seed);
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            return;
        }

        // Two soft paper shadows so the slip sits above the ledger.
        RegisterTheme.DrawDeckled(this, new Rect2(2.5f, 3.5f, w, h), new Color(0.09f, 0.06f, 0.03f, 0.34f), seed, 1.3f);
        RegisterTheme.DrawDeckled(this, new Rect2(1f, 1.5f, w, h), new Color(0.09f, 0.06f, 0.03f, 0.18f), seed, 1.3f);
        RegisterTheme.DrawDeckled(this, rect, RegisterTheme.CardPaper, seed, 1.25f);
        DrawRect(new Rect2(2f, 2f, w - 4f, 11f), new Color(RegisterTheme.OchreDark, 0.07f));
        DrawRect(new Rect2(2f, h - 13f, w - 4f, 11f), new Color(RegisterTheme.InkSoft, 0.09f));
        RegisterTheme.DrawPaperSpecks(this, rect.Grow(-3f), seed + 5, 18, new Color(RegisterTheme.InkSoft, 0.15f), 1.15f);

        // Iron-gall double rule.
        DrawRect(new Rect2(4.5f, 4.5f, w - 9f, h - 9f), new Color(RegisterTheme.Ink, 0.62f), false, 1.2f);
        DrawRect(new Rect2(7f, 7f, w - 14f, h - 14f), new Color(RegisterTheme.Ink, 0.26f), false, 1f);
        DrawCornerMarks(w, h);

        if (Selected)
            RegisterTheme.DrawDashedRect(this, new Rect2(5.5f, 5.5f, w - 11f, h - 11f), new Color(RegisterTheme.ThreadRed, 0.9f), 2f, 5f, 3.5f);

        string name = _text.Name(Def);
        int markCount = RarityMarks(Def.Rarity);
        bool ribbon = markCount > 1;
        bool goldRing = markCount > 2;

        if (Compact)
        {
            DrawCompact(w, h, name, seed, markCount, ribbon, goldRing);
        }
        else
        {
            DrawFull(w, h, name, seed, markCount, ribbon, goldRing);
        }

        if (_highlight > 0.001f)
        {
            float a = _highlight;
            RegisterTheme.DrawDeckledOutline(this, new Rect2(-2.5f, -2.5f, w + 5f, h + 5f),
                new Color(Anim.CardHoverColor, Anim.CardHoverHaloAlpha * a), Anim.CardHoverHaloWidth, seed, 1.2f, 9f);
            RegisterTheme.DrawDeckledOutline(this, new Rect2(-0.5f, -0.5f, w + 1f, h + 1f),
                new Color(Anim.CardHoverColor, a), Anim.CardHoverBorderWidth, seed, 1.2f, 9f);
            DrawRect(new Rect2(5.5f, 5.5f, w - 11f, h - 11f), new Color(Anim.CardHoverInnerColor, Anim.CardHoverInnerAlpha * a), false, 1f);
        }

        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void DrawCornerMarks(float w, float h)
    {
        Color ochre = new(RegisterTheme.OchreDark, 0.65f);
        DrawRect(new Rect2(9f, 9f, 4f, 1.5f), ochre);
        DrawRect(new Rect2(9f, 9f, 1.5f, 4f), ochre);
        DrawRect(new Rect2(w - 13f, 9f, 4f, 1.5f), ochre);
        DrawRect(new Rect2(w - 10.5f, 9f, 1.5f, 4f), ochre);
        DrawRect(new Rect2(9f, h - 10.5f, 4f, 1.5f), ochre);
        DrawRect(new Rect2(9f, h - 13f, 1.5f, 4f), ochre);
        DrawRect(new Rect2(w - 13f, h - 10.5f, 4f, 1.5f), ochre);
        DrawRect(new Rect2(w - 10.5f, h - 13f, 1.5f, 4f), ochre);
    }

    private void DrawFull(float w, float h, string name, int seed, int markCount, bool ribbon, bool goldRing)
    {
        // Handwritten heading in an antique serif.
        DrawFittedName(RegisterTheme.TitleFont, name, 5f, 19f, w - 10f, 14, 8, HorizontalAlignment.Center, RegisterTheme.Ink);

        // Woodcut-printed art stamp.
        Color accent = ArtAccent(Def.Art);
        var art = new Rect2(w / 2f - 24f, 25f, 48f, 45f);
        DrawRect(new Rect2(art.Position + new Vector2(1.5f, 2f), art.Size), new Color(RegisterTheme.Ink, 0.22f));
        DrawRect(art, accent);
        DrawHatch(art);
        DrawRect(new Rect2(art.Position + new Vector2(2f, 2f), art.Size - new Vector2(4f, 4f)), new Color(RegisterTheme.CreamText, 0.32f), false, 1f);
        DrawRect(new Rect2(art.Position + new Vector2(4f, 4f), art.Size - new Vector2(8f, 8f)), new Color(RegisterTheme.CreamText, 0.16f), false, 1f);
        DrawRect(art, new Color(RegisterTheme.Ink, 0.82f), false, 1.4f);
        DrawTextureRect(IconLibrary.Get(Def.Art), art.Grow(-9f), false, RegisterTheme.CreamText);

        // A small printed rule under the art block.
        DrawLine(new Vector2(w / 2f - 26f, 74f), new Vector2(w / 2f + 26f, 74f), new Color(RegisterTheme.Ink, 0.35f), 1f);

        // Effect lines.
        float sy = 91f;
        int count = 0;
        foreach (var step in Def.Steps)
        {
            if (sy > h - 20f) break;
            string iconName = IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction);
            var icon = IconLibrary.Get(iconName);
            DrawTextureRect(icon, new Rect2(7f, sy - 10f, 13f, 13f), false, StepInk(iconName));
            string label = RegisterTheme.FitText(_text.ShortStep(step), RegisterTheme.BodyBoldFont, 11, w - 33f);
            DrawString(RegisterTheme.BodyBoldFont, new Vector2(23f, sy + 1f), label, HorizontalAlignment.Left, w - 30f, 11, RegisterTheme.Ink);
            sy += 17f;
            count++;
        }
        if (count == 0)
            DrawString(RegisterTheme.BodyItalicFont, new Vector2(8f, 96f), RegisterTheme.FitText(_text.TargetLine(Def), RegisterTheme.BodyItalicFont, 10, w - 18f), HorizontalAlignment.Left, w - 16f, 10, RegisterTheme.InkSoft);
        else if (sy > h - 12f)
            DrawString(RegisterTheme.BodyBoldFont, new Vector2(5f, h - 12f), "...", HorizontalAlignment.Right, w - 28f, 11, RegisterTheme.InkSoft);

        // Wax-seal rarity mark at the foot of the slip.
        RegisterTheme.DrawWaxSeal(this, new Vector2(w - 16f, h - 16f), 10.5f, _rarityColor,
            markCount, ribbon, goldRing, seed: seed + 3, ribbonLen: 1.1f);
    }

    private void DrawCompact(float w, float h, string name, int seed, int markCount, bool ribbon, bool goldRing)
    {
        Color accent = ArtAccent(Def.Art);
        var art = new Rect2(8f, 23f, 22f, 22f);
        DrawRect(art, accent);
        DrawRect(art, new Color(RegisterTheme.Ink, 0.7f), false, 1.2f);
        DrawTextureRect(IconLibrary.Get(Def.Art), art.Grow(-4f), false, RegisterTheme.CreamText);

        DrawFittedName(RegisterTheme.TitleFont, name, 35f, 20f, w - 56f, 13, 8, HorizontalAlignment.Left, RegisterTheme.Ink);

        float sy = 40f;
        foreach (var step in Def.Steps)
        {
            if (sy > h - 10f) break;
            string iconName = IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction);
            DrawTextureRect(IconLibrary.Get(iconName), new Rect2(8f, sy - 10f, 12f, 12f), false, StepInk(iconName));
            string label = RegisterTheme.FitText(_text.ShortStep(step), RegisterTheme.BodyBoldFont, 10, w - 78f);
            DrawString(RegisterTheme.BodyBoldFont, new Vector2(24f, sy + 1f), label, HorizontalAlignment.Left, w - 78f, 10, RegisterTheme.Ink);
            sy += 15f;
        }
        if (Def.Steps.Count == 0)
            DrawString(RegisterTheme.BodyItalicFont, new Vector2(35f, 40f), RegisterTheme.FitText(_text.TargetLine(Def), RegisterTheme.BodyItalicFont, 10, w - 54f), HorizontalAlignment.Left, w - 54f, 10, RegisterTheme.InkSoft);

        RegisterTheme.DrawWaxSeal(this, new Vector2(w - 15f, h - 15f), 10f, _rarityColor,
            markCount, ribbon, goldRing, seed: seed + 3, ribbonLen: 1.05f);
    }

    private void DrawHatch(Rect2 art)
    {
        Color h = new(RegisterTheme.CreamText, 0.12f);
        for (int i = 0; i < 5; i++)
        {
            float x = art.Position.X + 6f + i * 10f;
            float y0 = art.Position.Y + art.Size.Y - 2f;
            float x1 = Mathf.Min(x + 14f, art.End.X - 3f);
            float y1 = art.Position.Y + 2f + Mathf.Max(0f, x + 14f - (art.End.X - 3f));
            DrawLine(new Vector2(x, y0), new Vector2(x1, y1), h, 1.2f, true);
        }
    }

    private void DrawBack(float w, float h, int seed)
    {
        RegisterTheme.DrawDeckled(this, new Rect2(2.5f, 3.5f, w, h), new Color(0.08f, 0.05f, 0.03f, 0.36f), seed, 1.3f);
        RegisterTheme.DrawDeckled(this, new Rect2(0, 0, w, h), new Color("#3b2719"), seed + 77, 1.3f);

        // Leather grain and aging.
        DrawRect(new Rect2(3f, 3f, w - 6f, 10f), new Color(RegisterTheme.OchreDark, 0.18f));
        DrawRect(new Rect2(3f, h - 13f, w - 6f, 10f), new Color(0f, 0f, 0f, 0.18f));
        RegisterTheme.DrawPaperSpecks(this, new Rect2(4, 4, w - 8, h - 8), seed + 12, 22, new Color(RegisterTheme.OchreLight, 0.16f), 1.3f);

        DrawRect(new Rect2(4.5f, 4.5f, w - 9f, h - 9f), new Color(RegisterTheme.OchreLight, 0.68f), false, 1.4f);
        DrawRect(new Rect2(7.5f, 7.5f, w - 15f, h - 15f), new Color(RegisterTheme.Ochre, 0.45f), false, 1f);

        // Red thread cross-stitching.
        Color thread = new(RegisterTheme.ThreadRed, 0.88f);
        RegisterTheme.DrawDashedPolyline(this, new[] { new Vector2(10f, 10f), new Vector2(w - 10f, h - 10f) }, thread, 2.1f, 6f, 4f);
        RegisterTheme.DrawDashedPolyline(this, new[] { new Vector2(w - 10f, 10f), new Vector2(10f, h - 10f) }, thread, 2.1f, 6f, 4f);

        // Gilt corner pieces.
        Color gilt = new(RegisterTheme.OchreLight, 0.55f);
        DrawColoredPolygon(new[] { new Vector2(9f, 9f), new Vector2(22f, 9f), new Vector2(9f, 22f) }, gilt);
        DrawColoredPolygon(new[] { new Vector2(w - 9f, 9f), new Vector2(w - 22f, 9f), new Vector2(w - 9f, 22f) }, gilt);
        DrawColoredPolygon(new[] { new Vector2(9f, h - 9f), new Vector2(22f, h - 9f), new Vector2(9f, h - 22f) }, gilt);
        DrawColoredPolygon(new[] { new Vector2(w - 9f, h - 9f), new Vector2(w - 22f, h - 9f), new Vector2(w - 9f, h - 22f) }, gilt);

        // Buckrider seal with ribbons.
        RegisterTheme.DrawWaxSeal(this, new Vector2(w / 2f, h / 2f - 8f), 21f, RegisterTheme.WaxRed,
            markCount: 1, ribbon: true, goldRing: true, buck: true, seed: seed + 9, ribbonLen: 1.6f);
    }

    private void DrawFittedName(Font font, string name, float x, float y, float width, int preferred, int minimum, HorizontalAlignment align, Color color)
    {
        int size = preferred;
        while (size > minimum && font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > width)
            size--;
        DrawString(font, new Vector2(x, y), RegisterTheme.FitText(name, font, size, width), align, width, size, color);
    }

    private static int RarityMarks(string? rarity)
    {
        return (rarity ?? "").ToLowerInvariant() switch
        {
            "rare" => 3,
            "uncommon" => 2,
            _ => 1
        };
    }

    private static Color ArtAccent(string art)
    {
        return art switch
        {
            "damage" => new Color("#9c3a2c"),
            "cleave" => new Color("#a55429"),
            "move" or "move_forward" or "move_left" or "move_right" => new Color("#3e657f"),
            "heal" => new Color("#4c7052"),
            "corpse" => new Color("#6d6455"),
            "fire" => new Color("#ad5628"),
            "shock" => new Color("#8c6f22"),
            "retrigger" => new Color("#68507e"),
            "draw" => new Color("#3c6c74"),
            _ => new Color("#5b6b78")
        };
    }

    private static Color StepInk(string iconName)
    {
        return iconName switch
        {
            "damage" or "cleave" => new Color("#9c3a2c"),
            "move" or "move_forward" or "move_left" or "move_right" => new Color("#3e657f"),
            "heal" => new Color("#4c7052"),
            "corpse" => new Color("#6d6455"),
            "fire" => new Color("#ad5628"),
            "shock" => new Color("#8c6f22"),
            "retrigger" => new Color("#68507e"),
            "draw" or "discard" => new Color("#3c6c74"),
            _ => new Color("#5a442d")
        };
    }
}
