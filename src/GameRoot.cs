using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

public partial class GameRoot : Control
{
    private static readonly Color TextColor = new("#e6edf5");
    private static readonly Color MutedColor = new("#9aa7b8");
    private static readonly Color GoldColor = new("#e0b341");

    private const float HandLeft = 326f;
    private const float HandRight = 1092f;
    private const float HandY = 536f;

    private sealed record AnimFrame(GameEvent Event, GameState After);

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

    private Control _fxLayer = null!;
    private Control _overlayLayer = null!;
    private TooltipPanel _tooltip = null!;
    private VBoxContainer _tooltipBox = null!;
    private TooltipPanel _tooltipExtra = null!;
    private VBoxContainer _tooltipExtraBox = null!;
    private Font _tooltipTitleFont = null!;
    private Font _tooltipBodyFont = null!;
    private Font _tooltipBoldFont = null!;

    private Control _pileOverlay = null!;
    private Label _pileTitle = null!;
    private Label _pileBanner = null!;
    private GridContainer _pileGrid = null!;
    private ScrollContainer _pileScroll = null!;

    private Control _rewardOverlay = null!;
    private Control _rewardRow = null!;

    private Control _resultOverlay = null!;
    private Label _resultTitle = null!;
    private Label _resultText = null!;

    private Control _startOverlay = null!;
    private Button _resumeBtn = null!;
    private Label _startError = null!;

    // Hand views, keyed by card uid, so cards persist across frames and can animate.
    private readonly Dictionary<int, CardView> _handViews = new();
    private readonly Dictionary<int, Tween> _handTweens = new();

    // Input lock and animation state.
    private bool _inputLocked;
    private Tween? _drawBumpTween;
    private Tween? _discardBumpTween;
    private CardView? _liftCard;
    private int _liftSlot = -1;
    private Vector2 _liftHome;
    private Tween? _liftTween;

    // Dragging state.
    private bool _dragging;
    private int _dragUid = -1;
    private int _dragHandIndex = -1;
    private CardView? _dragGhost;
    private CardView? _dragSource;
    private Vector2 _mousePos = new(640, 360);
    private Vector2 _lastDragMouse;
    private float _dragVelocityX;
    private float _dragTilt;
    private int _dragInsert;
    private bool _dragOverHand;
    private int _dragFromSlot = -1;
    private float _dragScale = 1f;
    private SlotView? _hoverSlot;

    // Input guards and watchdog state.
    private string _lockReason = "";
    private double _lockActivityAt;
    private double _dragStartedAt;
    private double _dragButtonUpSince = -1;
    private double _lastBlockedDragLogAt = -10;
    private int _guardTurn = -1;
    private string _guardPhase = "";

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
        var svc = new SubViewportContainer { Position = new Vector2(0, 0), Size = new Vector2(LevelCamera.RoomWidth, LevelCamera.RoomHeight), Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(svc);
        _viewport = new SubViewport
        {
            Size = new Vector2I((int)LevelCamera.RoomWidth, LevelCamera.RoomHeight),
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            HandleInputLocally = false,
            TransparentBg = false
        };
        svc.AddChild(_viewport);
        _room = new RoomView { Name = "Room3D" };
        _viewport.AddChild(_room);

        // Divider and bottom 2D UI panel.
        AddChild(new ColorRect { Color = new Color("#2c3a52"), Position = new Vector2(0, LevelCamera.RoomHeight), Size = new Vector2(1280, 2), MouseFilter = MouseFilterEnum.Ignore });
        AddChild(new ColorRect { Color = new Color("#121926"), Position = new Vector2(0, LevelCamera.RoomHeight + 2), Size = new Vector2(1280, 720 - LevelCamera.RoomHeight - 2), MouseFilter = MouseFilterEnum.Ignore });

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
            var slot = new SlotView { Position = new Vector2(i % 2 == 0 ? 10 : 162, i < 2 ? 432 : 560) };
            AddChild(slot);
            slot.Setup(i, _loc, _cardText);
            slot.CardPressed += OnSlotCardPressed;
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

        // Effects layer (drag ghost, flying cards, lifted slot cards), below overlays and tooltip.
        _fxLayer = new Control { Name = "Fx", Position = Vector2.Zero, Size = new Vector2(1280, 720), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_fxLayer);

        // Overlays and tooltips.
        _overlayLayer = new Control { Position = Vector2.Zero, Size = new Vector2(1280, 720), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_overlayLayer);

        BuildPileOverlay();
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
        _tooltipBodyFont = ThemeDB.FallbackFont;
        _tooltipBoldFont = TooltipStyle.CreateBoldFont(_tooltipBodyFont);
        _tooltipTitleFont = TooltipStyle.CreateTitleFont();

        _tooltip = new TooltipPanel { Visible = false, MouseFilter = MouseFilterEnum.Ignore, ZIndex = 100 };
        var margins = new StyleBoxEmpty
        {
            ContentMarginLeft = TooltipStyle.PanelMarginX,
            ContentMarginRight = TooltipStyle.PanelMarginX,
            ContentMarginTop = TooltipStyle.PanelMarginTop,
            ContentMarginBottom = TooltipStyle.PanelMarginBottom
        };
        _tooltip.AddThemeStyleboxOverride("panel", margins);
        _tooltipBox = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _tooltipBox.AddThemeConstantOverride("separation", 6);
        _tooltip.AddChild(_tooltipBox);
        AddChild(_tooltip);

        // Extra small tooltip beside the main one, used by sigil cards.
        _tooltipExtra = new TooltipPanel { Visible = false, MouseFilter = MouseFilterEnum.Ignore, ZIndex = 100 };
        var extraMargins = new StyleBoxEmpty
        {
            ContentMarginLeft = TooltipStyle.PanelMarginX,
            ContentMarginRight = TooltipStyle.PanelMarginX,
            ContentMarginTop = TooltipStyle.PanelMarginTop,
            ContentMarginBottom = TooltipStyle.PanelMarginTop
        };
        _tooltipExtra.AddThemeStyleboxOverride("panel", extraMargins);
        _tooltipExtraBox = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _tooltipExtraBox.AddThemeConstantOverride("separation", 0);
        _tooltipExtra.AddChild(_tooltipExtraBox);
        AddChild(_tooltipExtra);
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
        _rewardOverlay.Visible = false;
        _resultOverlay.Visible = false;
        _startOverlay.Visible = false;
        HideTooltip();
    }

    private bool TryLoadLevel(string levelPath, out LoadedLevel? level)
    {
        level = LevelCatalog.Load(levelPath, _data, out string error);
        if (level != null) return true;
        _startError.Text = _loc.T("ui.level_failed", error);
        return false;
    }

    private void ShowLevelLoadFailure()
    {
        _state = null;
        _engine.SetLayout(null);
        LockInput(false);
        ShowStartOverlay();
    }

    private async void StartNewRun()
    {
        if (_inputLocked) return;
        if (!TryLoadLevel(LevelCatalog.TestLevelPath, out var level) || level == null)
        {
            ShowLevelLoadFailure();
            return;
        }
        _startError.Text = "";
        ulong seed = (ulong)System.DateTime.UtcNow.Ticks ^ ((ulong)(uint)System.Guid.NewGuid().GetHashCode() << 32);
        var state = _engine.NewLevelGame(level.Layout, seed);
        _room.SetLevel(level.Layout, level.Scenes);
        HideOverlays();
        ClearLiftImmediate();
        _state = state;
        LockInput(true, "deal");
        try
        {
            // Deal the opening hand from the draw pile, then show the real state.
            var display = SaveSerializer.Clone(state);
            var player = _engine.Player(display)!;
            var hand = player.Hand.Select(CopyCard).ToList();
            player.Hand.Clear();
            int n = hand.Count;
            for (int i = 0; i < n; i++)
                player.DrawPile.Add(new CardInstance { Uid = -1000 - i, DefId = hand[i].DefId });
            SyncBoard(display, animate: false);
            await PlayDealAnimationAsync(display, hand, 0, n);
        }
        catch (System.Exception ex)
        {
            GD.PushError("Deal animation failed: " + ex);
        }
        finally
        {
            LockInput(false);
            Refresh();
        }
    }

