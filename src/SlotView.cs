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

    public static readonly Vector2 SlotSize = new(146, 120);

    public void Setup(int slotIndex, Loc loc, CardText text)
    {
        SlotIndex = slotIndex;
        _loc = loc;
        _text = text;
        CustomMinimumSize = SlotSize;
        Size = SlotSize;
        MouseFilter = MouseFilterEnum.Stop;

        _slotLabel = new Label { Text = loc.T("ui.slot_number", slotIndex + 1), Position = new Vector2(6, 2) };
        _slotLabel.AddThemeFontSizeOverride("font_size", 10);
        _slotLabel.AddThemeColorOverride("font_color", new Color("#8b97a8"));
        _slotLabel.MouseFilter = MouseFilterEnum.Ignore;

        _enhanceIcon = new TextureRect { Position = new Vector2(6, SlotSize.Y - 19), Size = new Vector2(13, 13), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
        _enhanceLabel = new Label { Position = new Vector2(22, SlotSize.Y - 21), Size = new Vector2(SlotSize.X - 24, 18), MouseFilter = MouseFilterEnum.Ignore };
        _enhanceLabel.AddThemeFontSizeOverride("font_size", 10);

        _cardHolder = new Control { Position = new Vector2(2, 13), Size = new Vector2(SlotSize.X - 4, 84), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_slotLabel);
        AddChild(_cardHolder);
        AddChild(_enhanceIcon);
        AddChild(_enhanceLabel);
    }

    public void SetData(CardDef? def, EnhancementType? enhancement, int charges, System.Action<CardView>? onHover, System.Action<CardView>? onUnhover)
    {
        _def = def;
        _enhancement = enhancement;
        _charges = charges;

        if (Card != null)
        {
            Card.QueueFree();
            Card = null;
        }
        if (def != null)
        {
            var view = new CardView();
            _cardHolder.AddChild(view);
            view.Setup(def, _text, compact: true);
            view.Size = new Vector2(142, 84);
            view.Hovered += v => onHover?.Invoke(v);
            view.Unhovered += v => onUnhover?.Invoke(v);
            Card = view;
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

    public override void _Draw()
    {
        var full = new Rect2(0, 0, Size.X, Size.Y);
        DrawRect(full, new Color("#101622"));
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
