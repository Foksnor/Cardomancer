using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>One active slot: shows the card face, or an empty slot, plus enhancement and charges.</summary>
public partial class SlotView : Control
{
    public int SlotIndex { get; private set; }
    public CardView? Card { get; private set; }
    private bool _dropHighlight;
    public bool DropHighlight
    {
        get => _dropHighlight;
        set { _dropHighlight = value; QueueRedraw(); }
    }

    private CardText _text = null!;
    private Loc _loc = null!;
    private CardDef? _def;
    private EnhancementType? _enhancement;
    private int _charges;
    private Label _slotLabel = null!;
    private Label _enhanceLabel = null!;
    private Control _cardHolder = null!;
    private TextureRect _enhanceIcon = null!;

    private float _glow;
    private Color _glowColor = new("#e0b341");
    private Tween? _glowTween;
    private Tween? _scaleTween;

    public static readonly Vector2 SlotSize = new(146, 120);
    public static readonly Vector2 CardSize = new(142, 84);

    public void Setup(int slotIndex, Loc loc, CardText text)
    {
        SlotIndex = slotIndex;
        _loc = loc;
        _text = text;
        CustomMinimumSize = SlotSize;
        Size = SlotSize;
        MouseFilter = MouseFilterEnum.Stop;
        PivotOffset = SlotSize * 0.5f;

        _slotLabel = new Label { Text = loc.T("ui.slot_number", slotIndex + 1), Position = new Vector2(6, 2) };
        _slotLabel.AddThemeFontSizeOverride("font_size", 10);
        _slotLabel.AddThemeColorOverride("font_color", new Color("#8b97a8"));
        _slotLabel.MouseFilter = MouseFilterEnum.Ignore;

        _enhanceIcon = new TextureRect { Position = new Vector2(6, SlotSize.Y - 19), Size = new Vector2(13, 13), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
        _enhanceLabel = new Label { Position = new Vector2(22, SlotSize.Y - 21), Size = new Vector2(SlotSize.X - 24, 18), MouseFilter = MouseFilterEnum.Ignore };
        _enhanceLabel.AddThemeFontSizeOverride("font_size", 10);

        _cardHolder = new Control { Position = new Vector2(2, 13), Size = CardSize, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_slotLabel);
        AddChild(_cardHolder);
        AddChild(_enhanceIcon);
        AddChild(_enhanceLabel);
    }

    /// <summary>Global rectangle of the card area, used for card flight animations.</summary>
    public Rect2 CardRect() => new(_cardHolder.GlobalPosition, CardSize);

    public void SetData(CardDef? def, EnhancementType? enhancement, int charges, System.Action<CardView>? onHover, System.Action<CardView>? onUnhover)
    {
        bool cardChanged = (_def?.Id != def?.Id) || ((Card == null) != (def == null));
        _def = def;
        _enhancement = enhancement;
        _charges = charges;

        if (cardChanged)
        {
            if (Card != null)
            {
                Card.QueueFree();
                Card = null;
            }
            if (def != null)
            {
                var view = new CardView { MouseFilter = MouseFilterEnum.Stop };
                _cardHolder.AddChild(view);
                view.Setup(def, _text, compact: true);
                view.Size = CardSize;
                view.Hovered += v => onHover?.Invoke(v);
                view.Unhovered += v => onUnhover?.Invoke(v);
                Card = view;
            }
        }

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
            _enhanceLabel.AddThemeColorOverride("font_color", new Color("#5f6b7c"));
        }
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

    public override void _Draw()
    {
        var full = new Rect2(0, 0, Size.X, Size.Y);
        DrawRect(full, new Color("#101622"));
        if (_glow > 0.001f)
        {
            DrawRect(full.Grow(-1f), new Color(_glowColor, _glow * 0.20f));
            DrawRect(full.Grow(1.5f), new Color(_glowColor, _glow * 0.85f), false, 2f + 3f * _glow);
        }
        DrawRect(full, _dropHighlight ? new Color("#e0b341") : new Color("#2c3a52"), false, _dropHighlight ? 2.5f : 1f);
        if (_def == null && _text != null)
        {
            var font = ThemeDB.FallbackFont;
            var inner = new Rect2(4, 14, Size.X - 8, 86);
            DrawRect(inner, new Color("#0c111a"));
            DrawRect(inner, new Color("#243044"), false, 1f);
            DrawString(font, new Vector2(4, 62), _loc.T("ui.empty_slot"), HorizontalAlignment.Center, Size.X - 8, 12, new Color("#67758a"));
        }
    }
}