    private void OnResumePressed()
    {
        if (_state != null) return;
        try
        {
            var loaded = SaveSerializer.LoadFromFile(_savePath);
            if (string.IsNullOrWhiteSpace(loaded.LevelId))
                throw new InvalidDataException("The save file has no level id.");
            if (!TryLoadLevel(LevelCatalog.PathForLevel(loaded.LevelId), out var level) || level == null)
                return;
            _engine.SetLayout(level.Layout);
            _room.SetLevel(level.Layout, level.Scenes);
            _engine.StartNextTurnIfNeeded(loaded);
            _state = loaded;
            LockInput(false);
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

    private void LockInput(bool locked, string reason = "")
    {
        _inputLocked = locked;
        if (locked)
        {
            _lockReason = reason;
            _lockActivityAt = Now;
            HideTooltip();
        }
        else
        {
            _lockReason = "";
            _lockActivityAt = 0;
        }
        SetCardHoverEnabled(!locked);
        if (_endTurnBtn == null) return;
        if (_state == null)
        {
            _endTurnBtn.Disabled = locked;
            _previewBtn.Disabled = locked;
            _drawBtn.Disabled = locked;
            _discardBtn.Disabled = locked;
            return;
        }
        UpdateButtons(_state);
    }

    private void UpdateButtons(GameState state)
    {
        bool playerPhase = state.Phase == Phases.Player;
        _endTurnBtn.Disabled = _inputLocked || !playerPhase;
        _previewBtn.Disabled = _inputLocked || !playerPhase;
        _drawBtn.Disabled = _inputLocked;
        _discardBtn.Disabled = _inputLocked;
    }

    private async void OnEndTurnPressed()
    {
        if (_state == null || _state.Phase != Phases.Player || _inputLocked || _dragging) return;
        HideTooltip();
        LockInput(true, "end_turn");
        bool completed = false;
        bool roundComplete = false;
        int completedTurn = 0;
        bool showReward = false;
        bool showLost = false;
        try
        {
            var start = SaveSerializer.Clone(_state);
            List<AnimFrame> turnFrames = Record(() => _engine.EndTurn(_state));

            roundComplete = _state.Phase == Phases.RoundComplete;
            completedTurn = _state.Turn;
            List<AnimFrame> drawFrames = new();
            if (roundComplete)
            {
                // Save after the full round (with random state), then draw for the next turn.
                TrySave();
                drawFrames = Record(() => _engine.StartNextTurn(_state, new List<GameEvent>()));
            }
            else
            {
                TrySave();
            }

            await PlayTimelineAsync(start, turnFrames, preview: false);
            if (drawFrames.Count > 0)
                await PlayDrawFramesAsync(drawFrames, preview: false);

            if (!roundComplete && _state.Phase == Phases.Won) showReward = true;
            else if (!roundComplete && _state.Phase == Phases.Lost) showLost = true;
            completed = true;
        }
        catch (System.Exception ex)
        {
            GD.PushError("Turn animation failed: " + ex);
        }
        finally
        {
            _engine.EventObserver = null;
            ClearLiftImmediate();
            LockInput(false);
            Refresh();
        }
        if (!completed) return;
        if (roundComplete)
        {
            _statusLabel.Text = _loc.T("ui.round_resolved", completedTurn.ToString());
        }
        else if (showReward)
        {
            ShowRewardOverlay();
        }
        else if (showLost)
        {
            ShowResultOverlay(cleared: false);
        }
    }

    private async void OnPreviewPressed()
    {
        if (_state == null || _state.Phase != Phases.Player || _inputLocked || _dragging) return;
        HideTooltip();
        LockInput(true, "preview");
        bool completed = false;
        try
        {
            var start = SaveSerializer.Clone(_state);
            // PreviewTurn runs End Turn and the next draw on a deep copy. The real state is not changed.
            List<AnimFrame> allFrames = Record(() => _engine.PreviewTurn(_state));
            int drawStart = allFrames.FindIndex(f => f.Event.Key == "event.turn_start");
            List<AnimFrame> turnFrames = drawStart >= 0 ? allFrames.GetRange(0, drawStart) : allFrames;
            List<AnimFrame> drawFrames = drawStart >= 0 ? allFrames.GetRange(drawStart, allFrames.Count - drawStart) : new();
            await PlayTimelineAsync(start, turnFrames, preview: true);
            if (drawFrames.Count > 0)
                await PlayDrawFramesAsync(drawFrames, preview: true);
            completed = true;
        }
        catch (System.Exception ex)
        {
            GD.PushError("Preview animation failed: " + ex);
        }
        finally
        {
            _engine.EventObserver = null;
            ClearLiftImmediate();
            LockInput(false);
            Refresh();
        }
        if (completed) _statusLabel.Text = _loc.T("ui.preview_done");
    }

    private List<AnimFrame> Record(Action action)
    {
        var frames = new List<AnimFrame>();
        _engine.EventObserver = (ev, st) =>
        {
            frames.Add(new AnimFrame(ev, SaveSerializer.Clone(st)));
        };
        try
        {
            action();
        }
        finally
        {
            _engine.EventObserver = null;
        }
        return frames;
    }

    // ------------------------------------------------------------------ turn animation timeline

    private async Task PlayTimelineAsync(GameState start, List<AnimFrame> frames, bool preview)
    {
        var before = SaveSerializer.Clone(start);
        int enemyIdx = frames.FindIndex(f => f.Event.Key == "event.enemy_phase");
        int playerEnd = enemyIdx >= 0 ? enemyIdx : frames.Count;

        // Player side: events are already in slot order (left to right), each awaited to completion.
        for (int i = 0; i < playerEnd; i++)
        {
            await PlaySequentialFrameAsync(before, frames[i], preview);
            before = frames[i].After;
        }

        if (enemyIdx < 0)
        {
            await CloseLiftAsync();
            return;
        }

        await CloseLiftAsync();
        var phaseFrame = frames[enemyIdx];
        SetEventStatus(phaseFrame.Event, preview);
        SyncBoard(phaseFrame.After, animate: true);
        await WaitSeconds(Anim.PhaseBeat);

        var enemyFrames = frames.Skip(enemyIdx + 1).ToList();
        var trailing = new List<AnimFrame>();
        while (enemyFrames.Count > 0)
        {
            string key = enemyFrames[^1].Event.Key;
            if (key != "event.win" && key != "event.lost") break;
            trailing.Insert(0, enemyFrames[^1]);
            enemyFrames.RemoveAt(enemyFrames.Count - 1);
        }

        var enemyPhaseStart = phaseFrame.After;

        // Split enemy events into one block per enemy, starting at event.act.
        var blocks = new List<List<AnimFrame>>();
        List<AnimFrame>? current = null;
        foreach (var frame in enemyFrames)
        {
            if (frame.Event.Key == "event.act")
            {
                current = new List<AnimFrame>();
                blocks.Add(current);
            }
            if (current == null)
            {
                await PlaySequentialFrameAsync(before, frame, preview);
                before = frame.After;
                continue;
            }
            current.Add(frame);
        }

        if (blocks.Count > 0)
        {
            // All enemies animate at the same time to keep the enemy phase short.
            var display = SaveSerializer.Clone(enemyPhaseStart);
            var tasks = new List<Task>();
            foreach (var block in blocks)
                tasks.Add(PlayEnemyTrackAsync(display, enemyPhaseStart, block, preview));
            await Task.WhenAll(tasks);
        }

        if (enemyFrames.Count > 0)
            before = enemyFrames[^1].After;

        foreach (var frame in trailing)
        {
            await PlaySequentialFrameAsync(before, frame, preview);
            before = frame.After;
        }
        await CloseLiftAsync();
    }

    private void SetEventStatus(GameEvent ev, bool preview)
    {
        string text = _loc.T(ev.Key, ev.Args.Cast<object?>().ToArray());
        if (preview) text = _loc.T("ui.preview_prefix") + " " + text;
        _statusLabel.Text = text;
    }

    private async Task PlaySequentialFrameAsync(GameState before, AnimFrame frame, bool preview)
    {
        var ev = frame.Event;
        var after = frame.After;
        SetEventStatus(ev, preview);

        switch (ev.Key)
        {
            case "event.play_card":
            {
                await CloseLiftAsync();
                var actor = FindActorByName(before, _loc, Arg(ev, 0));
                if (actor != null && actor.Kind == ActorKinds.Player && actor.Slots.Count > 0)
                {
                    int slotIdx = ParseSlotNumber(ev, 2);
                    if (slotIdx >= 0 && slotIdx < _slotViews.Length)
                    {
                        StartSlotLift(slotIdx);
                        Color pulse = GoldColor;
                        if (slotIdx < actor.Slots.Count && actor.Slots[slotIdx].Enhancement != null && actor.Slots[slotIdx].Charges > 0)
                            pulse = SlotView.EnhancementColor(actor.Slots[slotIdx].Enhancement!.Value);
                        _slotViews[slotIdx].Pulse(pulse, Anim.SlotPulse);
                    }
                    await WaitSeconds(Anim.SlotLiftOut);
                }
                else
                {
                    await WaitSeconds(Anim.EventBeat);
                }
                break;
            }
            case "event.shock":
            {
                PulseSlotFromEvent(before, ev, 3, EnhancementType.Shock);
                await WaitSeconds(Anim.EventBeat);
                break;
            }
            case "event.fire_bonus":
            {
                PulseSlotFromEvent(before, ev, 3, EnhancementType.Fire);
                await WaitSeconds(Anim.EventBeat);
                break;
            }
            case "event.retrigger":
            {
                PulseSlotFromEvent(before, ev, 3, EnhancementType.Retrigger);
                await WaitSeconds(Anim.EventBeat + 0.06);
                break;
            }
            case "event.damage":
            {
                await PlayAttackAsync(before, ev);
                break;
            }
            case "event.heal":
            {
                var actor = FindEventActor(before, _loc, Arg(ev, 2), Arg(ev, 0));
                if (actor != null)
                    await _room.FlashActorAsync(actor.Id, new Color("#7dffa8"), Anim.HealFlash);
                else
                    await WaitSeconds(Anim.HealFlash);
                break;
            }
            case "event.move":
            {
                var mover = FindEventActor(before, _loc, Arg(ev, 3), Arg(ev, 0));
                if (mover != null && int.TryParse(Arg(ev, 1), out int mx) && int.TryParse(Arg(ev, 2), out int my))
                    await _room.MoveActorAsync(mover.Id, mx, my, Anim.MovePerTile);
                else
                    await WaitSeconds(Anim.MovePerTile);
                break;
            }
            case "event.enhance":
            {
                var actor = FindActorByName(before, _loc, Arg(ev, 0));
                if (actor != null && actor.Kind == ActorKinds.Player)
                {
                    EnhancementType? type = ParseEnhancementName(Arg(ev, 2));
                    Color color = type != null ? SlotView.EnhancementColor(type.Value) : GoldColor;
                    PulseSlotFromEvent(before, ev, 1, null, color, 0.04f);
                }
                await WaitSeconds(Anim.EventBeat + 0.1);
                break;
            }
            case "event.discard_hand":
            {
                var actor = FindActorByName(before, _loc, Arg(ev, 0));
                if (actor != null && actor.Kind == ActorKinds.Player)
                {
                    await PlayHandToDiscardAsync(before, after);
                }
                else
                {
                    SyncBoard(after, animate: true);
                    await WaitSeconds(Anim.EventBeat * 0.5);
                }
                return;
            }
            case "event.discard_card":
            {
                var actor = FindActorByName(before, _loc, Arg(ev, 0));
                if (actor != null && actor.Kind == ActorKinds.Player)
                {
                    await PlayHandToDiscardAsync(before, after);
                }
                else
                {
                    SyncBoard(after, animate: true);
                    await WaitSeconds(Anim.EventBeat * 0.5);
                }
                return;
            }
            case "event.death":
            {
                SyncBoard(after, animate: true);
                await WaitSeconds(Anim.DeathAnim);
                return;
            }
            case "event.corpse_xp":
            case "event.corpse_destroyed":
            {
                await WaitSeconds(Anim.DeathAnim * 0.7);
                break;
            }
            case "event.player_down":
            case "event.win":
            case "event.lost":
            {
                await WaitSeconds(Anim.PhaseBeat);
                break;
            }
            case "event.act":
            case "event.place":
            case "event.pending_draw":
            {
                await WaitSeconds(Anim.EventBeat * 0.6);
                break;
            }
            case "event.turn_start":
            case "event.draw":
            case "event.reshuffle":
                return;
            default:
            {
                await WaitSeconds(Anim.EventBeat);
                break;
            }
        }
        SyncBoard(after, animate: true);
    }

    private async Task PlayAttackAsync(GameState state, GameEvent ev)
    {
        var source = FindEventActor(state, _loc, Arg(ev, 3), Arg(ev, 0));
        ResolveDamageVictim(state, ev, out var victimActor, out var victimCorpse);
        Task lunge = Task.CompletedTask;
        Task flash = Task.CompletedTask;

        if (source != null)
        {
            if (victimActor != null)
            {
                var target = _room.CellPosition(victimActor.X, victimActor.Y);
                lunge = _room.LungeActorAsync(source.Id, target, Anim.AttackLungeOut, Anim.AttackLungeBack);
                flash = _room.FlashActorAsync(victimActor.Id, new Color("#ff6a5a"), Anim.AttackHitFlash);
            }
            else if (victimCorpse != null)
            {
                var target = _room.CellPosition(victimCorpse.X, victimCorpse.Y);
                lunge = _room.LungeActorAsync(source.Id, target, Anim.AttackLungeOut, Anim.AttackLungeBack);
                flash = _room.FlashCorpseAsync(victimCorpse.Id, new Color("#ff6a5a"), Anim.AttackHitFlash);
            }
        }

        await Task.WhenAll(lunge, flash);
        double used = Math.Max(Anim.AttackLungeOut + Anim.AttackLungeBack, Anim.AttackHitFlash);
        if (Anim.AttackTime > used) await WaitSeconds(Anim.AttackTime - used);
    }

    /// <summary>Plays one enemy's events. All enemy tracks run at the same time on a shared display state.</summary>
    private async Task PlayEnemyTrackAsync(GameState display, GameState enemyPhaseStart, List<AnimFrame> track, bool preview)
    {
        string enemyId = "";
        foreach (var frame in track)
        {
            var ev = frame.Event;
            var after = frame.After;
            SetEventStatus(ev, preview);

            if (ev.Key == "event.act")
            {
                enemyId = EnemyIdForAct(ev, enemyPhaseStart, _loc);
                SyncBoard(display, animate: true);
                await WaitSeconds(Anim.EventBeat * 0.5);
                continue;
            }

            var snapActor = after.Actors.FirstOrDefault(a => a.Id == enemyId);
            var dispActor = display.Actors.FirstOrDefault(a => a.Id == enemyId);
            var dispPlayer = _engine.Player(display);

            switch (ev.Key)
            {
                case "event.move":
                {
                    var mover = FindEventActor(display, _loc, Arg(ev, 3), Arg(ev, 0));
                    if (mover != null && int.TryParse(Arg(ev, 1), out int mx) && int.TryParse(Arg(ev, 2), out int my))
                        await _room.MoveActorAsync(mover.Id, mx, my, Anim.MovePerTile);
                    else
                        await WaitSeconds(Anim.MovePerTile);
                    CopyActor(snapActor, dispActor);
                    SyncBoard(display, animate: true);
                    break;
                }
                case "event.damage":
                {
                    ResolveDamageVictim(display, ev, out var victimActor, out var victimCorpse);
                    if (dispActor != null)
                    {
                        Task lunge = Task.CompletedTask;
                        Task flash = Task.CompletedTask;
                        if (victimActor != null)
                        {
                            lunge = _room.LungeActorAsync(dispActor.Id, _room.CellPosition(victimActor.X, victimActor.Y), Anim.AttackLungeOut, Anim.AttackLungeBack);
                            flash = _room.FlashActorAsync(victimActor.Id, new Color("#ff6a5a"), Anim.AttackHitFlash);
                        }
                        else if (victimCorpse != null)
                        {
                            lunge = _room.LungeActorAsync(dispActor.Id, _room.CellPosition(victimCorpse.X, victimCorpse.Y), Anim.AttackLungeOut, Anim.AttackLungeBack);
                            flash = _room.FlashCorpseAsync(victimCorpse.Id, new Color("#ff6a5a"), Anim.AttackHitFlash);
                        }
                        await Task.WhenAll(lunge, flash);
                        double used = Math.Max(Anim.AttackLungeOut + Anim.AttackLungeBack, Anim.AttackHitFlash);
                        if (Anim.AttackTime > used) await WaitSeconds(Anim.AttackTime - used);
                    }
                    if (int.TryParse(Arg(ev, 1), out int amount))
                    {
                        if (victimActor != null)
                            victimActor.Hp = Math.Max(0, victimActor.Hp - amount);
                        else if (victimCorpse != null)
                            victimCorpse.Hp = Math.Max(0, victimCorpse.Hp - amount);
                    }
                    SyncBoard(display, animate: true);
                    break;
                }
                case "event.player_down":
                {
                    if (dispPlayer != null) dispPlayer.Alive = false;
                    SyncBoard(display, animate: true);
                    await WaitSeconds(Anim.EventBeat);
                    break;
                }
                case "event.heal":
                {
                    var healed = string.IsNullOrEmpty(Arg(ev, 2)) ? dispActor : FindActorById(display, Arg(ev, 2));
                    CopyActor(snapActor, dispActor);
                    if (healed != null)
                        await _room.FlashActorAsync(healed.Id, new Color("#7dffa8"), Anim.HealFlash);
                    SyncBoard(display, animate: true);
                    break;
                }
                case "event.play_card":
                case "event.fire_bonus":
                case "event.retrigger":
                case "event.shock":
                {
                    CopyActor(snapActor, dispActor);
                    SyncBoard(display, animate: true);
                    await WaitSeconds(ev.Key == "event.play_card" ? Anim.EventBeat + 0.08 : Anim.EventBeat * 0.6);
                    break;
                }
                default:
                {
                    CopyActor(snapActor, dispActor);
                    SyncBoard(display, animate: true);
                    await WaitSeconds(Anim.EventBeat * 0.6);
                    break;
                }
            }
        }
    }

    // ------------------------------------------------------------------ piles and dealing

    private Vector2 DrawPileCenter => _drawBtn.Position + _drawBtn.Size * 0.5f;
    private Vector2 DiscardPileCenter => _discardBtn.Position + _discardBtn.Size * 0.5f;

    private void BumpPileButton(Button button)
    {
        if (!GodotObject.IsInstanceValid(button)) return;
        bool isDraw = ReferenceEquals(button, _drawBtn);
        Tween? old = isDraw ? _drawBumpTween : _discardBumpTween;
        if (old != null && GodotObject.IsInstanceValid(old)) old.Kill();
        button.PivotOffset = button.Size * 0.5f;
        button.Scale = Vector2.One;
        var tween = button.CreateTween();
        tween.TweenProperty(button, "scale", new Vector2(1.07f, 1.07f), Anim.PileBumpTime * 0.4).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(button, "scale", Vector2.One, Anim.PileBumpTime * 0.6).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        if (isDraw) _drawBumpTween = tween;
        else _discardBumpTween = tween;
    }

    private static Vector2 BezierPoint(Vector2 start, Vector2 control, Vector2 end, float t)
    {
        return start.Lerp(control, t).Lerp(control.Lerp(end, t), t);
    }

    private async Task FlyCardAlongArcAsync(CardView view, Vector2 startCenter, Vector2 endCenter, float arcLift, float startScale, float endScale, float startAlpha, float endAlpha, float startRotation, float endRotation, double flyTime, double delay)
    {
        if (delay > 0) await WaitSeconds(delay);
        if (!GodotObject.IsInstanceValid(view)) return;
        Vector2 control = (startCenter + endCenter) * 0.5f + new Vector2(0, -arcLift);
        view.PivotOffset = CardView.FullSize * 0.5f;
        var tween = view.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            if (!GodotObject.IsInstanceValid(view)) return;
            Vector2 center = BezierPoint(startCenter, control, endCenter, t);
            view.Position = center - CardView.FullSize * 0.5f;
            view.Scale = Vector2.One * Mathf.Lerp(startScale, endScale, t);
            view.Rotation = Mathf.Lerp(startRotation, endRotation, t);
            view.Modulate = new Color(1, 1, 1, Mathf.Lerp(startAlpha, endAlpha, t));
        }), 0f, 1f, flyTime);
        await WaitTweenAsync(tween);
    }

    /// <summary>Cards leaving the player's hand fly to the discard pile one by one.</summary>
    private async Task PlayHandToDiscardAsync(GameState before, GameState after)
    {
        var beforePlayer = _engine.Player(before);
        var afterPlayer = _engine.Player(after);
        if (beforePlayer == null || afterPlayer == null)
        {
            SyncBoard(after, animate: true);
            return;
        }

        var afterUids = new HashSet<int>(afterPlayer.Hand.Select(c => c.Uid));
        var leaving = beforePlayer.Hand.Where(c => !afterUids.Contains(c.Uid)).ToList();
        var flights = new List<CardView>();
        foreach (var card in leaving)
        {
            if (!_handViews.TryGetValue(card.Uid, out var view)) continue;
            _handViews.Remove(card.Uid);
            KillHandTween(card.Uid);
            _handArea.RemoveChild(view);
            _fxLayer.AddChild(view);
            view.MouseFilter = MouseFilterEnum.Ignore;
            view.Visible = true;
            view.Modulate = Colors.White;
            view.Rotation = 0f;
            view.Scale = Vector2.One;
            view.PivotOffset = CardView.FullSize * 0.5f;
            view.ZIndex = 40 + flights.Count;
            flights.Add(view);
        }

        SyncBoard(after, animate: true);
        int finalDiscard = afterPlayer.Discard.Count;
        int baseDiscard = Math.Max(0, finalDiscard - flights.Count);
        _discardBtn.Text = _loc.T("ui.discard_pile", baseDiscard.ToString());
        if (flights.Count == 0) return;

        Vector2 target = DiscardPileCenter;
        int arrived = 0;
        var tasks = new List<Task>();
        for (int i = 0; i < flights.Count; i++)
        {
            var view = flights[i];
            Vector2 startCenter = view.Position + CardView.FullSize * 0.5f;
            double delay = Anim.PileDiscardStagger * i;
            tasks.Add(RunDiscardFlightAsync(view, startCenter, target, delay, () =>
            {
                arrived++;
                _discardBtn.Text = _loc.T("ui.discard_pile", (baseDiscard + arrived).ToString());
                BumpPileButton(_discardBtn);
            }));
        }
        await Task.WhenAll(tasks);
        _discardBtn.Text = _loc.T("ui.discard_pile", finalDiscard.ToString());
    }

    private async Task RunDiscardFlightAsync(CardView view, Vector2 startCenter, Vector2 targetCenter, double delay, Action onArrive)
    {
        try
        {
            await FlyCardAlongArcAsync(view, startCenter, targetCenter, Anim.DiscardArcLift,
                1f, Anim.PileEndScale, 1f, Anim.PileFadeAlpha, 0f, 0.18f, Anim.PileDiscardFlight, delay);
        }
        finally
        {
            if (GodotObject.IsInstanceValid(view)) view.QueueFree();
        }
        onArrive();
    }

    /// <summary>Plays the start-of-turn draw: turn start, optional reshuffle, then cards dealt from the draw pile.</summary>
    private async Task PlayDrawFramesAsync(List<AnimFrame> drawFrames, bool preview)
    {
        if (drawFrames.Count == 0) return;
        var firstPlayer = _engine.Player(drawFrames[0].After);
        if (firstPlayer == null) return;
        string playerName = _loc.T(firstPlayer.NameKey);

        var turnStartFrame = drawFrames[0];
        SetEventStatus(turnStartFrame.Event, preview);
        SyncBoard(turnStartFrame.After, animate: true);
        await WaitSeconds(Anim.TurnStartBeat);

        int drawIdx = drawFrames.FindIndex(f => f.Event.Key == "event.draw" && Arg(f.Event, 0) == playerName);
        AnimFrame? reshuffleFrame = null;
        for (int i = drawIdx - 1; i >= 0; i--)
        {
            if (drawFrames[i].Event.Key == "event.reshuffle" && Arg(drawFrames[i].Event, 0) == playerName)
            {
                reshuffleFrame = drawFrames[i];
                break;
            }
        }
        if (reshuffleFrame != null)
        {
            SetEventStatus(reshuffleFrame.Event, preview);
            await WaitSeconds(Anim.ReshuffleBeat);
        }
        if (drawIdx < 0) return;

        var drawFrame = drawFrames[drawIdx];
        var afterPlayer = _engine.Player(drawFrame.After);
        var startPlayer = _engine.Player(turnStartFrame.After);
        if (afterPlayer == null || startPlayer == null) return;
        SetEventStatus(drawFrame.Event, preview);

        int handBefore = startPlayer.Hand.Count;
        var drawnCards = afterPlayer.Hand.Skip(handBefore).Select(CopyCard).ToList();
        int n = drawnCards.Count;
        if (n == 0)
        {
            SyncBoard(drawFrame.After, animate: true);
            return;
        }

        int reshuffleAt = n;
        if (reshuffleFrame != null)
        {
            var reshufflePlayer = _engine.Player(reshuffleFrame.After);
            if (reshufflePlayer != null)
                reshuffleAt = Mathf.Clamp(reshufflePlayer.Hand.Count - handBefore, 0, n);
        }

        // Start from the turn-start state and add each drawn card to the hand when it arrives.
        var display = SaveSerializer.Clone(turnStartFrame.After);
        await PlayDealAnimationAsync(display, drawnCards, handBefore, reshuffleAt);
    }

    private async Task PlayDealAnimationAsync(GameState display, List<CardInstance> drawnCards, int baseHandCount, int reshuffleAt)
    {
        int n = drawnCards.Count;
        if (n == 0) return;
        var tasks = new List<Task>();
        for (int i = 0; i < n; i++)
        {
            int index = i;
            tasks.Add(DealCardAsync(display, drawnCards[i], baseHandCount, index, reshuffleAt));
        }
        await Task.WhenAll(tasks);
        await WaitSeconds(Anim.HandShift);
    }

    private async Task DealCardAsync(GameState display, CardInstance card, int baseHandCount, int index, int reshuffleAt)
    {
        double delay = Anim.PileDrawStagger * index;
        if (delay > 0) await WaitSeconds(delay);
        var player = _engine.Player(display);
        if (player == null) return;

        if (index == reshuffleAt)
        {
            // The draw pile is empty: move the discard pile into it (counts only; the real shuffle is in the state).
            int moved = player.Discard.Count;
            player.Discard.Clear();
            player.DrawPile.Clear();
            for (int i = 0; i < moved; i++)
                player.DrawPile.Add(new CardInstance { Uid = -2000 - i, DefId = "strike" });
            _discardBtn.Text = _loc.T("ui.discard_pile", "0");
            _drawBtn.Text = _loc.T("ui.draw_pile", player.DrawPile.Count.ToString());
            BumpPileButton(_discardBtn);
        }

        if (player.DrawPile.Count > 0)
            player.DrawPile.RemoveAt(player.DrawPile.Count - 1);
        _drawBtn.Text = _loc.T("ui.draw_pile", player.DrawPile.Count.ToString());
        BumpPileButton(_drawBtn);

        int arrivalIndex = baseHandCount + index;
        Vector2 targetPos = HandSlotPos(arrivalIndex, arrivalIndex + 1);
        Vector2 targetCenter = targetPos + CardView.FullSize * 0.5f;
        Vector2 pileCenter = DrawPileCenter;

        var view = new CardView { MouseFilter = MouseFilterEnum.Ignore, ZIndex = 40 + index };
        _fxLayer.AddChild(view);
        view.Setup(_data.Card(card), _cardText, compact: false);
        view.Size = CardView.FullSize;
        view.PivotOffset = CardView.FullSize * 0.5f;
        view.Position = pileCenter - CardView.FullSize * 0.5f;
        view.Scale = Vector2.One * Anim.PileEndScale;
        view.Rotation = -0.22f;
        view.Modulate = new Color(1, 1, 1, Anim.PileFadeAlpha);

        await FlyCardAlongArcAsync(view, pileCenter, targetCenter, Anim.DrawArcLift,
            Anim.PileEndScale, 1f, Anim.PileFadeAlpha, 1f, -0.22f, 0f, Anim.PileDrawFlight, 0);

        if (GodotObject.IsInstanceValid(view)) view.QueueFree();
        player.Hand.Add(new CardInstance { Uid = card.Uid, DefId = card.DefId });
        SyncBoard(display, animate: true);
    }

    private static void CopyActor(ActorState? src, ActorState? dst)
    {
        if (src == null || dst == null) return;
        dst.X = src.X;
        dst.Y = src.Y;
        dst.Hp = src.Hp;
        dst.MaxHp = src.MaxHp;
        dst.Xp = src.Xp;
        dst.Alive = src.Alive;
        dst.PendingDraw = src.PendingDraw;
        dst.Hand = src.Hand.Select(CopyCard).ToList();
        dst.DrawPile = src.DrawPile.Select(CopyCard).ToList();
        dst.Discard = src.Discard.Select(CopyCard).ToList();
        dst.Slots = src.Slots.Select(s => new SlotState
        {
            Card = s.Card != null ? CopyCard(s.Card) : null,
            Enhancement = s.Enhancement,
            Charges = s.Charges
        }).ToList();
    }

    private static CardInstance CopyCard(CardInstance card) => new() { Uid = card.Uid, DefId = card.DefId };

    private static string Arg(GameEvent ev, int index) => index >= 0 && index < ev.Args.Count ? ev.Args[index] : "";

    private int ParseSlotNumber(GameEvent ev, int argIndex)
    {
        if (!int.TryParse(Arg(ev, argIndex), out int slotNumber)) return -1;
        int index = slotNumber - 1;
        return index >= 0 && index < _slotViews.Length ? index : -1;
    }

    private EnhancementType? ParseEnhancementName(string localized)
    {
        if (string.IsNullOrEmpty(localized)) return null;
        foreach (EnhancementType type in Enum.GetValues<EnhancementType>())
            if (_loc.T("enhancement." + type.ToString().ToLowerInvariant()) == localized) return type;
        return null;
    }

    private void PulseSlotFromEvent(GameState state, GameEvent ev, int slotArgIndex, EnhancementType? type, Color? colorOverride = null, float scaleAmount = 0.03f)
    {
        var actor = FindActorByName(state, _loc, Arg(ev, 0));
        if (actor == null || actor.Kind != ActorKinds.Player) return;
        int idx = ParseSlotNumber(ev, slotArgIndex);
        if (idx < 0) return;
        Color color = colorOverride ?? (type != null ? SlotView.EnhancementColor(type.Value) : GoldColor);
        _slotViews[idx].Pulse(color, Anim.SlotPulse, scaleAmount);
    }

    /// <summary>
    /// The id of the enemy an event.act belongs to. The event carries the id as the second argument.
    /// A non-empty id is used alone, so a stale id gives no id. The display name is only a fallback
    /// when the id is empty, and only when exactly one living enemy has that name.
    /// </summary>
    internal static string EnemyIdForAct(GameEvent actEvent, GameState state, Loc loc)
    {
        string id = Arg(actEvent, 1);
        if (!string.IsNullOrEmpty(id))
        {
            var byId = state.Actors.FirstOrDefault(a => a.Id == id && a.Kind == ActorKinds.Enemy);
            return byId?.Id ?? "";
        }
        string name = Arg(actEvent, 0);
        if (string.IsNullOrEmpty(name)) return "";
        var matches = state.Actors.Where(a => a.Kind == ActorKinds.Enemy && a.Alive && loc.T(a.NameKey) == name).ToList();
        return matches.Count == 1 ? matches[0].Id : "";
    }

    private static ActorState? FindActorById(GameState state, string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return state.Actors.FirstOrDefault(a => a.Id == id);
    }

    /// <summary>
    /// Finds the actor an event points at. A non-empty id is used alone, so a stale id gives no actor.
    /// The display name is only a fallback when the id is empty, and only when exactly one actor has that name.
    /// </summary>
    internal static ActorState? FindEventActor(GameState state, Loc loc, string id, string localizedName)
    {
        if (!string.IsNullOrEmpty(id)) return FindActorById(state, id);
        return FindActorByName(state, loc, localizedName);
    }

    private CorpseState? FindCorpseById(GameState state, string id)
    {
        if (!int.TryParse(id, out int corpseId)) return null;
        return state.Corpses.FirstOrDefault(c => c.Id == corpseId && c.Hp > 0);
    }

    /// <summary>
    /// Finds a damage victim by the id the event carries: an actor id or a corpse id.
    /// The victim name is only a fallback for events without an id, and only when it matches one actor or one corpse.
    /// </summary>
    private void ResolveDamageVictim(GameState state, GameEvent ev, out ActorState? actor, out CorpseState? corpse)
    {
        string victimId = Arg(ev, 4);
        actor = FindActorById(state, victimId);
        corpse = actor == null ? FindCorpseById(state, victimId) : null;
        if (actor != null || corpse != null || !string.IsNullOrEmpty(victimId)) return;
        string name = Arg(ev, 2);
        actor = FindActorByName(state, _loc, name);
        if (actor == null) corpse = FindCorpseByName(state, _loc, name);
    }

    private static ActorState? FindActorByName(GameState state, Loc loc, string localizedName)
    {
        if (string.IsNullOrEmpty(localizedName)) return null;
        var matches = state.Actors.Where(a => loc.T(a.NameKey) == localizedName).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    private static CorpseState? FindCorpseByName(GameState state, Loc loc, string localizedName)
    {
        if (string.IsNullOrEmpty(localizedName)) return null;
        var matches = state.Corpses.Where(c => c.Hp > 0 && loc.T(c.NameKey) == localizedName).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    private static double Now => Time.GetTicksMsec() / 1000.0;

    private void TouchActivity()
    {
        _lockActivityAt = Now;
    }

    private async Task WaitSeconds(double seconds)
    {
        if (seconds <= 0) return;
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        TouchActivity();
    }

    private async Task WaitTweenTimeoutAsync(double seconds)
    {
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }

    // ------------------------------------------------------------------ slot lift

    private void StartSlotLift(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _slotViews.Length) return;
        var slot = _slotViews[slotIndex];
        var cardView = slot.Card;
        if (cardView == null || cardView.Def == null) return;

        Rect2 rect = slot.CardRect();
        _liftHome = rect.Position;
        _liftSlot = slotIndex;
        cardView.Visible = false;

        var lift = new CardView { MouseFilter = MouseFilterEnum.Ignore, ZIndex = 70, HoverEffects = false };
        _fxLayer.AddChild(lift);
        lift.Setup(cardView.Def, _cardText, compact: false, faceScale: (float)Anim.SlotCardScale);
        lift.Position = rect.Position;
        lift.PivotOffset = lift.Size * 0.5f;
        _liftCard = lift;

        _liftTween?.Kill();
        var tween = lift.CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(lift, "position", rect.Position + new Vector2(0, -18), Anim.SlotLift).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(lift, "scale", new Vector2(1.12f, 1.12f), Anim.SlotLift).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _liftTween = tween;
    }

    private async Task CloseLiftAsync()
    {
        if (_liftCard == null) return;
        var lift = _liftCard;
        _liftCard = null;
        _liftTween?.Kill();
        _liftTween = null;
        RevealLiftedSlotCard();
        if (!GodotObject.IsInstanceValid(lift)) return;

        var tween = lift.CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(lift, "position", _liftHome, Anim.SlotLiftReturn).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        tween.TweenProperty(lift, "scale", Vector2.One, Anim.SlotLiftReturn);
        tween.TweenProperty(lift, "modulate", new Color(1, 1, 1, 0f), Anim.SlotLiftReturn);
        await WaitTweenAsync(tween);
        if (GodotObject.IsInstanceValid(lift)) lift.QueueFree();
    }

    private void RevealLiftedSlotCard()
    {
        if (_liftSlot >= 0 && _liftSlot < _slotViews.Length)
        {
            var card = _slotViews[_liftSlot].Card;
            if (card != null && GodotObject.IsInstanceValid(card)) card.Visible = true;
        }
        _liftSlot = -1;
    }

    private void ClearLiftImmediate()
    {
        _liftTween?.Kill();
        _liftTween = null;
        if (_liftCard != null && GodotObject.IsInstanceValid(_liftCard)) _liftCard.QueueFree();
        _liftCard = null;
        RevealLiftedSlotCard();
    }

    // ------------------------------------------------------------------ hand input and dragging

    private static float HandSpacing(int count)
    {
        return count > 1 ? Mathf.Min(110f, (HandRight - HandLeft - CardView.FullSize.X) / (count - 1)) : 0f;
    }

    private static Vector2 HandSlotPos(int index, int count)
    {
        return new Vector2(HandLeft + index * HandSpacing(count), HandY);
    }

    private static bool IsOverHand(Vector2 point)
    {
        return point.Y > 480f && point.X > HandLeft - 80f && point.X < HandRight + 80f;
    }

    private void OnHandCardInput(CardView card, int uid, InputEvent ev)
    {
        if (ev is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed)
        {
            if (_dragging)
            {
                GD.PushWarning("[InputGuard] Press during an active drag; clearing the stale drag first.");
                AbortDrag();
            }
            if (_inputLocked)
            {
                LogBlockedDrag("hand card");
                if (Now - _lockActivityAt > Anim.LockWatchdog) ForceUnlockInput("drag input while locked");
                if (_inputLocked) return;
            }
            if (_state == null || _state.Phase != Phases.Player) return;
            if (!GodotObject.IsInstanceValid(card)) return;
            var player = _engine.Player(_state);
            if (player == null) return;
            int index = player.Hand.FindIndex(c => c.Uid == uid);
            if (index < 0) return;
            StartDrag(card, index, uid);
            AcceptEvent();
        }
    }

    private void OnSlotCardPressed(SlotView slot, CardView card)
    {
        if (_dragging)
        {
            GD.PushWarning("[InputGuard] Press during an active drag; clearing the stale drag first.");
            AbortDrag();
        }
        if (_inputLocked)
        {
            LogBlockedDrag("slot card");
            if (Now - _lockActivityAt > Anim.LockWatchdog) ForceUnlockInput("drag input while locked");
            if (_inputLocked) return;
        }
        if (_state == null || _state.Phase != Phases.Player) return;
        if (!GodotObject.IsInstanceValid(slot) || !GodotObject.IsInstanceValid(card)) return;
        var player = _engine.Player(_state);
        if (player == null) return;
        int slotIndex = slot.SlotIndex;
        if (slotIndex < 0 || slotIndex >= player.Slots.Count) return;
        var inst = player.Slots[slotIndex].Card;
        if (inst == null || card.Def == null) return;
        StartDragFromSlot(slot, card, inst);
    }

    private void StartDrag(CardView card, int handIndex, int uid)
    {
        _dragFromSlot = -1;
        _dragUid = uid;
        _dragHandIndex = handIndex;
        _dragSource = card;
        card.Visible = false;
        BeginDrag(card.Def, card.Position, (float)Anim.DragLiftScale, keepCardHover: false);
        int handCount = _engine.Player(_state!)?.Hand.Count ?? 1;
        _dragOverHand = IsOverHand(_mousePos);
        _dragInsert = Mathf.Clamp(handIndex, 0, Math.Max(0, handCount - 1));
        UpdateDragInsertFromMouse();
        ApplyDragPreview();
        UpdateSlotHover();
    }

    private void StartDragFromSlot(SlotView slot, CardView card, CardInstance inst)
    {
        _dragFromSlot = slot.SlotIndex;
        _dragUid = inst.Uid;
        _dragHandIndex = -1;
        _dragSource = card;
        slot.SetCardHiddenForDrag(true);
        Vector2 startCenter = card.GlobalPosition + card.Size * 0.5f;
        BeginDrag(card.Def, startCenter - CardView.FullSize * 0.5f, (float)Anim.SlotCardScale, keepCardHover: true);
        _dragInsert = 0;
        _dragOverHand = false;
        UpdateDragInsertFromMouse();
        ApplyDragPreview();
        UpdateSlotHover();
    }

    private void BeginDrag(CardDef def, Vector2 ghostPosition, float startScale, bool keepCardHover)
    {
        _dragging = true;
        _dragStartedAt = Now;
        _dragButtonUpSince = -1;
        HideTooltip();
        // A slotted-card drag keeps hover highlight and tooltips on the other cards.
        SetCardHoverEnabled(keepCardHover);
        foreach (var s in _slotViews)
            if (s != null) s.DragGlow = true;

        _dragGhost = new CardView { MouseFilter = MouseFilterEnum.Ignore, ZIndex = 50, HoverEffects = false };
        _fxLayer.AddChild(_dragGhost);
        _dragGhost.Setup(def, _cardText, compact: false);
        _dragGhost.PivotOffset = CardView.FullSize * 0.5f;
        _dragGhost.Scale = Vector2.One * startScale;
        _dragGhost.Position = ghostPosition;
        _dragGhost.Rotation = 0f;
        _dragScale = startScale;

        _lastDragMouse = _mousePos;
        _dragVelocityX = 0f;
        _dragTilt = 0f;
    }

    private void SetCardHoverEnabled(bool enabled)
    {
        foreach (var view in _handViews.Values)
            if (view != null && GodotObject.IsInstanceValid(view)) view.HoverEffects = enabled;
        foreach (var slot in _slotViews)
            if (slot != null) slot.SetHoverEnabled(enabled);
    }

    /// <summary>
    /// Recomputes the hand insertion slot. Moving right triggers when the dragged card center
    /// crosses the left 25% line of the next displayed card; moving left triggers when it crosses
    /// the right 25% line of the previous displayed card. This gives a 25% threshold from either side.
    /// </summary>
    private void UpdateDragInsertFromMouse()
    {
        if (_state == null) return;
        var player = _engine.Player(_state);
        if (player == null) return;
        int n = player.Hand.Count;
        bool fromSlot = _dragFromSlot >= 0;
        bool over = IsOverHand(_mousePos) && (!fromSlot || n > 0);
        _dragOverHand = over;

        float dragCenterX = _dragGhost != null && GodotObject.IsInstanceValid(_dragGhost)
            ? _dragGhost.Position.X + CardView.FullSize.X * 0.5f
            : _mousePos.X;
        float width = CardView.FullSize.X;
        float edge = (float)Anim.DragReorderEdge;

        if (fromSlot)
        {
            if (n == 0) { _dragInsert = 0; return; }
            if (!over) return;
            // The swap target is the hand card under the pointer. A slotted-card drag never
            // reorders the hand or makes room, so the hand stays in its normal layout.
            int hit = HandCardIndexAt(_mousePos, n);
            if (hit >= 0)
            {
                _dragInsert = hit;
                return;
            }
            int nearest = 0;
            float bestDist = float.MaxValue;
            float spacing = HandSpacing(n);
            for (int i = 0; i < n; i++)
            {
                float cardCenterX = HandLeft + i * spacing + width * 0.5f;
                float dist = Mathf.Abs(dragCenterX - cardCenterX);
                if (dist < bestDist) { bestDist = dist; nearest = i; }
            }
            _dragInsert = nearest;
            return;
        }

        int remaining = Math.Max(0, n - 1);
        int handInsert = Mathf.Clamp(_dragInsert, 0, remaining);
        if (remaining == 0)
        {
            _dragInsert = 0;
            return;
        }

        float handSpacing = HandSpacing(n);
        // Moving right: cross the left 25% threshold of the next displayed card.
        while (handInsert < remaining)
        {
            float nextCardX = HandLeft + (handInsert + 1) * handSpacing;
            float leftThreshold = nextCardX + width * edge;
            if (dragCenterX > leftThreshold) handInsert++;
            else break;
        }
        // Moving left: cross the right 25% threshold of the previous displayed card.
        while (handInsert > 0)
        {
            float prevCardX = HandLeft + (handInsert - 1) * handSpacing;
            float rightThreshold = prevCardX + width * (1f - edge);
            if (dragCenterX < rightThreshold) handInsert--;
            else break;
        }
        _dragInsert = handInsert;
    }

    private int HandCardIndexAt(Vector2 point, int handCount)
    {
        if (_state == null) return -1;
        var player = _engine.Player(_state);
        if (player == null) return -1;
        int count = Mathf.Min(handCount, player.Hand.Count);
        for (int i = count - 1; i >= 0; i--)
        {
            int uid = player.Hand[i].Uid;
            if (!_handViews.TryGetValue(uid, out var view) || view == null || !GodotObject.IsInstanceValid(view) || !view.Visible) continue;
            var rect = new Rect2(view.GlobalPosition, view.Size);
            if (rect.HasPoint(point)) return i;
        }
        return -1;
    }

    private void ApplyDragPreview()
    {
        if (_state == null) return;
        var player = _engine.Player(_state);
        if (player == null) return;
        int n = player.Hand.Count;
        if (n <= 0) return;
        bool over = _dragOverHand;

        if (_dragFromSlot >= 0)
        {
            // A slotted-card drag leaves the hand in place: no reordering and no make-room.
            for (int i = 0; i < n; i++)
            {
                int uid = player.Hand[i].Uid;
                if (!_handViews.TryGetValue(uid, out var view)) continue;
                view.Visible = true;
                TweenHandView(uid, view, HandSlotPos(i, n));
            }
            return;
        }

        int remaining = n - 1;
        int k = 0;
        for (int i = 0; i < n; i++)
        {
            int uid = player.Hand[i].Uid;
            if (uid == _dragUid) continue;
            if (_handViews.TryGetValue(uid, out var view))
            {
                Vector2 target;
                if (over)
                {
                    int finalIndex = k < _dragInsert ? k : k + 1;
                    target = HandSlotPos(finalIndex, n);
                }
                else
                {
                    target = HandSlotPos(k, remaining);
                }
                view.Visible = true;
                TweenHandView(uid, view, target);
            }
            k++;
        }
    }

    private void UpdateSlotHover()
    {
        var hovered = SlotAt(_mousePos);
        if (ReferenceEquals(hovered, _hoverSlot)) return;
        _hoverSlot = hovered;
        foreach (var slot in _slotViews)
            if (slot != null) slot.DropHighlight = ReferenceEquals(slot, hovered);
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

    private async void FinishDrag()
    {
        if (!_dragging || _state == null) return;
        UpdateDragInsertFromMouse();
        _dragging = false;
        var state = _state;
        var player = _engine.Player(state);
        var ghost = _dragGhost;
        int uid = _dragUid;
        int handIndex = _dragHandIndex;
        int fromSlot = _dragFromSlot;
        bool overHand = _dragOverHand;
        int insert = _dragInsert;
        _dragGhost = null;
        _dragSource = null;
        _dragUid = -1;
        _dragHandIndex = -1;
        _dragFromSlot = -1;
        _dragOverHand = false;
        _dragButtonUpSince = -1;
        _hoverSlot = null;
        foreach (var s in _slotViews)
        {
            if (s == null) continue;
            s.DropHighlight = false;
            s.DragGlow = false;
        }
        HideTooltip();

        if (fromSlot >= 0)
        {
            await FinishSlotDragAsync(state, ghost, uid, fromSlot, overHand, insert);
            return;
        }

        if (player == null || ghost == null || handIndex < 0 || handIndex >= player.Hand.Count || player.Hand[handIndex].Uid != uid)
        {
            if (ghost != null && GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
            SetCardHoverEnabled(true);
            Refresh();
            return;
        }

        LockInput(true);
        try
        {
            var slot = SlotAt(_mousePos);
            if (slot != null)
            {
                await AnimatePlaceOrSwapAsync(state, player, ghost, uid, handIndex, slot);
            }
            else
            {
                int to = insert;
                var card = player.Hand[handIndex];
                player.Hand.RemoveAt(handIndex);
                to = Mathf.Clamp(to, 0, player.Hand.Count);
                player.Hand.Insert(to, card);

                Vector2 target = HandSlotPos(to, player.Hand.Count);
                LayoutHandViews(state, skipUid: uid, animate: true);
                var tween = ghost.CreateTween();
                tween.SetParallel(true);
                tween.TweenProperty(ghost, "position", target, Anim.CardSettle).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                tween.TweenProperty(ghost, "rotation", 0f, Anim.CardSettle);
                tween.TweenProperty(ghost, "scale", Vector2.One, Anim.CardSettle);
                await WaitTweenAsync(tween);
                if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
            }
        }
        catch (System.Exception ex)
        {
            GD.PushError("Card animation failed: " + ex);
            if (ghost != null && GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
        }
        finally
        {
            LockInput(false);
            Refresh();
        }
    }

    private Vector2 SlotInsertCenter(SlotView slot)
    {
        return slot.CardRect().Position - new Vector2(0f, (float)Anim.SlotInsertDrop) + SlotView.CardSize * 0.5f;
    }

    private CardView MakeGhostCard(CardDef def, Vector2 position, Vector2 scale, int z)
    {
        var ghost = new CardView { MouseFilter = MouseFilterEnum.Ignore, ZIndex = z, HoverEffects = false };
        _fxLayer.AddChild(ghost);
        ghost.Setup(def, _cardText, compact: false);
        ghost.PivotOffset = CardView.FullSize * 0.5f;
        ghost.Scale = scale;
        ghost.Position = position;
        return ghost;
    }

    private async Task WaitTweenAsync(Tween tween)
    {
        TouchActivity();
        if (tween == null || !GodotObject.IsInstanceValid(tween)) return;
        Task finished = AwaitTweenFinishedAsync(tween);
        Task timeout = WaitTweenTimeoutAsync(Anim.AwaitSafetyTimeout);
        Task done = await Task.WhenAny(finished, timeout);
        if (done != finished) GD.PushWarning("[InputGuard] Tween wait timed out; continuing.");
        TouchActivity();
    }

    private static async Task AwaitTweenFinishedAsync(Tween tween)
    {
        await tween.ToSignal(tween, Tween.SignalName.Finished);
    }

    private async Task FlyGhostToAsync(CardView ghost, Vector2 targetCenter, float endScale, float endRotation, double time)
    {
        Vector2 endPos = targetCenter - CardView.FullSize * 0.5f;
        var tween = ghost.CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(ghost, "position", endPos, time).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(ghost, "scale", Vector2.One * endScale, time).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(ghost, "rotation", endRotation, time);
        tween.TweenProperty(ghost, "modulate", Colors.White, time);
        await WaitTweenAsync(tween);
    }

    private void SyncSlotView(int index)
    {
        if (_state == null) return;
        var player = _engine.Player(_state);
        if (player == null) return;
        if (index < 0 || index >= _slotViews.Length || index >= player.Slots.Count) return;
        var slot = player.Slots[index];
        CardDef? def = slot.Card != null ? _data.Card(slot.Card) : null;
        _slotViews[index].SetData(slot.Card?.Uid, def, slot.Enhancement, slot.Charges, ShowCardTooltip, _ => HideTooltip());
    }

    private async Task FinishSlotDragAsync(GameState state, CardView? ghost, int uid, int sourceSlotIndex, bool overHand, int insert)
    {
        var player = _engine.Player(state);
        var sourceSlot = sourceSlotIndex >= 0 && sourceSlotIndex < _slotViews.Length ? _slotViews[sourceSlotIndex] : null;
        if (player == null || ghost == null || !GodotObject.IsInstanceValid(ghost) || sourceSlot == null ||
            sourceSlotIndex >= player.Slots.Count || player.Slots[sourceSlotIndex].Card == null || player.Slots[sourceSlotIndex].Card!.Uid != uid)
        {
            if (ghost != null && GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
            sourceSlot?.SetCardHiddenForDrag(false);
            Refresh();
            return;
        }

        var targetSlot = SlotAt(_mousePos);
        bool ownSlot = targetSlot != null && targetSlot.SlotIndex == sourceSlotIndex;
        bool otherEmptySlot = targetSlot != null && targetSlot.SlotIndex != sourceSlotIndex &&
                              targetSlot.SlotIndex >= 0 && targetSlot.SlotIndex < player.Slots.Count &&
                              player.Slots[targetSlot.SlotIndex].Card == null;
        bool otherOccupiedSlot = targetSlot != null && targetSlot.SlotIndex != sourceSlotIndex &&
                                 targetSlot.SlotIndex >= 0 && targetSlot.SlotIndex < player.Slots.Count &&
                                 player.Slots[targetSlot.SlotIndex].Card != null;
        bool swapWithHand = targetSlot == null && overHand && player.Hand.Count > 0;

        LockInput(true, "slot_drop");
        try
        {
            if (otherEmptySlot)
            {
                if (!_engine.MoveSlotCard(state, sourceSlotIndex, targetSlot!.SlotIndex))
                {
                    if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
                    sourceSlot.SetCardHiddenForDrag(false);
                }
                else
                {
                    LayoutHandViews(state, skipUid: uid, animate: true);
                    Vector2 targetCenter = SlotInsertCenter(targetSlot);
                    await FlyGhostToAsync(ghost, targetCenter, (float)Anim.SlotCardScale, 0f, Anim.CardSwap);
                    if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
                    SyncSlotView(sourceSlotIndex);
                    targetSlot.PrepareInsertSlide();
                    SyncSlotView(targetSlot.SlotIndex);
                    await targetSlot.PlayInsertSlideAsync(Anim.SlotSlideIn);
                }
            }
            else if (otherOccupiedSlot)
            {
                // Swap the two slotted cards: the dragged card takes the target slot,
                // the target card flies to the source slot.
                int targetIndex = targetSlot!.SlotIndex;
                var targetCard = player.Slots[targetIndex].Card!;
                if (!_engine.SwapSlots(state, sourceSlotIndex, targetIndex))
                {
                    if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
                    sourceSlot.SetCardHiddenForDrag(false);
                }
                else
                {
                    Vector2 targetStart = targetSlot.CardRect().Position;
                    targetSlot.SetCardHiddenForDrag(true);
                    var targetGhost = MakeGhostCard(_data.Card(targetCard), targetStart, Vector2.One * (float)Anim.SlotCardScale, 60);
                    Task toTarget = FlyGhostToAsync(ghost, SlotInsertCenter(targetSlot), (float)Anim.SlotCardScale, 0f, Anim.CardSwap);
                    Task toSource = FlyGhostToAsync(targetGhost, SlotInsertCenter(sourceSlot), (float)Anim.SlotCardScale, 0f, Anim.CardSwap);
                    await Task.WhenAll(toTarget, toSource);
                    if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
                    if (GodotObject.IsInstanceValid(targetGhost)) targetGhost.QueueFree();
                    targetSlot.SetCardHiddenForDrag(false);
                    LayoutHandViews(state, skipUid: uid, animate: true);
                    sourceSlot.PrepareInsertSlide();
                    SyncSlotView(sourceSlotIndex);
                    targetSlot.PrepareInsertSlide();
                    SyncSlotView(targetIndex);
                    await Task.WhenAll(sourceSlot.PlayInsertSlideAsync(Anim.SlotSlideIn), targetSlot.PlayInsertSlideAsync(Anim.SlotSlideIn));
                }
            }
            else if (swapWithHand)
            {
                // Swap with the hovered hand card: slot card goes to that hand spot, hand card goes into the slot.
                int handIndex = Mathf.Clamp(insert, 0, player.Hand.Count - 1);
                var handCard = player.Hand[handIndex];
                int handCardUid = handCard.Uid;
                CardDef handDef = _data.Card(handCard);
                bool hasHandView = _handViews.TryGetValue(handCardUid, out var handView) && handView != null && GodotObject.IsInstanceValid(handView);
                Vector2 handStart = hasHandView ? handView!.Position : HandSlotPos(handIndex, player.Hand.Count);
                if (hasHandView) handView!.Visible = false;

                if (!_engine.SwapSlotWithHand(state, sourceSlotIndex, handIndex))
                {
                    if (hasHandView) handView!.Visible = true;
                    if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
                    sourceSlot.SetCardHiddenForDrag(false);
                }
                else
                {
                    CardView handGhost = MakeGhostCard(handDef, handStart, Vector2.One, 60);
                    LayoutHandViews(state, skipUid: uid, animate: true);
                    Vector2 handTarget = HandSlotPos(handIndex, player.Hand.Count);
                    var toHand = ghost.CreateTween();
                    toHand.SetParallel(true);
                    toHand.TweenProperty(ghost, "position", handTarget, Anim.CardSwap).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                    toHand.TweenProperty(ghost, "scale", Vector2.One, Anim.CardSwap).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                    toHand.TweenProperty(ghost, "rotation", 0f, Anim.CardSwap);
                    toHand.TweenProperty(ghost, "modulate", Colors.White, Anim.CardSwap);
                    Vector2 slotCenter = SlotInsertCenter(sourceSlot);
                    var toSlot = handGhost.CreateTween();
                    toSlot.SetParallel(true);
                    toSlot.TweenProperty(handGhost, "position", slotCenter - CardView.FullSize * 0.5f, Anim.CardSwap).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                    toSlot.TweenProperty(handGhost, "scale", Vector2.One * (float)Anim.SlotCardScale, Anim.CardSwap).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                    toSlot.TweenProperty(handGhost, "rotation", 0f, Anim.CardSwap);
                    await Task.WhenAll(WaitTweenAsync(toHand), WaitTweenAsync(toSlot));
                    if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
                    if (GodotObject.IsInstanceValid(handGhost)) handGhost.QueueFree();

                    sourceSlot.PrepareInsertSlide();
                    SyncBoard(state, animate: false);
                    await sourceSlot.PlayInsertSlideAsync(Anim.SlotSlideIn);
                }
            }
            else if (ownSlot || targetSlot != null)
            {
                // Dropped on its own slot: slide back into the source slot.
                Vector2 targetCenter = SlotInsertCenter(sourceSlot);
                await FlyGhostToAsync(ghost, targetCenter, (float)Anim.SlotCardScale, 0f, Anim.SlotReturn);
                if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
                LayoutHandViews(state, skipUid: uid, animate: true);
                sourceSlot.SetCardHiddenForDrag(false);
                sourceSlot.PrepareInsertSlide();
                await sourceSlot.PlayInsertSlideAsync(Anim.SlotSlideIn);
            }
            else
            {
                // Dropped on the board or any other place outside the hand and slots: send the card to the hand.
                if (!_engine.SendSlotCardToHand(state, sourceSlotIndex))
                {
                    if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
                    sourceSlot.SetCardHiddenForDrag(false);
                }
                else
                {
                    int handIndex = player.Hand.Count - 1;
                    LayoutHandViews(state, skipUid: uid, animate: true);
                    Vector2 handTarget = HandSlotPos(handIndex, player.Hand.Count);
                    var toHand = ghost.CreateTween();
                    toHand.SetParallel(true);
                    toHand.TweenProperty(ghost, "position", handTarget, Anim.SlotToHand).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                    toHand.TweenProperty(ghost, "scale", Vector2.One, Anim.SlotToHand).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                    toHand.TweenProperty(ghost, "rotation", 0f, Anim.SlotToHand);
                    toHand.TweenProperty(ghost, "modulate", Colors.White, Anim.SlotToHand);
                    await WaitTweenAsync(toHand);
                    if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
                    sourceSlot.SetCardHiddenForDrag(false);
                    SyncBoard(state, animate: false);
                }
            }
        }
        catch (System.Exception ex)
        {
            GD.PushError("Slot card animation failed: " + ex);
            if (ghost != null && GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
            sourceSlot.SetCardHiddenForDrag(false);
        }
        finally
        {
            LockInput(false);
            Refresh();
        }
    }

    private async Task AnimatePlaceOrSwapAsync(GameState state, ActorState player, CardView ghost, int uid, int handIndex, SlotView slot)
    {
        var oldCard = player.Slots[slot.SlotIndex].Card;
        Rect2 slotRect = slot.CardRect();
        if (slot.Card != null) slot.Card.Visible = false;
        if (!_engine.PlaceCardFromHand(state, handIndex, slot.SlotIndex))
        {
            if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
            return;
        }

        // Old slot card flies from the slot to its new place in the hand.
        CardView? oldGhost = null;
        if (oldCard != null)
        {
            int newIndex = player.Hand.FindIndex(c => c.Uid == oldCard.Uid);
            if (newIndex >= 0)
            {
                Vector2 oldTarget = HandSlotPos(newIndex, player.Hand.Count);
                Vector2 slotCenter = slotRect.Position + slotRect.Size * 0.5f;
                float startScale = (float)Anim.SlotCardScale;
                oldGhost = MakeGhostCard(_data.Card(oldCard), slotCenter - CardView.FullSize * 0.5f, Vector2.One * startScale, 60);
                oldGhost.Rotation = -0.06f;
                var tw = oldGhost.CreateTween();
                tw.SetParallel(true);
                tw.TweenProperty(oldGhost, "position", oldTarget, Anim.CardSwap).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                tw.TweenProperty(oldGhost, "scale", Vector2.One, Anim.CardSwap).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
                tw.TweenProperty(oldGhost, "rotation", 0f, Anim.CardSwap);
            }
        }

        // Other hand cards move to their new places while the cards fly.
        LayoutHandViews(state, skipUid: uid, animate: true);

        // Hand card flies above the target slot, then slides down into it.
        Vector2 targetCenter = SlotInsertCenter(slot);
        Task ghostFlight = FlyGhostToAsync(ghost, targetCenter, (float)Anim.SlotCardScale, 0f, Anim.CardSwap);
        await Task.WhenAll(ghostFlight, WaitSeconds(Anim.CardSwap));
        if (GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
        if (oldGhost != null && GodotObject.IsInstanceValid(oldGhost)) oldGhost.QueueFree();

        slot.PrepareInsertSlide();
        SyncSlotView(slot.SlotIndex);
        await slot.PlayInsertSlideAsync(Anim.SlotSlideIn);
    }

    private void LayoutHandViews(GameState state, int skipUid, bool animate)
    {
        var player = _engine.Player(state);
        if (player == null) return;
        int n = player.Hand.Count;
        for (int i = 0; i < n; i++)
        {
            int uid = player.Hand[i].Uid;
            if (uid == skipUid) continue;
            if (!_handViews.TryGetValue(uid, out var view)) continue;
            view.Visible = true;
            Vector2 target = HandSlotPos(i, n);
            if (animate)
                TweenHandView(uid, view, target);
            else
            {
                KillHandTween(uid);
                view.Position = target;
            }
        }
    }

    public override void _Process(double delta)
    {
        UpdateInputGuards();
        if (!_dragging || _dragGhost == null) return;
        float dt = Mathf.Max((float)delta, 0.001f);
        Vector2 mouseDelta = _mousePos - _lastDragMouse;
        _lastDragMouse = _mousePos;
        _dragVelocityX = Mathf.Lerp(_dragVelocityX, mouseDelta.X / dt, 1f - Mathf.Exp(-16f * dt));

        // Card follows the mouse, floating slightly above it.
        Vector2 desired = _mousePos - new Vector2((float)Anim.DragHoldOffsetX, (float)Anim.DragHoldOffsetY);
        _dragGhost.Position = _dragGhost.Position.Lerp(desired, 1f - Mathf.Exp(-(float)Anim.DragFollow * dt));
        _dragScale = Mathf.Lerp(_dragScale, (float)Anim.DragLiftScale, 1f - Mathf.Exp(-(float)Anim.DragPickupRate * dt));
        _dragGhost.Scale = Vector2.One * _dragScale;

        // Slight tilt from horizontal speed.
        float tiltTarget = Mathf.Clamp(-_dragVelocityX * (float)Anim.DragTiltGain, -(float)Anim.DragMaxTilt, (float)Anim.DragMaxTilt);
        _dragTilt = Mathf.Lerp(_dragTilt, tiltTarget, 1f - Mathf.Exp(-12f * dt));
        _dragGhost.Rotation = _dragTilt;

        int oldInsert = _dragInsert;
        bool oldOver = _dragOverHand;
        UpdateDragInsertFromMouse();
        if (oldInsert != _dragInsert || oldOver != _dragOverHand)
            ApplyDragPreview();
        UpdateSlotHover();
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            _mousePos = motion.Position;
            return;
        }
        if (@event is InputEventMouseButton mb)
        {
            _mousePos = mb.Position;
            if (mb.ButtonIndex == MouseButton.Left)
            {
                if (_dragging && !mb.Pressed)
                {
                    FinishDrag();
                    AcceptEvent();
                    return;
                }
                if (_dragging && mb.Pressed)
                {
                    // A new press means the release of the old drag never reached the game.
                    GD.PushWarning("[InputGuard] New press during an active drag; clearing the stale drag.");
                    AbortDrag();
                    // Let the press continue so the clicked card can start a new drag.
                }
            }
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMWindowFocusOut || what == NotificationApplicationFocusOut || what == NotificationWMMouseExit)
        {
            if (_dragging)
            {
                GD.PushWarning($"[InputGuard] Focus or mouse left the window during a drag (notification {what}); cancelling the drag.");
                AbortDrag();
            }
        }
    }

    private void LogBlockedDrag(string source)
    {
        if (Now - _lastBlockedDragLogAt < 1.0) return;
        _lastBlockedDragLogAt = Now;
        GD.PushWarning($"[InputGuard] Drag from {source} ignored: inputLocked={_inputLocked} lockReason='{_lockReason}' dragging={_dragging} phase={_state?.Phase.ToString() ?? "none"}");
    }

    private void UpdateInputGuards()
    {
        double now = Now;
        if (_dragging && (_dragGhost == null || !GodotObject.IsInstanceValid(_dragGhost)))
        {
            GD.PushWarning("[InputGuard] Drag ghost was missing; cancelling the stale drag.");
            AbortDrag();
            return;
        }
        if (_dragging)
        {
            bool down = Input.IsMouseButtonPressed(MouseButton.Left);
            if (down) _dragButtonUpSince = -1;
            else if (_dragButtonUpSince < 0) _dragButtonUpSince = now;
            bool released = _dragButtonUpSince >= 0 && now - _dragButtonUpSince > Anim.DragReleaseGrace;
            bool timedOut = now - _dragStartedAt > Anim.DragIdleWatchdog;
            if (released || timedOut)
            {
                GD.PushWarning($"[InputGuard] Cancelling stale drag ({(released ? "mouse button is up" : "drag watchdog")}).");
                AbortDrag();
                return;
            }
        }
        if (_inputLocked && now - _lockActivityAt > Anim.LockWatchdog)
        {
            ForceUnlockInput("watchdog");
        }
    }

    private void AbortDrag(bool refresh = true)
    {
        var ghost = _dragGhost;
        var source = _dragSource;
        int fromSlot = _dragFromSlot;
        _dragging = false;
        _dragGhost = null;
        _dragSource = null;
        _dragUid = -1;
        _dragHandIndex = -1;
        _dragFromSlot = -1;
        _dragOverHand = false;
        _dragInsert = 0;
        _dragButtonUpSince = -1;
        _hoverSlot = null;
        foreach (var s in _slotViews)
        {
            if (s == null) continue;
            s.DropHighlight = false;
            s.DragGlow = false;
        }
        if (fromSlot >= 0 && fromSlot < _slotViews.Length && _slotViews[fromSlot] != null)
            _slotViews[fromSlot].SetCardHiddenForDrag(false);
        if (source != null && GodotObject.IsInstanceValid(source)) source.Visible = true;
        if (ghost != null && GodotObject.IsInstanceValid(ghost)) ghost.QueueFree();
        HideTooltip();
        if (!_inputLocked)
        {
            LockInput(false);
            if (refresh && _state != null) Refresh();
        }
        else
        {
            SetCardHoverEnabled(false);
        }
    }

    private void ResetGuardForStableState()
    {
        if (_inputLocked)
        {
            GD.PushWarning($"[InputGuard] Clearing input lock (reason='{_lockReason}') on state refresh.");
            _inputLocked = false;
            _lockReason = "";
            _lockActivityAt = 0;
        }
        if (_dragging || _dragGhost != null || _dragSource != null || _dragFromSlot >= 0)
            AbortDrag(refresh: false);
        _guardTurn = _state?.Turn ?? -1;
        _guardPhase = _state?.Phase ?? "";
    }

    private void ForceUnlockInput(string reason)
    {
        GD.PushWarning($"[InputGuard] Forcing input unlock ({reason}); previous lock reason='{_lockReason}', idle {Now - _lockActivityAt:0.00}s.");
        _inputLocked = false;
        _lockReason = "";
        _lockActivityAt = 0;
        _engine.EventObserver = null;
        ClearLiftImmediate();
        if (_dragging || _dragGhost != null || _dragSource != null || _dragFromSlot >= 0)
            AbortDrag(refresh: false);
        if (_state != null)
        {
            LockInput(false);
            Refresh();
        }
        else
        {
            LockInput(false);
        }
    }

    // ------------------------------------------------------------------ hand tween helpers

    private void TweenHandView(int uid, CardView view, Vector2 target)
    {
        if (!GodotObject.IsInstanceValid(view)) return;
        if (view.Position.DistanceTo(target) < 0.5f) return;
        KillHandTween(uid);
        var tween = view.CreateTween();
        tween.TweenProperty(view, "position", target, Anim.HandShift).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _handTweens[uid] = tween;
        tween.Finished += () =>
        {
            if (_handTweens.TryGetValue(uid, out var current) && ReferenceEquals(current, tween))
                _handTweens.Remove(uid);
        };
    }

    private void KillHandTween(int uid)
    {
        if (_handTweens.TryGetValue(uid, out var tween))
        {
            if (GodotObject.IsInstanceValid(tween)) tween.Kill();
            _handTweens.Remove(uid);
        }
    }

    private void KillAllHandTweens()
    {
        foreach (var uid in _handTweens.Keys.ToList()) KillHandTween(uid);
    }

    // ------------------------------------------------------------------ overlays

    private void ShowRewardOverlay()
    {
        if (_state == null) return;
        HideTooltipsOnly();
        _pileOverlay.Visible = false;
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
        if (_state == null || _inputLocked) return;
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
        if (_state == null || _inputLocked) return;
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
        _rewardOverlay.Visible = false;
        _resultOverlay.Visible = false;
        _startOverlay.Visible = false;
        _pileOverlay.Visible = true;
        _pileScroll.ScrollVertical = 0;
    }

    private void ShowCardTooltip(CardView view)
    {
        // Tooltips stay active while a slotted card is dragged, but not while a hand card is dragged.
        if (_inputLocked || (_dragging && _dragFromSlot < 0) || view.Def == null) return;
        ShowTooltip(view.Def, GlobalCardRect(view));
    }

    private static Rect2 GlobalCardRect(CardView view)
    {
        Transform2D xf = view.GetGlobalTransform();
        Vector2 a = xf * Vector2.Zero;
        Vector2 b = xf * new Vector2(view.Size.X, 0f);
        Vector2 c = xf * new Vector2(0f, view.Size.Y);
        Vector2 d = xf * new Vector2(view.Size.X, view.Size.Y);
        float minX = Mathf.Min(Mathf.Min(a.X, b.X), Mathf.Min(c.X, d.X));
        float maxX = Mathf.Max(Mathf.Max(a.X, b.X), Mathf.Max(c.X, d.X));
        float minY = Mathf.Min(Mathf.Min(a.Y, b.Y), Mathf.Min(c.Y, d.Y));
        float maxY = Mathf.Max(Mathf.Max(a.Y, b.Y), Mathf.Max(c.Y, d.Y));
        return new Rect2(minX, minY, maxX - minX, maxY - minY);
    }

    private Vector2 PlaceTooltip(Rect2 anchor, Vector2 size)
    {
        Vector2 screen = GetViewportRect().Size;
        if (screen.X <= 0 || screen.Y <= 0) screen = new Vector2(1280, 720);
        float gap = (float)Anim.TooltipGap;
        float margin = (float)Anim.TooltipScreenMargin;
        float maxX = Mathf.Max(margin, screen.X - margin - size.X);
        float maxY = Mathf.Max(margin, screen.Y - margin - size.Y);

        // Prefer the right side of the card, then the left side. Keep the tooltip fully off the card.
        float rightX = anchor.Position.X + anchor.Size.X + gap;
        float leftX = anchor.Position.X - gap - size.X;
        float x;
        if (rightX + size.X <= screen.X - margin)
        {
            x = Mathf.Min(rightX, maxX);
        }
        else if (leftX >= margin)
        {
            x = Mathf.Max(leftX, margin);
        }
        else
        {
            float rightRoom = screen.X - margin - (anchor.Position.X + anchor.Size.X + gap);
            float leftRoom = anchor.Position.X - gap - margin;
            x = rightRoom >= leftRoom ? Mathf.Min(rightX, maxX) : Mathf.Max(leftX, margin);
        }

        // Shift up or down so the tooltip fits on screen.
        float y = anchor.Position.Y + (anchor.Size.Y - size.Y) * 0.5f;
        if (y + size.Y > screen.Y - margin) y = screen.Y - margin - size.Y;
        if (y < margin) y = margin;
        y = Mathf.Clamp(y, margin, maxY);
        return new Vector2(x, y);
    }

    private void ShowTooltip(CardDef def, Rect2 anchor)
    {
        ClearChildren(_tooltipBox);

        string rarity = def.Rarity ?? "";
        string footer = string.IsNullOrWhiteSpace(rarity) ? "" : _cardText.Rarity(def);
        _tooltip.Configure(TooltipStyle.OutlineColor(rarity), footer, TooltipStyle.FooterColor(rarity), _tooltipBoldFont);

        // Title: centered, uppercase, bold serif.
        var title = new Label
        {
            Text = _cardText.Name(def).ToUpperInvariant(),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(TooltipStyle.ContentWidth, 0),
            MouseFilter = MouseFilterEnum.Ignore
        };
        title.AddThemeFontOverride("font", _tooltipTitleFont);
        title.AddThemeFontSizeOverride("font_size", TooltipStyle.TitleFontSize);
        title.AddThemeColorOverride("font_color", TooltipStyle.TitleColor);
        _tooltipBox.AddChild(title);

        // One colored banner per effect step.
        foreach (var step in def.Steps)
        {
            var banner = new EffectBanner();
            _tooltipBox.AddChild(banner);
            banner.Configure(step, def.TargetRule, _cardText.StepText(step), _tooltipBodyFont, _tooltipBoldFont);
        }

        // Secondary grey text: short main notes (heal) and the target rule. Reminder text lives in the side panel.
        var secondary = new List<string>();
        string mainNote = _cardText.MainNote(def);
        if (!string.IsNullOrEmpty(mainNote)) secondary.Add(mainNote);
        string targetLine = _cardText.TargetLine(def);
        if (!string.IsNullOrEmpty(targetLine)) secondary.Add(targetLine);
        if (secondary.Count > 0)
        {
            if (def.Steps.Count > 0)
                _tooltipBox.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2), MouseFilter = MouseFilterEnum.Ignore });
            var secondaryText = new TooltipText { MouseFilter = MouseFilterEnum.Ignore };
            _tooltipBox.AddChild(secondaryText);
            secondaryText.Configure(string.Join("\n", secondary), TooltipStyle.ContentWidth, TooltipStyle.SecondaryFontSize,
                TooltipStyle.SecondaryTextColor, boldKeywords: false, _tooltipBodyFont, _tooltipBoldFont);
        }

        _tooltip.Visible = true;
        _tooltip.ResetSize();
        Vector2 size = _tooltip.GetCombinedMinimumSize();
        _tooltip.Size = size;

        // Side panel: one reminder entry per glossary item, with dividers between entries.
        var reminders = _cardText.ReminderEntries(def);
        if (reminders.Count > 0)
        {
            ClearChildren(_tooltipExtraBox);
            _tooltipExtra.Configure(TooltipStyle.OutlineColor(rarity), "", TooltipStyle.FooterColor(rarity), _tooltipBoldFont);
            for (int i = 0; i < reminders.Count; i++)
            {
                if (i > 0)
                {
                    _tooltipExtraBox.AddChild(new TooltipDivider
                    {
                        CustomMinimumSize = new Vector2(TooltipStyle.ExtraContentWidth, TooltipStyle.ReminderDividerHeight)
                    });
                }
                string? iconName = CardText.ReminderIcon(reminders[i].Term);
                if (iconName == null)
                {
                    var entry = new TooltipText { MouseFilter = MouseFilterEnum.Ignore };
                    _tooltipExtraBox.AddChild(entry);
                    entry.Configure(reminders[i].Text, TooltipStyle.ExtraContentWidth, TooltipStyle.BannerFontSize,
                        TooltipStyle.BannerTextColor, boldKeywords: true, _tooltipBodyFont, _tooltipBoldFont);
                }
                else
                {
                    var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
                    row.AddThemeConstantOverride("separation", (int)TooltipStyle.ReminderIconGap);
                    var icon = new BannerIcon
                    {
                        CustomMinimumSize = new Vector2(TooltipStyle.ReminderIconTileSize, TooltipStyle.ReminderIconTileSize),
                        SizeFlagsVertical = SizeFlags.ShrinkBegin,
                        MouseFilter = MouseFilterEnum.Ignore
                    };
                    icon.Setup(IconLibrary.Get(iconName), TooltipStyle.ReminderIconTileColor(reminders[i].Term), TooltipStyle.ReminderIconGlyphInset);
                    row.AddChild(icon);
                    var entry = new TooltipText { MouseFilter = MouseFilterEnum.Ignore };
                    row.AddChild(entry);
                    entry.Configure(reminders[i].Text, TooltipStyle.ReminderTextWidth, TooltipStyle.BannerFontSize,
                        TooltipStyle.BannerTextColor, boldKeywords: true, _tooltipBodyFont, _tooltipBoldFont);
                    _tooltipExtraBox.AddChild(row);
                }
            }
            _tooltipExtra.Visible = true;
            _tooltipExtra.ResetSize();
            Vector2 extraSize = _tooltipExtra.GetCombinedMinimumSize();
            _tooltipExtra.Size = extraSize;
            _tooltip.Position = PlaceTooltipPair(anchor, size, extraSize, out Vector2 extraPos);
            _tooltipExtra.Position = extraPos;
            _tooltipExtra.QueueRedraw();
        }
        else
        {
            _tooltipExtra.Visible = false;
            _tooltip.Position = PlaceTooltipPair(anchor, size, null, out _);
        }
        _tooltip.QueueRedraw();
    }

    /// <summary>
    /// Places the main tooltip centered above the card when it fits, else below the card, else beside it.
    /// The side reminder panel sits next to the main tooltip, still on screen and off the hovered card.
    /// </summary>
    private Vector2 PlaceTooltipPair(Rect2 anchor, Vector2 size, Vector2? sideSize, out Vector2 extraPos)
    {
        Vector2 screen = GetViewportRect().Size;
        if (screen.X <= 0 || screen.Y <= 0) screen = new Vector2(1280, 720);
        float gap = (float)Anim.TooltipGap;
        float margin = (float)Anim.TooltipScreenMargin;
        bool hasSide = sideSize.HasValue;
        Vector2 side = sideSize ?? Vector2.Zero;
        float pairHeight = Mathf.Max(size.Y, hasSide ? side.Y : 0f);

        // Center the main tooltip above the card. Shift sideways only if it would leave the screen.
        float maxMainX = Mathf.Max(margin, screen.X - margin - size.X);
        float mainX = Mathf.Clamp(anchor.Position.X + (anchor.Size.X - size.X) * 0.5f, margin, maxMainX);

        float aboveY = anchor.Position.Y - gap - pairHeight;
        float belowY = anchor.Position.Y + anchor.Size.Y + gap;
        float mainY;
        float sideY;
        if (aboveY >= margin)
        {
            // Above the card: align the bottoms of both panels to the card's top edge, so the hand row stays clear.
            float bottom = anchor.Position.Y - gap;
            mainY = bottom - size.Y;
            sideY = bottom - side.Y;
        }
        else if (belowY + pairHeight <= screen.Y - margin)
        {
            // No room above: place the pair below the card.
            mainY = belowY;
            sideY = belowY;
        }
        else
        {
            // No room above or below: place the pair beside the card.
            return PlaceTooltipBeside(anchor, size, sideSize, out extraPos);
        }

        if (hasSide)
        {
            // Side panel next to the main tooltip: right first, then left.
            float rightX = mainX + size.X + gap;
            float leftX = mainX - gap - side.X;
            float maxSideX = Mathf.Max(margin, screen.X - margin - side.X);
            float sideX;
            if (rightX + side.X <= screen.X - margin) sideX = rightX;
            else if (leftX >= margin) sideX = leftX;
            else sideX = Mathf.Clamp(rightX, margin, maxSideX);
            sideY = Mathf.Clamp(sideY, margin, Mathf.Max(margin, screen.Y - margin - side.Y));
            extraPos = new Vector2(sideX, sideY);
        }
        else
        {
            extraPos = Vector2.Zero;
        }
        return new Vector2(mainX, mainY);
    }

    /// <summary>Fallback when the pair fits neither above nor below the card: place it beside the card.</summary>
    private Vector2 PlaceTooltipBeside(Rect2 anchor, Vector2 size, Vector2? sideSize, out Vector2 extraPos)
    {
        if (!sideSize.HasValue)
        {
            extraPos = Vector2.Zero;
            return PlaceTooltip(anchor, size);
        }
        Vector2 side = sideSize.Value;
        Vector2 screen = GetViewportRect().Size;
        if (screen.X <= 0 || screen.Y <= 0) screen = new Vector2(1280, 720);
        float gap = (float)Anim.TooltipGap;
        float margin = (float)Anim.TooltipScreenMargin;
        float maxY = Mathf.Max(margin, screen.Y - margin - size.Y);

        float y = anchor.Position.Y + (anchor.Size.Y - size.Y) * 0.5f;
        if (y + size.Y > screen.Y - margin) y = screen.Y - margin - size.Y;
        if (y < margin) y = margin;
        y = Mathf.Clamp(y, margin, maxY);

        float rightStart = anchor.Position.X + anchor.Size.X + gap;
        float leftEnd = anchor.Position.X - gap;
        bool fitsRight = rightStart + size.X + gap + side.X <= screen.X - margin;
        bool fitsLeft = leftEnd - size.X - gap - side.X >= margin;

        if (fitsRight || fitsLeft)
        {
            float mainX = fitsRight ? rightStart : leftEnd - size.X;
            float sideX = fitsRight ? mainX + size.X + gap : mainX - gap - side.X;
            float sideY = Mathf.Clamp(y, margin, Mathf.Max(margin, screen.Y - margin - side.Y));
            extraPos = new Vector2(sideX, sideY);
            return new Vector2(mainX, y);
        }

        Vector2 mainPos = PlaceTooltip(anchor, size);
        float stackX = Mathf.Clamp(mainPos.X, margin, Mathf.Max(margin, screen.X - margin - side.X));
        float belowY = mainPos.Y + size.Y + gap;
        float aboveY = mainPos.Y - gap - side.Y;
        float stackY;
        if (belowY + side.Y <= screen.Y - margin) stackY = belowY;
        else if (aboveY >= margin) stackY = aboveY;
        else stackY = Mathf.Clamp(mainPos.Y, margin, Mathf.Max(margin, screen.Y - margin - side.Y));
        extraPos = new Vector2(stackX, stackY);
        return mainPos;
    }

    private void HideTooltip()
    {
        _tooltip.Visible = false;
        _tooltipExtra.Visible = false;
    }

    private void HideTooltipsOnly()
    {
        HideTooltip();
    }

    // ------------------------------------------------------------------ refresh

    private void Refresh()
    {
        ResetGuardForStableState();
        HideTooltip();
        ClearLiftImmediate();
        if (_state == null) return;
        var player = _engine.Player(_state);
        if (player == null) return;

        SyncBoard(_state, animate: false);
        SetCardHoverEnabled(!_inputLocked && !_dragging);
        _statusLabel.Text = _state.Phase switch
        {
            Phases.Player => _loc.T("ui.drag_hint"),
            Phases.Won => _loc.T("ui.status_phase_won"),
            Phases.Lost => _loc.T("ui.status_phase_lost"),
            _ => ""
        };
    }

    /// <summary>Draws a state (real or animation snapshot) into the HUD, slots, hand and room.</summary>
    private void SyncBoard(GameState state, bool animate)
    {
        var player = _engine.Player(state);
        if (player == null) return;

        _hudLabel.Text = $"{_loc.T("ui.turn", state.Turn.ToString())}     {_loc.T("ui.hp", player.Hp, player.MaxHp)}     {_loc.T("ui.xp", player.Xp)}";
        _drawBtn.Text = _loc.T("ui.draw_pile", player.DrawPile.Count.ToString());
        _discardBtn.Text = _loc.T("ui.discard_pile", player.Discard.Count.ToString());
        UpdateButtons(state);

        for (int i = 0; i < 4 && i < player.Slots.Count; i++)
        {
            var slot = player.Slots[i];
            CardDef? def = slot.Card != null ? _data.Card(slot.Card) : null;
            _slotViews[i].SetData(slot.Card?.Uid, def, slot.Enhancement, slot.Charges, ShowCardTooltip, _ => HideTooltip());
        }

        SyncHand(state, animate);
        _room.Sync(state, _data, _loc, animate);
    }

    private void SyncHand(GameState state, bool animate)
    {
        var player = _engine.Player(state);
        if (player == null) return;
        var hand = player.Hand;
        var alive = new HashSet<int>(hand.Select(c => c.Uid));

        foreach (var uid in _handViews.Keys.ToList())
        {
            if (alive.Contains(uid)) continue;
            var view = _handViews[uid];
            _handViews.Remove(uid);
            KillHandTween(uid);
            if (!GodotObject.IsInstanceValid(view)) continue;
            if (animate)
            {
                var tween = view.CreateTween();
                tween.SetParallel(true);
                tween.TweenProperty(view, "position", view.Position + new Vector2(0, 80), Anim.HandDiscard).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
                tween.TweenProperty(view, "modulate", new Color(1, 1, 1, 0f), Anim.HandDiscard);
                tween.Finished += () =>
                {
                    if (GodotObject.IsInstanceValid(view)) view.QueueFree();
                };
            }
            else
            {
                view.QueueFree();
            }
        }

        int n = hand.Count;
        for (int i = 0; i < n; i++)
        {
            var inst = hand[i];
            bool created = false;
            if (!_handViews.TryGetValue(inst.Uid, out var view))
            {
                view = new CardView();
                _handArea.AddChild(view);
                view.Setup(_data.Card(inst), _cardText, compact: false);
                view.Size = CardView.FullSize;
                view.PivotOffset = CardView.FullSize * 0.5f;
                int uid = inst.Uid;
                view.HoverEffects = !_inputLocked && !_dragging;
                view.Hovered += ShowCardTooltip;
                view.Unhovered += _ => HideTooltip();
                view.GuiInput += ev => OnHandCardInput(view, uid, ev);
                _handViews[uid] = view;
                created = true;
            }
            if (_dragging && inst.Uid == _dragUid)
            {
                view.Visible = false;
                continue;
            }
            view.Visible = true;
            view.Modulate = Colors.White;
            view.Rotation = 0f;
            view.Scale = Vector2.One;
            Vector2 target = HandSlotPos(i, n);
            // New views appear directly at their slot; existing views slide to it.
            if (animate && !created && view.Position.DistanceTo(target) > 0.5f)
            {
                TweenHandView(inst.Uid, view, target);
            }
            else
            {
                KillHandTween(inst.Uid);
                view.Position = target;
            }
        }
    }
}
