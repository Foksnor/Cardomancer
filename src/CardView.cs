using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>Draws a readable card face: name, art, effect icons, and numbers.</summary>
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

        var rect = new Rect2(Vector2.Zero, logical);

        // Background and rarity border.
        DrawRect(rect, new Color("#1b2230"));
        DrawRect(new Rect2(0, 0, w, 4), _rarityColor);
        DrawRect(new Rect2(0, 0, w, 1), _rarityColor);
        DrawRect(new Rect2(0, h - 1, w, 1), _rarityColor);
        DrawRect(new Rect2(0, 0, 1, h), _rarityColor);
        DrawRect(new Rect2(w - 1, 0, 1, h), _rarityColor);
        if (Selected) DrawRect(new Rect2(3, 7, w - 6, h - 10), new Color("#e0b341"), false, 2f);

        var font = ThemeDB.FallbackFont;
        string name = _text.Name(Def);

        // Art tile in an accent color derived from the card art.
        Color accent = ArtAccent(Def.Art);

        if (Compact)
        {
            // Compact face: art on the left, name and short steps on the right.
            var artRect = new Rect2(7, 9, 22, 22);
            DrawRect(artRect, accent.Darkened(0.45f));
            DrawTextureRect(IconLibrary.Get(Def.Art), artRect.Grow(-3), false, Colors.White);
            DrawFittedName(font, name, 34, 21, w - 40, 12, 10, HorizontalAlignment.Left, new Color("#f2f5f9"));
            float y = 37;
            foreach (var step in Def.Steps)
            {
                if (y > h - 6) break;
                var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction));
                DrawTextureRect(icon, new Rect2(7, y - 10, 13, 13), false, Colors.White);
                DrawString(font, new Vector2(24, y), Fit(_text.ShortStep(step), font, 10, w - 30), HorizontalAlignment.Left, w - 30, 10, new Color("#cfd8e3"));
                y += 15;
            }
            if (Def.Steps.Count == 0)
                DrawString(font, new Vector2(34, 38), _text.TargetLine(Def), HorizontalAlignment.Left, w - 40, 9, new Color("#9aa7b8"));
            return;
        }

        // Full portrait face used by the hand, piles, and slots (slots draw the same face scaled).
        DrawFittedName(font, name, 4, 20, w - 8, 12, 9, HorizontalAlignment.Center, new Color("#f2f5f9"));

        var art = new Rect2(w / 2 - 25, 27, 50, 50);
        DrawRect(art, accent.Darkened(0.5f));
        DrawRect(new Rect2(art.Position.X, art.Position.Y, art.Size.X, 2), accent);
        DrawRect(new Rect2(art.Position.X, art.Position.Y + art.Size.Y - 2, art.Size.X, 2), accent);
        DrawTextureRect(IconLibrary.Get(Def.Art), art.Grow(-8), false, Colors.White);

        float sy = 95;
        foreach (var step in Def.Steps)
        {
            if (sy > h - 8) break;
            var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement, step.Direction));
            DrawTextureRect(icon, new Rect2(7, sy - 11, 14, 14), false, Colors.White);
            DrawString(font, new Vector2(24, sy), Fit(_text.ShortStep(step), font, 10, w - 29), HorizontalAlignment.Left, w - 29, 10, new Color("#dbe3ed"));
            sy += 17;
        }
        if (sy > h - 8)
            DrawString(font, new Vector2(5, h - 6), "...", HorizontalAlignment.Right, w - 10, 10, new Color("#9aa7b8"));

        if (_highlight > 0.001f)
        {
            float a = _highlight;
            DrawRect(new Rect2(-2f, -2f, w + 4f, h + 4f), new Color(Anim.CardHoverColor, Anim.CardHoverHaloAlpha * a), false, Anim.CardHoverHaloWidth);
            DrawRect(new Rect2(0.5f, 0.5f, w - 1f, h - 1f), new Color(Anim.CardHoverColor, a), false, Anim.CardHoverBorderWidth);
            DrawRect(new Rect2(2.5f, 2.5f, w - 5f, h - 5f), new Color(Anim.CardHoverInnerColor, Anim.CardHoverInnerAlpha * a), false, 1f);
        }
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
            "corpse" => new Color("#8e8a9e"),
            "fire" => new Color("#e0602f"),
            "shock" => new Color("#d6b23a"),
            "retrigger" => new Color("#8c6ad6"),
            "draw" => new Color("#3f8fd1"),
            _ => new Color("#4f6b8f")
        };
    }
}
