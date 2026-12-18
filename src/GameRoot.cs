using System.Collections.Generic;
using System.Linq;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

public partial class GameRoot : Control
{
    private static readonly Color TextColor = new("#e6edf5");
    private static readonly Color MutedColor = new("#9aa7b8");
    private static readonly Color GoldColor = new("#e0b341");

    private GameData _data = null!;
    private Loc _loc = null!;
    private CardText _cardText = null!;
    private GameEngine _engine = null!;
    private GameState? _state;
    private string _savePath = "";

    private SubViewport _viewport = null!;
    private RoomView _room = null!;
    private Label _hudLabel = null!;
    private Label _statusLabel = null!;
    private readonly SlotView[] _slotViews = new SlotView[4];
    private Control _handArea = null!;
    private Button _drawBtn = null!;
    private Button _discardBtn = null!;
    private Button _endTurnBtn = null!;
    private Button _previewBtn = null!;

    private Control _overlayLayer = null!;
    private PanelContainer _tooltip = null!;
    private VBoxContainer _tooltipBox = null!;

    private Control _pileOverlay = null!;
    private Label _pileTitle = null!;
    private Label _pileBanner = null!;
    private GridContainer _pileGrid = null!;
    private ScrollContainer _pileScroll = null!;

    private Control _previewOverlay = null!;
    private VBoxContainer _previewList = null!;

    private Control _rewardOverlay = null!;
    private Control _rewardRow = null!;

    private Control _resultOverlay = null!;
    private Label _resultTitle = null!;
    private Label _resultText = null!;

    private Control _startOverlay = null!;
    private Button _resumeBtn = null!;
    private Label _startError = null!;

    private bool _dragging;
    private int _dragHandIndex = -1;
    private CardView? _dragGhost;
    private CardView? _dragSource;
    private Vector2 _mousePos = new(640, 360);

    public override void _Ready()
    {
        _savePath = ProjectSettings.GlobalizePath("user://save.json");
        try
        {
            _data = GameData.Load(
                Godot.FileAccess.GetFileAsString("res://data/balance.json"),
                Godot.FileAccess.GetFileAsString("res://data/cards.json"));
            _loc = Loc.FromJson(Godot.FileAccess.GetFileAsString("res://translations/en.json"));
        }
        catch (System.Exception ex)
        {
            GD.PushError("Could not load game data: " + ex.Message);
            var error = new Label { Text = "Could not load game data: " + ex.Message, Position = new Vector2(40, 40) };
            AddChild(error);
            return;
        }

        _cardText = new CardText(_data, _loc);
        _engine = new GameEngine(_data, _loc);
        BuildUi();
        ShowStartOverlay();
    }

    // ------------------------------------------------------------------ UI construction

