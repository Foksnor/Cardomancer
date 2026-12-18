using System.Threading.Tasks;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// One active slot. The bay is card shaped and holds a full portrait card face. The card sits
/// tucked inside the bay (clipped at the bottom lip) and slides up a little on hover.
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
    private Color _glowColor = new("#e8c36a");
    private Tween? _glowTween;
    private Tween? _scaleTween;
    private double _flameTime;

    public static readonly Vector2 SlotSize = new(154, 126);
    public static readonly Vector2 CardSize = CardView.FullSize * (float)Anim.SlotCardScale;
    private static readonly Rect2 BayRect = new(4, 2, 92, 120);
    private const float ClipExtraTop = 28f;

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

        _slotLabel = new Label { Text = loc.T("ui.slot_number", slotIndex + 1), Position = new Vector2(99, 4), Size = new Vector2(54, 15), MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center };
        _slotLabel.AddThemeFontOverride("font", Kerk.HeadingBold());
        _slotLabel.AddThemeFontSizeOverride("font_size", 9);
        _slotLabel.AddThemeColorOverride("font_color", Kerk.Muted);

        _enhanceIcon = new TextureRect { Position = new Vector2(119, 38), Size = new Vector2(14, 14), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
        _enhanceLabel = new Label
        {
            Position = new Vector2(99, 55),
            Size = new Vector2(54, 44),
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _enhanceLabel.AddThemeFontOverride("font", Kerk.BodyBold());
        _enhanceLabel.AddThemeFontSizeOverride("font_size", 9);
        SetProcess(true);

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
            string name = _loc.T("enhancement." + enhancement.Value.ToString().ToLowerInvariant());
            _enhanceLabel.Text = $"{name} {_loc.T("ui.charges", charges)}";
            _enhanceLabel.AddThemeColorOverride("font_color", EnhancementColor(enhancement.Value));
        }
        else
        {
            _enhanceIcon.Visible = false;
            _enhanceLabel.Text = _loc.T("ui.no_enhancement");
            _enhanceLabel.AddThemeColorOverride("font_color", new Color("#9c8b74"));
        }
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _flameTime += delta;
        QueueRedraw();
    }

    public static Color EnhancementColor(EnhancementType type)
    {
        return type switch
        {
            EnhancementType.Fire => new Color("#ff8a4c"),
            EnhancementType.Shock => new Color("#f2d35c"),
            EnhancementType.Retrigger => new Color("#b79cff"),
            _ => Colors.White
        };
    }

    /// <summary>Glow and pulse the slot, for example when its card fires or gains an enhancement.</summary>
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

        // Carved oak choir-stall housing around the candlelit niche.
        var housing = new StyleBoxFlat
        {
            BgColor = new Color("#2a1a12"),
            BorderColor = Kerk.OakEdge,
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4
        };
        DrawStyleBox(housing, new Rect2(0f, 0f, 98f, 126f));
        DrawRect(new Rect2(2f, 118f, 94f, 6f), new Color(0.05f, 0.03f, 0.03f, 0.55f));
        KerkDraw.Arch(this, new Rect2(bay.Position.X + 2f, bay.Position.Y + 2f, bay.Size.X - 4f, bay.Size.Y - 4f), new Color("#0b0708"), Kerk.WithAlpha(Kerk.GoldDeep, 0.7f), 1.2f, 0.16f);

        // Drag glow sits around and inside the card-shaped niche.
        float drag = _dragGlowAmount;
        float drop = _dropHighlight ? 1f : 0f;
        if (drag > 0.001f || drop > 0.001f)
        {
            float glow = Mathf.Max(drag * 0.85f, drop);
            var halo = new StyleBoxFlat
            {
                BgColor = new Color(0, 0, 0, 0),
                BorderColor = WithAlpha(Anim.SlotGlowColor, Anim.SlotGlowOuterAlpha * glow),
                BorderWidthLeft = 6, BorderWidthRight = 6, BorderWidthTop = 6, BorderWidthBottom = 6,
                CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4
            };
            DrawStyleBox(halo, bay.Grow(2f));
            KerkDraw.Arch(this, bay, WithAlpha(Anim.SlotDropColor, (Anim.SlotGlowFillAlpha + (Anim.SlotDropFillAlpha - Anim.SlotGlowFillAlpha) * drop) * glow), null, 1f, 0.16f);
        }

        KerkDraw.Arch(this, bay, Kerk.WithAlpha(new Color("#0c0809"), 0.55f), null, 1f, 0.16f);
        if (_dropHighlight)
            KerkDraw.Arch(this, bay.Grow(1f), new Color(0, 0, 0, 0), Anim.SlotDropColor, 2.6f, 0.16f);
        else
            KerkDraw.Arch(this, bay, new Color(0, 0, 0, 0), Kerk.WithAlpha(Kerk.Brass, 0.72f), 1.4f, 0.16f);

        if (_glow > 0.001f)
        {
            KerkDraw.Arch(this, bay.Grow(-1f), WithAlpha(_glowColor, _glow * Anim.SlotPulseFillAlpha), null, 1f, 0.16f);
            KerkDraw.Arch(this, bay.Grow(2f), new Color(0, 0, 0, 0), WithAlpha(_glowColor, _glow * Anim.SlotPulseBorderAlpha), 2.5f + 2f * _glow, 0.16f);
        }

        // Warm candlelight rising from the niche floor.
        KerkDraw.Glow(this, new Vector2(bay.Position.X + bay.Size.X * 0.5f, bay.Position.Y + bay.Size.Y - 14f), bay.Size.X * 0.62f, Kerk.WithAlpha(Kerk.Candle, 0.11f + 0.03f * Mathf.Sin((float)_flameTime * 2.1f + SlotIndex)), 6);

        if (_def == null && _text != null)
        {
            var font = Kerk.Body();
            DrawString(font, new Vector2(bay.Position.X, bay.Position.Y + bay.Size.Y * 0.5f + 4f),
                _loc.T("ui.empty_slot"), HorizontalAlignment.Center, bay.Size.X, 12, Kerk.Muted);
            KerkDraw.Diamond(this, new Vector2(bay.Position.X + bay.Size.X * 0.5f, bay.Position.Y + bay.Size.Y * 0.5f - 16f), 4f, Kerk.WithAlpha(Kerk.Brass, 0.35f));
        }

        // Carved side pilaster, small gilt rule under the slot number, and a candle sconce.
        DrawRect(new Rect2(95f, 5f, 1.5f, 116f), Kerk.WithAlpha(Kerk.OakEdge, 0.85f));
        DrawRect(new Rect2(97f, 5f, 1f, 116f), new Color(0f, 0f, 0f, 0.5f));
        KerkDraw.OrnamentRule(this, new Vector2(101f, 22f), new Vector2(150f, 22f), Kerk.WithAlpha(Kerk.Brass, 0.65f), 1f);
        KerkDraw.Candle(this, new Vector2(127f, 125f), 10f, (float)_flameTime * 5.2f + SlotIndex * 1.7f, 0.78f);
    }
}
