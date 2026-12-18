using System.Threading.Tasks;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// One active slot drawn as a ledger pocket stamped into the page. A card slips into the pocket
/// like a permit in a register. Empty pockets show a ghost seal and the "Empty slot" note.
/// </summary>
public partial class SlotView : Control
{
    public int SlotIndex { get; private set; }
    public CardView? Card { get; private set; }
    public event System.Action<SlotView, CardView>? CardPressed;

    public bool DropHighlight
    {
        get => _dropHighlight;
        set { _dropHighlight = value; QueueRedraw(); }
    }

    public bool DragGlow
    {
        get => _dragGlow;
        set
        {
            if (_dragGlow == value) return;
            _dragGlow = value;
            _dragGlowTween?.Kill();
            _dragGlowTween = CreateTween();
            _dragGlowTween.TweenMethod(Callable.From<float>(SetDragGlowValue), _dragGlowAmount, value ? 1f : 0f, Anim.SlotGlowTime)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        }
    }

    private bool _dropHighlight;
    private bool _dragGlow;
    private float _dragGlowAmount;
    private Tween? _dragGlowTween;

    private CardText _text = null!;
    private Loc _loc = null!;
    private int? _uid;
    private CardDef? _def;
    private EnhancementType? _enhancement;
    private int _charges;
    private Label _slotLabel = null!;
    private Label _enhanceLabel = null!;
    private TextureRect _enhanceIcon = null!;
    private Control _cardClip = null!;
    private bool _hoverEnabled = true;
    private bool _cardHovered;
    private bool _cardHidden;
    private bool _pendingInsert;
    private Tween? _slideTween;
    private System.Action<CardView>? _onHover;
    private System.Action<CardView>? _onUnhover;

    private float _glow;
    private Color _glowColor = RegisterTheme.Ochre;
    private Tween? _glowTween;
    private Tween? _scaleTween;

    public static readonly Vector2 SlotSize = new(154, 126);
    public static readonly Vector2 CardSize = CardView.FullSize * (float)Anim.SlotCardScale;
    private static readonly Rect2 BayRect = new(4, 2, 92, 120);
    private const float ClipExtraTop = 28f;
    private static readonly Vector2 SealCenter = new(126, 43);

    private float CardX => BayRect.Position.X + (BayRect.Size.X - CardSize.X) * 0.5f;
    private float ClipHomeY => (float)Anim.SlotTuck - (BayRect.Position.Y - ClipExtraTop);
    private Vector2 CardHomeLocal => new(CardX, ClipHomeY);