    private void BuildUi()
    {
        var bg = new ColorRect { Color = new Color("#0b1018"), Position = Vector2.Zero, Size = new Vector2(1280, 720), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(bg);

        // Top: angled 3D test room in a SubViewport.
        var svc = new SubViewportContainer { Position = new Vector2(0, 0), Size = new Vector2(1280, 412), Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(svc);
        _viewport = new SubViewport
        {
            Size = new Vector2I(1280, 412),
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            HandleInputLocally = false,
            TransparentBg = false
        };
        svc.AddChild(_viewport);
        _room = new RoomView { Name = "Room3D" };
        _viewport.AddChild(_room);

        // Divider and bottom 2D UI panel.
        AddChild(new ColorRect { Color = new Color("#2c3a52"), Position = new Vector2(0, 412), Size = new Vector2(1280, 2), MouseFilter = MouseFilterEnum.Ignore });
        AddChild(new ColorRect { Color = new Color("#121926"), Position = new Vector2(0, 414), Size = new Vector2(1280, 306), MouseFilter = MouseFilterEnum.Ignore });

        // HUD over the room.
        _hudLabel = new Label { Position = new Vector2(14, 8), Size = new Vector2(900, 26), MouseFilter = MouseFilterEnum.Ignore };
        _hudLabel.AddThemeFontSizeOverride("font_size", 16);
        _hudLabel.AddThemeColorOverride("font_color", TextColor);
        _hudLabel.AddThemeColorOverride("font_outline_color", new Color("#070a10"));
        _hudLabel.AddThemeConstantOverride("outline_size", 6);
        AddChild(_hudLabel);

        // Active slots on the left.
        var slotsTitle = new Label { Text = _loc.T("ui.slots"), Position = new Vector2(16, 416), Size = new Vector2(300, 20), MouseFilter = MouseFilterEnum.Ignore };
        slotsTitle.AddThemeFontSizeOverride("font_size", 12);
        slotsTitle.AddThemeColorOverride("font_color", MutedColor);
        AddChild(slotsTitle);

        for (int i = 0; i < 4; i++)
        {
            var slot = new SlotView { Position = new Vector2(i % 2 == 0 ? 16 : 166, i < 2 ? 438 : 562) };
            AddChild(slot);
            slot.Setup(i, _loc, _cardText);
            _slotViews[i] = slot;
        }

        // Status/hint line and hand area.
        _statusLabel = new Label { Position = new Vector2(326, 418), Size = new Vector2(772, 36), MouseFilter = MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _statusLabel.AddThemeFontSizeOverride("font_size", 13);
        _statusLabel.AddThemeColorOverride("font_color", MutedColor);
        AddChild(_statusLabel);

        _handArea = new Control { Position = Vector2.Zero, Size = new Vector2(1280, 720), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_handArea);

        // End Turn and Preview Turn on the right.
        _endTurnBtn = MakeButton(_loc.T("ui.end_turn"), new Vector2(160, 56));
        _endTurnBtn.Position = new Vector2(1104, 520);
        _endTurnBtn.AddThemeFontSizeOverride("font_size", 17);
        _endTurnBtn.Pressed += OnEndTurnPressed;
        AddChild(_endTurnBtn);

        _previewBtn = MakeButton(_loc.T("ui.preview_turn"), new Vector2(160, 44));
        _previewBtn.Position = new Vector2(1104, 584);
        _previewBtn.Pressed += OnPreviewPressed;
        AddChild(_previewBtn);

        // Draw and discard counts in the bottom corners.
        _drawBtn = MakeButton("", new Vector2(140, 30));
        _drawBtn.Position = new Vector2(16, 686);
        _drawBtn.AddThemeFontSizeOverride("font_size", 12);
        _drawBtn.Pressed += () => OpenPile(draw: true);
        AddChild(_drawBtn);

        _discardBtn = MakeButton("", new Vector2(160, 30));
        _discardBtn.Position = new Vector2(1104, 686);
        _discardBtn.AddThemeFontSizeOverride("font_size", 12);
        _discardBtn.Pressed += () => OpenPile(draw: false);
        AddChild(_discardBtn);

        // Overlays and tooltips.
        _overlayLayer = new Control { Position = Vector2.Zero, Size = new Vector2(1280, 720), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_overlayLayer);

        BuildPileOverlay();
        BuildPreviewOverlay();
        BuildRewardOverlay();
        BuildResultOverlay();
        BuildStartOverlay();
        BuildTooltip();
    }

    private Button MakeButton(string text, Vector2 minSize)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = minSize,
            Size = minSize,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        button.AddThemeFontSizeOverride("font_size", 15);
        button.AddThemeColorOverride("font_color", TextColor);
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeColorOverride("font_disabled_color", new Color("#5f6b7c"));
        button.AddThemeStyleboxOverride("normal", ButtonStyle(new Color("#26324a"), new Color("#3c4d6b")));
        button.AddThemeStyleboxOverride("hover", ButtonStyle(new Color("#334563"), new Color("#6b85ad")));
        button.AddThemeStyleboxOverride("pressed", ButtonStyle(new Color("#1d2739"), new Color("#6b85ad")));
        button.AddThemeStyleboxOverride("disabled", ButtonStyle(new Color("#1a2130"), new Color("#2a3446")));
        button.AddThemeStyleboxOverride("focus", ButtonStyle(new Color("#26324a"), GoldColor));
        return button;
    }

    private static StyleBoxFlat ButtonStyle(Color bg, Color border)
    {
        return new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusBottomRight = 4,
            ContentMarginLeft = 8,
            ContentMarginRight = 8,
            ContentMarginTop = 4,
            ContentMarginBottom = 4
        };
    }

    private static StyleBoxFlat PanelStyle()
    {
        return new StyleBoxFlat
        {
            BgColor = new Color("#141b29"),
            BorderColor = new Color("#33435e"),
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6,
            ContentMarginLeft = 18,
            ContentMarginRight = 18,
            ContentMarginTop = 14,
            ContentMarginBottom = 14
        };
    }

    private (Control root, VBoxContainer box) CreateOverlay(Vector2 panelPos, Vector2 panelSize)
    {
        var root = new Control { Visible = false, Position = Vector2.Zero, Size = new Vector2(1280, 720), MouseFilter = MouseFilterEnum.Stop };
        var dim = new ColorRect { Color = new Color(0.02f, 0.03f, 0.05f, 0.8f), Position = Vector2.Zero, Size = new Vector2(1280, 720), MouseFilter = MouseFilterEnum.Stop };
        root.AddChild(dim);

        var panel = new PanelContainer { Position = panelPos, Size = panelSize };
        panel.AddThemeStyleboxOverride("panel", PanelStyle());
        root.AddChild(panel);

        var box = new VBoxContainer { Position = Vector2.Zero, Size = panelSize };
        box.AddThemeConstantOverride("separation", 10);
        panel.AddChild(box);

        _overlayLayer.AddChild(root);
        return (root, box);
    }

    private Label MakeLabel(string text, int fontSize, Color color, bool wrap = false, float minWidth = 0, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var label = new Label { Text = text, HorizontalAlignment = align };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        if (wrap)
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (minWidth > 0) label.CustomMinimumSize = new Vector2(minWidth, 0);
        }
        return label;
    }

