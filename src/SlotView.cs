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
    private Color _glowColor = HeideStyle.Ochre;
    private Tween? _glowTween;
    private Tween? _scaleTween;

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

        _slotLabel = new Label { Text = loc.T("ui.slot_number", slotIndex + 1), Position = new Vector2(100, 6), Size = new Vector2(52, 16), MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center };
        _slotLabel.AddThemeFontOverride("font", HeideStyle.BodyBold);
        _slotLabel.AddThemeFontSizeOverride("font_size", 10);
        _slotLabel.AddThemeColorOverride("font_color", HeideStyle.Mist);

        _enhanceIcon = new TextureRect { Position = new Vector2(118, 38), Size = new Vector2(16, 16), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
        _enhanceLabel = new Label
        {
            Position = new Vector2(99, 53),
            Size = new Vector2(54, 52),
            MouseFilter = MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _enhanceLabel.AddThemeFontOverride("font", HeideStyle.BodyBold);
        _enhanceLabel.AddThemeFontSizeOverride("font_size", 9);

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
            _enhanceIcon.Modulate = EnhancementColor(enhancement.Value);
            _enhanceIcon.Visible = true;
            string name = _loc.T("enhancement." + enhancement.Value.ToString().ToLowerInvariant());
            _enhanceLabel.Text = $"{name} {_loc.T("ui.charges", charges)}";
            _enhanceLabel.AddThemeColorOverride("font_color", EnhancementColor(enhancement.Value));
        }
        else
        {
            _enhanceIcon.Visible = false;
            _enhanceLabel.Text = _loc.T("ui.no_enhancement");
            _enhanceLabel.AddThemeColorOverride("font_color", HeideStyle.WithAlpha(HeideStyle.MistDim, 0.75f));
        }
        QueueRedraw();
    }

    public static Color EnhancementColor(EnhancementType type)
    {
        return type switch
        {
            EnhancementType.Fire => new Color("#e8925a"),
            EnhancementType.Shock => new Color("#ebcc72"),
            EnhancementType.Retrigger => new Color("#b49be0"),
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

        // Drag glow sits around and inside the card-shaped bay.
        float drag = _dragGlowAmount;
        float drop = _dropHighlight ? 1f : 0f;
        if (drag > 0.001f || drop > 0.001f)
        {
            float glow = Mathf.Max(drag * 0.85f, drop);
            HeideStyle.StrokeRound(this, bay.Grow(3f), 14f, WithAlpha(Anim.SlotGlowColor, Anim.SlotGlowOuterAlpha * glow), 7f);
            HeideStyle.StrokeRound(this, bay.Grow(1f), 12f, WithAlpha(Anim.SlotDropColor, Anim.SlotGlowInnerAlpha * glow), 3f);
            HeideStyle.FillRound(this, bay, 11f, WithAlpha(Anim.SlotDropColor, (Anim.SlotGlowFillAlpha + (Anim.SlotDropFillAlpha - Anim.SlotGlowFillAlpha) * drop) * glow));
        }

        // A painted niche cut into the peat panel.
        HeideStyle.FillRound(this, bay, 11f, Anim.SlotBayColor);
        HeideStyle.FillRound(this, bay.Grow(-2f), 9.5f, new Color(0.16f, 0.14f, 0.17f, 0.55f));
        HeideStyle.FillRound(this, bay, 11f, new Color(Anim.SlotBayColor, 0.55f));
        HeideStyle.FillRound(this, new Rect2(bay.Position.X + 4f, bay.Position.Y + 2f, bay.Size.X - 8f, 10f), 6f, new Color(0.04f, 0.03f, 0.05f, 0.5f));

        if (_glow > 0.001f)
        {
            HeideStyle.FillRound(this, bay, 11f, WithAlpha(_glowColor, _glow * Anim.SlotPulseFillAlpha));
            HeideStyle.StrokeRound(this, bay.Grow(1f), 12f, WithAlpha(_glowColor, _glow * Anim.SlotPulseBorderAlpha), 2f + 2f * _glow);
        }

        Color border = _dropHighlight ? Anim.SlotDropColor : Anim.SlotBorderColor;
        HeideStyle.StrokeRound(this, bay, 11f, border, _dropHighlight ? 2.6f : 1.6f);
        HeideStyle.StitchedFrame(this, bay.Grow(-6f), WithAlpha(_def != null ? HeideStyle.Ochre : HeideStyle.MistDim, 0.5f), 5f, 4f, 1.3f);

        // Stitched guide lines in the side column.
        HeideStyle.Stitches(this, new Vector2(100f, 25f), new Vector2(152f, 25f), HeideStyle.WithAlpha(HeideStyle.Ochre, 0.4f), 4f, 4f, 1.2f);
        HeideStyle.Stitches(this, new Vector2(101f, 28f), new Vector2(101f, 114f), HeideStyle.WithAlpha(HeideStyle.MistDim, 0.22f), 4f, 4f, 1.2f);

        if (_def == null && _text != null)
        {
            Vector2 center = new(bay.Position.X + bay.Size.X * 0.5f, bay.Position.Y + bay.Size.Y * 0.5f - 8f);
            HeideStyle.HeatherSprig(this, center + new Vector2(0f, 14f), 24f, HeideStyle.WithAlpha(HeideStyle.MossLight, 0.55f), HeideStyle.WithAlpha(HeideStyle.HeatherLight, 0.7f), 1.6f);
            DrawString(HeideStyle.BodyBold, new Vector2(bay.Position.X, bay.Position.Y + bay.Size.Y * 0.5f + 26f),
                _loc.T("ui.empty_slot"), HorizontalAlignment.Center, bay.Size.X, 10, Anim.SlotEmptyTextColor);
        }
    }
}