    public void Setup(int slotIndex, Loc loc, CardText text)
    {
        SlotIndex = slotIndex;
        _loc = loc;
        _text = text;
        CustomMinimumSize = SlotSize;
        Size = SlotSize;
        MouseFilter = MouseFilterEnum.Ignore;
        PivotOffset = SlotSize * 0.5f;

        _slotLabel = new Label { Text = loc.T("ui.slot_number", slotIndex + 1), Position = new Vector2(98, 2), Size = new Vector2(56, 15), MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center };
        _slotLabel.AddThemeFontOverride("font", RegisterTheme.TypewriterBoldFont);
        _slotLabel.AddThemeFontSizeOverride("font_size", 10);
        _slotLabel.AddThemeColorOverride("font_color", RegisterTheme.InkSoft);

        _enhanceIcon = new TextureRect
        {
            Position = SealCenter - new Vector2(7, 7),
            Size = new Vector2(14, 14),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = RegisterTheme.CreamText
        };
        _enhanceLabel = new Label
        {
            Position = new Vector2(99, 57),
            Size = new Vector2(54, 48),
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _enhanceLabel.AddThemeFontOverride("font", RegisterTheme.TypewriterFont);
        _enhanceLabel.AddThemeFontSizeOverride("font_size", 8);

        _cardClip = new Control
        {
            Position = new Vector2(BayRect.Position.X, BayRect.Position.Y - ClipExtraTop),
            Size = new Vector2(BayRect.Size.X, BayRect.Size.Y + ClipExtraTop),
            ClipContents = true,
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(_cardClip);
        AddChild(_slotLabel);
        AddChild(_enhanceIcon);
        AddChild(_enhanceLabel);
    }

    /// <summary>Global rectangle of the card at rest in its slot (top-left at the tucked home position).</summary>
    public Rect2 CardRect() => new(_cardClip.GlobalPosition + CardHomeLocal, CardSize);

    public void SetHoverEnabled(bool enabled)
    {
        _hoverEnabled = enabled;
        if (Card != null && GodotObject.IsInstanceValid(Card))
            Card.HoverEffects = enabled && !_cardHidden;
        if (!enabled)
        {
            _cardHovered = false;
            SlideCard(false);
        }
    }

    public void SetCardHiddenForDrag(bool hidden)
    {
        _cardHidden = hidden;
        if (Card == null || !GodotObject.IsInstanceValid(Card)) return;
        _slideTween?.Kill();
        _slideTween = null;
        Card.Position = CardHomeLocal;
        Card.Visible = !hidden;
        if (hidden)
        {
            _cardHovered = false;
            Card.HoverEffects = false;
        }
        else
        {
            Card.HoverEffects = _hoverEnabled;
        }
    }

    /// <summary>Marks the next card placed in this slot to enter from above the bay.</summary>
    public void PrepareInsertSlide()
    {
        _pendingInsert = true;
    }

    public async Task PlayInsertSlideAsync(double duration)
    {
        _pendingInsert = false;
        if (Card == null || !GodotObject.IsInstanceValid(Card)) return;
        _slideTween?.Kill();
        Vector2 start = CardHomeLocal - new Vector2(0f, (float)Anim.SlotInsertDrop);
        Card.Position = start;
        Card.Visible = true;
        Card.HoverEffects = false;
        var tween = Card.CreateTween();
        _slideTween = tween;
        tween.TweenProperty(Card, "position", CardHomeLocal, duration).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        bool finished = await AwaitTweenOrTimeoutAsync(tween, duration + Anim.AwaitSafetyTimeout);
        if (ReferenceEquals(_slideTween, tween)) _slideTween = null;
        if (!finished && Card != null && GodotObject.IsInstanceValid(Card) && Card.Visible && !_cardHidden)
            Card.Position = CardHomeLocal;
    }

    private async Task<bool> AwaitTweenOrTimeoutAsync(Tween tween, double timeout)
    {
        Task finished = AwaitTweenFinishedAsync(tween);
        Task timeoutTask = AwaitTimerAsync(GetTree().CreateTimer(Math.Max(0.05, timeout)));
        Task done = await Task.WhenAny(finished, timeoutTask);
        if (done == finished) return true;
        GD.PushWarning("[InputGuard] Slot slide tween did not finish in time; continuing.");
        return false;
    }

    private static async Task AwaitTweenFinishedAsync(Tween tween)
    {
        await tween.ToSignal(tween, Tween.SignalName.Finished);
    }

    private static async Task AwaitTimerAsync(SceneTreeTimer timer)
    {
        await timer.ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
    }

    private void SlideCard(bool hovered)
    {
        if (Card == null || !GodotObject.IsInstanceValid(Card) || _cardHidden) return;
        if (!_hoverEnabled && hovered) return;
        Vector2 target = CardHomeLocal - new Vector2(0f, hovered ? (float)Anim.SlotHoverSlide : 0f);
        if (Card.Position.DistanceTo(target) < 0.5f) return;
        _slideTween?.Kill();
        _slideTween = Card.CreateTween();
        _slideTween.TweenProperty(Card, "position", target, Anim.SlotHoverTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    public void SetData(int? uid, CardDef? def, EnhancementType? enhancement, int charges, System.Action<CardView>? onHover, System.Action<CardView>? onUnhover)
    {
        _onHover = onHover;
        _onUnhover = onUnhover;
        bool cardChanged = (_uid != uid) || ((Card == null) != (def == null));
        _uid = uid;
        _def = def;
        _enhancement = enhancement;
        _charges = charges;

        if (cardChanged)
        {
            _slideTween?.Kill();
            _slideTween = null;
            _cardHidden = false;
            if (Card != null)
            {
                Card.QueueFree();
                Card = null;
            }
            _cardHovered = false;
            if (def != null)
            {
                var view = new CardView();
                _cardClip.AddChild(view);
                view.Setup(def, _text, compact: false, faceScale: (float)Anim.SlotCardScale);
                view.LoosePaper = false;
                view.PivotOffset = view.Size * 0.5f;
                view.HoverLift = 0f;
                view.HoverEffects = _hoverEnabled && !_cardHidden;
                view.Hovered += v =>
                {
                    _cardHovered = true;
                    if (_hoverEnabled && !_cardHidden) SlideCard(true);
                    _onHover?.Invoke(v);
                };
                view.Unhovered += v =>
                {
                    _cardHovered = false;
                    SlideCard(false);
                    _onUnhover?.Invoke(v);
                };
                view.GuiInput += ev =>
                {
                    if (ev is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed)
                    {
                        CardPressed?.Invoke(this, view);
                        view.AcceptEvent();
                    }
                };
                Card = view;
            }
        }

        if (Card != null && GodotObject.IsInstanceValid(Card))
        {
            Card.Visible = !_cardHidden;
            Card.Scale = Vector2.One;
            Card.Rotation = 0f;
            Card.Modulate = Colors.White;
            Card.HoverEffects = _hoverEnabled && !_cardHidden;
            Card.Position = _pendingInsert
                ? CardHomeLocal - new Vector2(0f, (float)Anim.SlotInsertDrop)
                : CardHomeLocal;
        }
        _pendingInsert = false;

        if (enhancement != null)
        {
            _enhanceIcon.Texture = IconLibrary.Get(IconLibrary.EnhancementName(enhancement));
            _enhanceIcon.Visible = true;
            _enhanceIcon.Modulate = RegisterTheme.CreamText;
            string name = _loc.T("enhancement." + enhancement.Value.ToString().ToLowerInvariant());
            _enhanceLabel.Text = $"{name} {_loc.T("ui.charges", charges)}";
            _enhanceLabel.AddThemeColorOverride("font_color", EnhancementColor(enhancement.Value).Darkened(0.12f));
        }
        else
        {
            _enhanceIcon.Visible = false;
            _enhanceLabel.Text = _loc.T("ui.no_enhancement");
            _enhanceLabel.AddThemeColorOverride("font_color", new Color(RegisterTheme.InkSoft, 0.88f));
        }
        QueueRedraw();
    }

    public static Color EnhancementColor(EnhancementType type)
    {
        return type switch
        {
            EnhancementType.Fire => new Color("#b24a22"),
            EnhancementType.Shock => new Color("#96741f"),
            EnhancementType.Retrigger => new Color("#6a4f80"),
            _ => Colors.White
        };
    }

    /// <summary>Stamp-pulse the slot, for example when its card fires or gains an enhancement.</summary>
    public void Pulse(Color color, double duration, float scaleAmount = 0.05f)
    {
        _glowTween?.Kill();
        _scaleTween?.Kill();
        _glowColor = color;
        _glow = 0f;
        Scale = Vector2.One;
        QueueRedraw();

        _glowTween = CreateTween();
        _glowTween.TweenMethod(Callable.From<float>(SetGlow), 0f, 1f, duration * 0.3).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _glowTween.TweenMethod(Callable.From<float>(SetGlow), 1f, 0f, duration * 0.7).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);

        if (scaleAmount > 0f)
        {
            _scaleTween = CreateTween();
            _scaleTween.TweenProperty(this, "scale", new Vector2(1f + scaleAmount, 1f + scaleAmount), duration * 0.3).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            _scaleTween.TweenProperty(this, "scale", Vector2.One, duration * 0.7).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        }
    }

    private void SetGlow(float value)
    {
        _glow = value;
        QueueRedraw();
    }

    private void SetDragGlowValue(float value)
    {
        _dragGlowAmount = value;
        QueueRedraw();
    }

    private static Color WithAlpha(Color color, float alpha) => new(color.R, color.G, color.B, alpha);

    public override void _Draw()
    {
        var bay = BayRect;
        float drag = _dragGlowAmount;
        float drop = _dropHighlight ? 1f : 0f;

        // Pocket shadow.
        DrawRect(new Rect2(bay.Position + new Vector2(2f, 2.5f), bay.Size), new Color(0.09f, 0.06f, 0.03f, 0.24f));

        // Drag glow: ochre halo and a red thread outline waiting for a card.
        if (drag > 0.001f || drop > 0.001f)
        {
            float glow = Mathf.Max(drag * 0.8f, drop);
            DrawRect(bay.Grow(3f), WithAlpha(Anim.SlotGlowColor, 0.20f * glow), false, 6f);
            DrawRect(bay, WithAlpha(Anim.SlotGlowColor, 0.07f * glow));
            RegisterTheme.DrawDashedRect(this, bay.Grow(3f), WithAlpha(RegisterTheme.ThreadRed, 0.35f * drag + 0.70f * drop), 2.2f + 1.3f * drop, 7f, 5f);
            if (drop > 0.01f)
                DrawRect(bay.Grow(1.5f), WithAlpha(Anim.SlotDropColor, 0.85f * drop), false, 2.5f);
        }

        // Parchment pocket with double iron-gall rule.
        DrawRect(bay, _def != null ? new Color("#eeddb6") : Anim.SlotBayColor);
        DrawRect(new Rect2(bay.Position.X + 1.5f, bay.Position.Y + 1.5f, bay.Size.X - 3f, 4f), new Color(1f, 0.96f, 0.86f, 0.35f));
        DrawRect(new Rect2(bay.Position.X + 1.5f, bay.End.Y - 6f, bay.Size.X - 3f, 4.5f), new Color(RegisterTheme.Ink, 0.14f));
        RegisterTheme.DrawPaperSpecks(this, bay.Grow(-4f), 400 + SlotIndex * 31, 12, new Color(RegisterTheme.InkSoft, 0.13f), 1.1f);
        DrawRect(bay, new Color(RegisterTheme.Ink, 0.82f), false, 1.5f);
        DrawRect(bay.Grow(-3.5f), new Color(RegisterTheme.Ink, 0.26f), false, 1f);

        if (_def == null && _text != null)
        {
            // Ghost seal and stitched placeholder in an empty pocket.
            var center = new Vector2(bay.Position.X + bay.Size.X * 0.5f, bay.Position.Y + bay.Size.Y * 0.5f - 12f);
            RegisterTheme.DrawDashedRect(this, bay.Grow(-8f), new Color(RegisterTheme.OchreDark, 0.30f), 1.2f, 5f, 4f);
            DrawArc(center, 19f, 0, Mathf.Tau, 32, new Color(RegisterTheme.OchreDark, 0.34f), 1.6f, true);
            DrawArc(center, 14f, 0, Mathf.Tau, 28, new Color(RegisterTheme.OchreDark, 0.20f), 1f, true);
            RegisterTheme.DrawDiamond(this, center, 4.5f, new Color(RegisterTheme.OchreDark, 0.32f));
            RegisterTheme.DrawCenteredText(this, RegisterTheme.HandFont, _loc.T("ui.empty_slot"),
                new Vector2(bay.Position.X + bay.Size.X * 0.5f, bay.Position.Y + bay.Size.Y * 0.5f + 28f), 19, new Color("#6b5237"));
        }

        if (_glow > 0.001f)
        {
            DrawRect(bay, WithAlpha(_glowColor, _glow * 0.18f));
            DrawRect(bay.Grow(1f + 3f * _glow), WithAlpha(_glowColor, _glow * 0.85f), false, 2f + 1.5f * _glow);
            // Stamp ring around the enhancement seal.
            DrawArc(SealCenter, 11f + 10f * (1f - _glow), 0, Mathf.Tau, 28, WithAlpha(_glowColor, _glow * 0.8f), 2.2f, true);
        }

        // Enhancement seal stamp on the right of the pocket.
        if (_enhancement != null)
        {
            Color ink = EnhancementColor(_enhancement.Value);
            DrawCircle(SealCenter + new Vector2(1.2f, 1.6f), 10.5f, new Color(0.09f, 0.06f, 0.03f, 0.25f));
            DrawCircle(SealCenter, 10.5f, ink);
            DrawArc(SealCenter, 10.5f, 0, Mathf.Tau, 28, ink.Darkened(0.35f), 1.4f, true);
            DrawArc(SealCenter, 7.8f, 0, Mathf.Tau, 24, new Color(RegisterTheme.CreamText, 0.45f), 1f, true);
        }
        else
        {
            DrawArc(SealCenter, 10.5f, 0, Mathf.Tau, 28, new Color(RegisterTheme.InkFaint, 0.42f), 1.2f, true);
            RegisterTheme.DrawDiamond(this, SealCenter, 3.2f, new Color(RegisterTheme.InkFaint, 0.4f));
        }
        DrawLine(new Vector2(102f, 113f), new Vector2(150f, 113f), new Color(RegisterTheme.Ink, 0.25f), 1f);
    }
}