    private static void ClearChildren(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }

    private void BuildTooltip()
    {
        _tooltip = new PanelContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore, ZIndex = 100, CustomMinimumSize = new Vector2(380, 0) };
        var style = new StyleBoxFlat
        {
            BgColor = new Color("#0c1220"),
            BorderColor = GoldColor,
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 5,
            CornerRadiusTopRight = 5,
            CornerRadiusBottomLeft = 5,
            CornerRadiusBottomRight = 5,
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
            ContentMarginTop = 10,
            ContentMarginBottom = 10
        };
        _tooltip.AddThemeStyleboxOverride("panel", style);
        _tooltipBox = new VBoxContainer();
        _tooltipBox.AddThemeConstantOverride("separation", 4);
        _tooltip.AddChild(_tooltipBox);
        AddChild(_tooltip);
    }

    private void BuildPileOverlay()
    {
        var (root, box) = CreateOverlay(new Vector2(60, 28), new Vector2(1160, 664));
        _pileOverlay = root;

        _pileTitle = MakeLabel("", 20, TextColor);
        box.AddChild(_pileTitle);

        _pileBanner = MakeLabel("", 12, MutedColor, wrap: true, minWidth: 1100);
        box.AddChild(_pileBanner);

        _pileScroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(1120, 460),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        box.AddChild(_pileScroll);

        var center = new CenterContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _pileGrid = new GridContainer { Columns = 9 };
        _pileGrid.AddThemeConstantOverride("h_separation", 12);
        _pileGrid.AddThemeConstantOverride("v_separation", 12);
        center.AddChild(_pileGrid);
        _pileScroll.AddChild(center);

        var returnRow = new CenterContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var returnBtn = MakeButton(_loc.T("ui.return"), new Vector2(180, 38));
        returnBtn.Pressed += () =>
        {
            _pileOverlay.Visible = false;
            HideTooltip();
        };
        returnRow.AddChild(returnBtn);
        box.AddChild(returnRow);
    }

    private void BuildPreviewOverlay()
    {
        var (root, box) = CreateOverlay(new Vector2(210, 40), new Vector2(860, 640));
        _previewOverlay = root;

        box.AddChild(MakeLabel(_loc.T("ui.preview_title"), 22, TextColor));
        box.AddChild(MakeLabel(_loc.T("ui.preview_note"), 12, MutedColor, wrap: true, minWidth: 810));

        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(820, 480),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        _previewList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _previewList.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_previewList);
        box.AddChild(scroll);

        var closeRow = new CenterContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var closeBtn = MakeButton(_loc.T("ui.close"), new Vector2(180, 38));
        closeBtn.Pressed += () =>
        {
            _previewOverlay.Visible = false;
            HideTooltip();
        };
        closeRow.AddChild(closeBtn);
        box.AddChild(closeRow);
    }

    private void BuildRewardOverlay()
    {
        var (root, box) = CreateOverlay(new Vector2(120, 40), new Vector2(1040, 640));
        _rewardOverlay = root;

        box.AddChild(MakeLabel(_loc.T("ui.reward_title"), 24, GoldColor, align: HorizontalAlignment.Center));
        box.AddChild(MakeLabel(_loc.T("ui.reward_hint"), 14, MutedColor, align: HorizontalAlignment.Center));
        var spacer = new Control { CustomMinimumSize = new Vector2(0, 10) };
        box.AddChild(spacer);

        var center = new CenterContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        _rewardRow = new Control { CustomMinimumSize = new Vector2(720, 280) };
        center.AddChild(_rewardRow);
        box.AddChild(center);
    }

    private void BuildResultOverlay()
    {
        var (root, box) = CreateOverlay(new Vector2(340, 190), new Vector2(600, 340));
        _resultOverlay = root;

        _resultTitle = MakeLabel("", 28, GoldColor, align: HorizontalAlignment.Center);
        box.AddChild(_resultTitle);
        var spacer = new Control { CustomMinimumSize = new Vector2(0, 6) };
        box.AddChild(spacer);
        _resultText = MakeLabel("", 15, TextColor, wrap: true, minWidth: 550, align: HorizontalAlignment.Center);
        box.AddChild(_resultText);
        var fill = new Control { SizeFlagsVertical = SizeFlags.ExpandFill };
        box.AddChild(fill);

        var row = new CenterContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var newRun = MakeButton(_loc.T("ui.new_run"), new Vector2(220, 46));
        newRun.AddThemeFontSizeOverride("font_size", 17);
        newRun.Pressed += StartNewRun;
        row.AddChild(newRun);
        box.AddChild(row);
    }

    private void BuildStartOverlay()
    {
        var (root, box) = CreateOverlay(new Vector2(320, 100), new Vector2(640, 520));
        _startOverlay = root;

        box.AddChild(MakeLabel(_loc.T("ui.title"), 40, GoldColor, align: HorizontalAlignment.Center));
        box.AddChild(MakeLabel(_loc.T("ui.subtitle"), 16, MutedColor, align: HorizontalAlignment.Center));
        var spacer = new Control { CustomMinimumSize = new Vector2(0, 8) };
        box.AddChild(spacer);
        box.AddChild(MakeLabel(_loc.T("ui.start_hint"), 14, TextColor, wrap: true, minWidth: 590, align: HorizontalAlignment.Center));
        var fill = new Control { SizeFlagsVertical = SizeFlags.ExpandFill };
        box.AddChild(fill);

        var newRun = MakeButton(_loc.T("ui.new_run"), new Vector2(320, 50));
        newRun.AddThemeFontSizeOverride("font_size", 18);
        newRun.Pressed += StartNewRun;
        box.AddChild(newRun);

        _resumeBtn = MakeButton(_loc.T("ui.resume"), new Vector2(320, 50));
        _resumeBtn.AddThemeFontSizeOverride("font_size", 18);
        _resumeBtn.Pressed += OnResumePressed;
        box.AddChild(_resumeBtn);

        _startError = MakeLabel("", 12, new Color("#f08a8a"), wrap: true, minWidth: 590, align: HorizontalAlignment.Center);
        box.AddChild(_startError);
    }

    // ------------------------------------------------------------------ state flow

    private void ShowStartOverlay()
    {
        HideOverlays();
        _startOverlay.Visible = true;
        RefreshResumeButton();
    }

    private void RefreshResumeButton()
    {
        bool hasSave = System.IO.File.Exists(_savePath);
        _resumeBtn.Disabled = !hasSave;
        _resumeBtn.Text = hasSave ? _loc.T("ui.resume") : _loc.T("ui.resume_empty");
    }

    private void HideOverlays()
    {
        _pileOverlay.Visible = false;
        _previewOverlay.Visible = false;
        _rewardOverlay.Visible = false;
        _resultOverlay.Visible = false;
        _startOverlay.Visible = false;
        HideTooltip();
    }

    private void StartNewRun()
    {
        ulong seed = (ulong)System.DateTime.UtcNow.Ticks ^ ((ulong)(uint)System.Guid.NewGuid().GetHashCode() << 32);
        _state = _engine.NewGame(seed);
        HideOverlays();
        Refresh();
    }

    private void OnResumePressed()
    {
        if (_state != null) return;
        try
        {
            var loaded = SaveSerializer.LoadFromFile(_savePath);
            _engine.StartNextTurnIfNeeded(loaded);
            _state = loaded;
            HideOverlays();
            Refresh();
            _statusLabel.Text = _loc.T("ui.resume_loaded");

            if (_state.Phase == Phases.Won)
            {
                if (!_state.RewardChosen) ShowRewardOverlay();
                else ShowResultOverlay(cleared: true);
            }
            else if (_state.Phase == Phases.Lost)
            {
                ShowResultOverlay(cleared: false);
            }
        }
        catch (System.Exception ex)
        {
            _startError.Text = _loc.T("ui.load_failed", ex.Message);
        }
    }

    private bool TrySave()
    {
        if (_state == null) return false;
        try
        {
            SaveSerializer.SaveToFile(_state, _savePath);
            return true;
        }
        catch (System.Exception ex)
        {
            GD.PushError("Save failed: " + ex.Message);
            return false;
        }
    }

    private void OnEndTurnPressed()
    {
        if (_state == null || _state.Phase != Phases.Player) return;
        var events = new List<GameEvent>();
        _engine.EndTurn(_state, events);

        if (_state.Phase == Phases.RoundComplete)
        {
            int completedTurn = _state.Turn;
            // Save after the full round (with random state), then draw for the next turn.
            TrySave();
            _engine.StartNextTurn(_state);
            Refresh();
            _statusLabel.Text = _loc.T("ui.round_resolved", completedTurn.ToString());
            return;
        }

        TrySave();
        Refresh();
        if (_state.Phase == Phases.Won)
        {
            ShowRewardOverlay();
        }
        else if (_state.Phase == Phases.Lost)
        {
            ShowResultOverlay(cleared: false);
        }
    }

    private void OnPreviewPressed()
    {
        if (_state == null || _state.Phase != Phases.Player) return;
        HideTooltip();
        var events = _engine.PreviewTurn(_state);
        ClearChildren(_previewList);
        if (events.Count == 0)
        {
            _previewList.AddChild(MakeLabel(_loc.T("ui.preview_empty"), 14, MutedColor, wrap: true, minWidth: 780));
        }
        else
        {
            foreach (var ev in events)
            {
                Color color = EventColor(ev.Key);
                var label = MakeLabel(_loc.T(ev.Key, ev.Args.Cast<object?>().ToArray()), 13, color, wrap: true, minWidth: 780);
                _previewList.AddChild(label);
            }
        }
        _previewOverlay.Visible = true;
    }

    private static Color EventColor(string key)
    {
        if (key.Contains("damage") || key.Contains("shock") || key.Contains("death") || key.Contains("player_down") || key.Contains("lost"))
            return new Color("#f0a09a");
        if (key.Contains("heal") || key.Contains("win") || key.Contains("corpse_xp"))
            return new Color("#8fe0ac");
        if (key.StartsWith("event.act") || key.StartsWith("event.place") || key.Contains("enemy"))
            return new Color("#f0b27a");
        if (key.Contains("play_card") || key.Contains("fire_bonus") || key.Contains("retrigger") || key.Contains("enhance"))
            return new Color("#e6edf5");
        return new Color("#b9c7da");
    }

    private void OnHandCardInput(CardView card, int handIndex, InputEvent ev)
    {
        if (ev is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed)
        {
            if (_state == null || _state.Phase != Phases.Player) return;
            StartDrag(card, handIndex);
            AcceptEvent();
        }
    }

    private void StartDrag(CardView card, int handIndex)
    {
        _dragging = true;
        _dragHandIndex = handIndex;
        _dragSource = card;
        card.Modulate = new Color(1, 1, 1, 0.35f);
        HideTooltip();

        _dragGhost = new CardView { MouseFilter = MouseFilterEnum.Ignore, Modulate = new Color(1, 1, 1, 0.95f) };
        _overlayLayer.AddChild(_dragGhost);
        _dragGhost.Setup(card.Def, _cardText, compact: false);
        _dragGhost.Size = CardView.FullSize;
        UpdateDragVisual();
    }

    private void UpdateDragVisual()
    {
        if (_dragGhost == null) return;
        _dragGhost.Position = _mousePos - new Vector2(54, 34);
        var hovered = SlotAt(_mousePos);
        foreach (var slot in _slotViews)
            if (slot != null) slot.DropHighlight = hovered == slot;
    }

    private SlotView? SlotAt(Vector2 point)
    {
        foreach (var slot in _slotViews)
        {
            if (slot == null) continue;
            var rect = new Rect2(slot.GlobalPosition, slot.Size);
            if (rect.HasPoint(point)) return slot;
        }
        return null;
    }

    private void FinishDrag()
    {
        var slot = SlotAt(_mousePos);
        if (slot != null && _state != null && _dragHandIndex >= 0)
        {
            _engine.PlaceCardFromHand(_state, _dragHandIndex, slot.SlotIndex);
        }
        EndDrag();
        Refresh();
    }

    private void EndDrag()
    {
        if (_dragGhost != null)
        {
            _overlayLayer.RemoveChild(_dragGhost);
            _dragGhost.QueueFree();
            _dragGhost = null;
        }
        if (_dragSource != null)
        {
            _dragSource.Modulate = Colors.White;
            _dragSource = null;
        }
        foreach (var slot in _slotViews)
            if (slot != null) slot.DropHighlight = false;
        _dragging = false;
        _dragHandIndex = -1;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            _mousePos = motion.Position;
            if (_dragging) UpdateDragVisual();
            return;
        }
        if (@event is InputEventMouseButton mb)
        {
            _mousePos = mb.Position;
            if (_dragging && mb.ButtonIndex == MouseButton.Left && !mb.Pressed)
            {
                FinishDrag();
                AcceptEvent();
            }
        }
    }

    // ------------------------------------------------------------------ overlays

    private void ShowRewardOverlay()
    {
        if (_state == null) return;
        HideTooltipsOnly();
        _pileOverlay.Visible = false;
        _previewOverlay.Visible = false;
        _resultOverlay.Visible = false;
        _startOverlay.Visible = false;
        ClearChildren(_rewardRow);

        int count = _state.RewardChoices.Count;
        for (int i = 0; i < count; i++)
        {
            var def = _data.Card(_state.RewardChoices[i]);
            var card = new CardView();
            _rewardRow.AddChild(card);
            card.Setup(def, _cardText, compact: false);
            card.Position = new Vector2(30 + i * 205, 12);
            card.Scale = new Vector2(1.5f, 1.5f);
            card.Hovered += ShowCardTooltip;
            card.Unhovered += _ => HideTooltip();
            int index = i;
            card.Clicked += _ => OnRewardChosen(index);
        }
        _rewardOverlay.Visible = true;
    }

    private void OnRewardChosen(int index)
    {
        if (_state == null) return;
        if (_engine.ChooseReward(_state, index))
        {
            TrySave();
            HideOverlays();
            Refresh();
            ShowResultOverlay(cleared: true);
        }
    }

    private void ShowResultOverlay(bool cleared)
    {
        HideOverlays();
        _resultTitle.Text = _loc.T(cleared ? "ui.cleared_title" : "ui.lost_title");
        _resultTitle.AddThemeColorOverride("font_color", cleared ? GoldColor : new Color("#f08a8a"));
        if (cleared)
        {
            if (_state?.RewardChosenId != null)
                _resultText.Text = _loc.T("ui.cleared_text", _cardText.Name(_data.Card(_state.RewardChosenId)));
            else
                _resultText.Text = _loc.T("ui.cleared_text_none");
        }
        else
        {
            _resultText.Text = _loc.T("ui.lost_text");
        }
        _resultOverlay.Visible = true;
    }

    private void OpenPile(bool draw)
    {
        if (_state == null) return;
        var player = _engine.Player(_state);
        if (player == null) return;
        HideTooltipsOnly();
        var cards = (draw ? player.DrawPile : player.Discard).AsEnumerable().Reverse().ToList();
        _pileTitle.Text = _loc.T(draw ? "ui.draw_overlay_title" : "ui.discard_overlay_title", cards.Count.ToString());
        _pileBanner.Text = _loc.T(draw ? "ui.draw_overlay_banner" : "ui.discard_overlay_banner");
        ClearChildren(_pileGrid);
        foreach (var instance in cards)
        {
            var card = new CardView();
            _pileGrid.AddChild(card);
            card.Setup(_data.Card(instance), _cardText, compact: false);
            card.Hovered += ShowCardTooltip;
            card.Unhovered += _ => HideTooltip();
        }
        _previewOverlay.Visible = false;
        _rewardOverlay.Visible = false;
        _resultOverlay.Visible = false;
        _startOverlay.Visible = false;
        _pileOverlay.Visible = true;
        _pileScroll.ScrollVertical = 0;
    }

    private void ShowCardTooltip(CardView view)
    {
        if (_dragging || view.Def == null) return;
        ShowTooltip(view.Def);
    }

    private void ShowTooltip(CardDef def)
    {
        ClearChildren(_tooltipBox);
        _tooltipBox.AddChild(MakeLabel(_cardText.Name(def), 17, TextColor));
        _tooltipBox.AddChild(MakeLabel(_loc.T("ui.tooltip_rarity", _cardText.Rarity(def)), 12, IconLibrary.RarityColor(def.Rarity)));
        _tooltipBox.AddChild(MakeLabel($"{_loc.T("ui.tooltip_target")}: {_cardText.TargetLine(def)}", 13, new Color("#cfd8e3"), wrap: true, minWidth: 356));

        _tooltipBox.AddChild(MakeLabel(_loc.T("ui.tooltip_steps"), 12, GoldColor));
        int number = 1;
        foreach (var step in def.Steps)
        {
            _tooltipBox.AddChild(MakeLabel($"{number}. {_cardText.StepText(step)}", 13, new Color("#dbe3ed"), wrap: true, minWidth: 356));
            number++;
        }

        var glossary = _cardText.GlossaryLines(def);
        if (glossary.Count > 0)
        {
            _tooltipBox.AddChild(MakeLabel(_loc.T("ui.tooltip_words"), 12, GoldColor));
            foreach (var line in glossary)
                _tooltipBox.AddChild(MakeLabel(line, 12, MutedColor, wrap: true, minWidth: 356));
        }
        var rulesSpacer = new Control { CustomMinimumSize = new Vector2(0, 2) };
        _tooltipBox.AddChild(rulesSpacer);
        _tooltipBox.AddChild(MakeLabel(_loc.T("ui.tooltip_rules_words"), 11, new Color("#8493a8"), wrap: true, minWidth: 356));

        _tooltip.Visible = true;
        _tooltip.ResetSize();
        Vector2 size = _tooltip.GetCombinedMinimumSize();
        _tooltip.Size = size;
        Vector2 mouse = GetGlobalMousePosition();
        float x = mouse.X + 18;
        float y = mouse.Y + 18;
        if (x + size.X > 1272) x = mouse.X - size.X - 14;
        if (y + size.Y > 712) y = 712 - size.Y;
        x = Mathf.Max(4, x);
        y = Mathf.Max(4, y);
        _tooltip.Position = new Vector2(x, y);
    }

    private void HideTooltip()
    {
        _tooltip.Visible = false;
    }

    private void HideTooltipsOnly()
    {
        HideTooltip();
    }

    // ------------------------------------------------------------------ refresh

    private void Refresh()
    {
        HideTooltip();
        if (_state == null) return;
        var player = _engine.Player(_state);
        if (player == null) return;

        _hudLabel.Text = $"{_loc.T("ui.turn", _state.Turn.ToString())}     {_loc.T("ui.hp", player.Hp, player.MaxHp)}     {_loc.T("ui.xp", player.Xp)}";
        _drawBtn.Text = _loc.T("ui.draw_pile", player.DrawPile.Count.ToString());
        _discardBtn.Text = _loc.T("ui.discard_pile", player.Discard.Count.ToString());

        bool playerPhase = _state.Phase == Phases.Player;
        _endTurnBtn.Disabled = !playerPhase;
        _previewBtn.Disabled = !playerPhase;

        _statusLabel.Text = _state.Phase switch
        {
            Phases.Player => _loc.T("ui.drag_hint"),
            Phases.Won => _loc.T("ui.status_phase_won"),
            Phases.Lost => _loc.T("ui.status_phase_lost"),
            _ => ""
        };

        // Slots.
        for (int i = 0; i < 4 && i < player.Slots.Count; i++)
        {
            var slot = player.Slots[i];
            CardDef? def = slot.Card != null ? _data.Card(slot.Card) : null;
            _slotViews[i].SetData(def, slot.Enhancement, slot.Charges, ShowCardTooltip, _ => HideTooltip());
        }

        // Hand at lower right; cards overlap when there are many.
        ClearChildren(_handArea);
        int n = player.Hand.Count;
        const float handLeft = 326f;
        const float handRight = 1092f;
        float cardWidth = CardView.FullSize.X;
        float spacing = n > 1 ? Mathf.Min(110f, (handRight - handLeft - cardWidth) / (n - 1)) : 0f;
        for (int i = 0; i < n; i++)
        {
            var card = new CardView();
            _handArea.AddChild(card);
            card.Setup(_data.Card(player.Hand[i]), _cardText, compact: false);
            card.Position = new Vector2(handLeft + i * spacing, 536);
            card.Size = CardView.FullSize;
            card.Hovered += ShowCardTooltip;
            card.Unhovered += _ => HideTooltip();
            int index = i;
            card.GuiInput += ev => OnHandCardInput(card, index, ev);
        }

        _room.Sync(_state, _data, _loc);
    }
}
