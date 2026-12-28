using System.Globalization;
using Cardomancer.Core;
using Cardomancer.Game;
using Godot;

namespace Cardomancer.Tools;

/// <summary>Runnable level-builder tool scene. Builds its own UI in code so the .tscn stays small.</summary>
public partial class LevelBuilder : Control
{
    private enum BuilderMode
    {
        Segment,
        Level
    }

    private const string SegmentFolder = "res://segments";
    private const string LevelPath = "res://levels/test_level.json";
    private const string TemplatePath = "res://tools/level_builder/SegmentTemplate.tscn";

    private static readonly Color TextColor = new("#e6edf5");
    private static readonly Color MutedColor = new("#9aa7b8");
    private static readonly Color GoldColor = new("#e0b341");
    private static readonly Color GoodColor = new("#6fdc9a");
    private static readonly Color BadColor = new("#ff7b72");
    private static readonly Color PanelColor = new("#121a27");
    private static readonly Color PanelEdge = new("#26364d");

    private static readonly string[] RoomTypeLabels =
    {
        "Combat Inside", "Combat Outside", "Treasure", "Transition In -> Out", "Transition Out -> In", "Boss"
    };

    private static readonly string[] MarkerKeyHints = { "Q", "W", "E", "R" };
    private static readonly string[] PreferredMarkers = { "ghoul", "archer", "charger", "hooker" };

    private GameData? _data;
    private int _bandHeight = 6;
    private int _viewWidth = 6;
    private readonly List<string> _enemyTemplates = new();

    private readonly Dictionary<string, SegmentDef> _segments = new(StringComparer.Ordinal);
    private readonly List<string> _catalogProblems = new();
    private readonly List<string> _dataProblems = new();
    private readonly List<string> _parseProblems = new();
    private readonly List<string> _markerPalette = new();

    private BuilderMode _mode = BuilderMode.Segment;
    private Label _statusLabel = null!;
    private Button _segmentModeButton = null!;
    private Button _levelModeButton = null!;
    private Control _segmentTab = null!;
    private Control _levelTab = null!;

    private SegmentGridCanvas _grid = null!;
    private ScrollContainer _gridScroll = null!;
    private HFlowContainer _paletteFlow = null!;
    private readonly Dictionary<string, Button> _toolButtons = new(StringComparer.Ordinal);

    private OptionButton _segmentPicker = null!;
    private LineEdit _segmentIdEdit = null!;
    private OptionButton _roomTypePicker = null!;
    private Label _themeLabel = null!;
    private Label _widthLabel = null!;
    private Label _shiftLabel = null!;
    private Label _segmentCheckLabel = null!;

    private LevelPreviewCanvas _preview = null!;
    private Label _previewTitle = null!;
    private Label _previewSummary = null!;
    private Label _layoutCheckLabel = null!;

    private ScrollContainer _slotScroll = null!;
    private VBoxContainer _slotList = null!;
    private Button _removeSlotButton = null!;
    private Button _upSlotButton = null!;
    private Button _downSlotButton = null!;
    private Button _rerollButton = null!;
    private OptionButton _slotTypePicker = null!;
    private OptionButton _slotSegmentPicker = null!;
    private CheckBox _slotFixedCheck = null!;
    private LineEdit _slotSeedEdit = null!;
    private SpinBox _slotShiftSpin = null!;
    private SpinBox _slotPaddingSpin = null!;
    private Label _slotEditorHint = null!;
    private readonly List<string> _slotSegmentPaths = new();

    private SegmentDef _editing = SegmentDef.CreateRoom("new_segment", RoomTypes.CombatInside);
    private string? _currentSegmentPath;
    private Tile[][] _tiles = System.Array.Empty<Tile[]>();
    private readonly List<MarkerDef> _markers = new();
    private int[] _entryRows = System.Array.Empty<int>();
    private int[] _exitRows = System.Array.Empty<int>();
    private string _activeTool = "tool:floor";

    private LevelDef _level = new() { Id = "test_level" };
    private string _levelLoadProblem = "";
    private int _selectedSlot = -1;
    private bool _suppress;

    public override void _Ready()
    {
        GetWindow().Title = "Cardomancer Level Builder";
        LoadGameData();
        LoadLevelFile();
        BuildUi();
        ReloadCatalog();
        if (SortedSegmentPaths().Count > 0) SelectSegment(SortedSegmentPaths()[0]);
        else StartNewSegment();
        RebuildPalette();
        SetMode(BuilderMode.Segment, announce: true);
    }

    // ------------------------------------------------------------------ startup data

    private void LoadGameData()
    {
        try
        {
            string balance = Godot.FileAccess.GetFileAsString("res://data/balance.json");
            string cards = Godot.FileAccess.GetFileAsString("res://data/cards.json");
            _data = GameData.Load(balance, cards);
            _bandHeight = _data.Balance.GridHeight;
            _viewWidth = LevelRules.DefaultViewColumns;
            _enemyTemplates.Clear();
            _enemyTemplates.AddRange(_data.CardsFile.EnemyTemplates.Keys.OrderBy(k => k, StringComparer.Ordinal));
        }
        catch (System.Exception ex)
        {
            _dataProblems.Add("Could not load data/cards.json or balance.json: " + ex.Message);
        }
    }

    private void LoadLevelFile()
    {
        string fullPath = ProjectSettings.GlobalizePath(LevelPath);
        if (!System.IO.File.Exists(fullPath))
        {
            _level = new LevelDef { Id = "test_level" };
            _selectedSlot = -1;
            return;
        }
        try
        {
            _level = LevelFiles.Parse(System.IO.File.ReadAllText(fullPath));
            if (string.IsNullOrWhiteSpace(_level.Id)) _level.Id = "test_level";
            _selectedSlot = _level.Slots.Count > 0 ? 0 : -1;
        }
        catch (System.Exception ex)
        {
            _levelLoadProblem = "Level file could not be read: " + ex.Message;
            _level = new LevelDef { Id = "test_level" };
            _selectedSlot = -1;
        }
    }

    private IReadOnlyCollection<string> EnemyTemplateNames() => _enemyTemplates;

    private void ReloadCatalog()
    {
        _segments.Clear();
        _catalogProblems.Clear();
        if (!DirAccess.DirExistsAbsolute(SegmentFolder)) return;
        using var dir = DirAccess.Open(SegmentFolder);
        if (dir == null) return;
        foreach (string file in dir.GetFiles())
        {
            if (!file.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase)) continue;
            string path = $"{SegmentFolder}/{file}";
            try
            {
                PackedScene? packed = ResourceLoader.Load<PackedScene>(path, "", ResourceLoader.CacheMode.Ignore);
                if (packed == null)
                {
                    _catalogProblems.Add($"{file}: could not be loaded as a scene.");
                    continue;
                }
                Node instance = packed.Instantiate();
                if (instance is SegmentScene segment)
                {
                    _segments[path] = CloneDef(segment.ToDef());
                }
                else
                {
                    _catalogProblems.Add($"{file}: root is not a SegmentScene (found {instance.GetType().Name}).");
                }
                instance.Free();
            }
            catch (System.Exception ex)
            {
                _catalogProblems.Add($"{file}: {ex.Message}");
            }
        }
    }

    private static SegmentDef CloneDef(SegmentDef def)
    {
        return new SegmentDef
        {
            Id = def.Id,
            RoomType = def.RoomType,
            Theme = def.Theme,
            EntryRows = (int[])def.EntryRows.Clone(),
            ExitRows = (int[])def.ExitRows.Clone(),
            Columns = (string[])def.Columns.Clone(),
            Markers = (string[])def.Markers.Clone()
        };
    }

    private List<string> SortedSegmentPaths() => _segments.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList();

    // ------------------------------------------------------------------ UI construction

    private void BuildUi()
    {
        AddRect(this, 0, 0, 1280, 720, new Color("#0b1018"));
        BuildTopBar();
        BuildSegmentTab();
        BuildLevelTab();
    }

    private void BuildTopBar()
    {
        AddRect(this, 0, 0, 1280, 48, new Color("#121a27"));
        AddRect(this, 0, 48, 1280, 2, new Color("#2c3a52"));
        Label title = MakeLabel("CARDOMANCER LEVEL BUILDER", 19, GoldColor);
        Place(title, 14, 10, 330, 28);
        AddChild(title);

        _segmentModeButton = MakeButton("1  SEGMENT EDITOR", 15);
        Place(_segmentModeButton, 358, 7, 196, 34);
        _segmentModeButton.Pressed += () => SetMode(BuilderMode.Segment, announce: true);
        AddChild(_segmentModeButton);

        _levelModeButton = MakeButton("2  LEVEL EDITOR", 15);
        Place(_levelModeButton, 562, 7, 186, 34);
        _levelModeButton.Pressed += () => SetMode(BuilderMode.Level, announce: true);
        AddChild(_levelModeButton);

        _statusLabel = MakeLabel("", 13, MutedColor, wrap: true);
        Place(_statusLabel, 760, 4, 508, 40);
        AddChild(_statusLabel);
    }

    private void BuildSegmentTab()
    {
        _segmentTab = new Control { Position = new Vector2(0, 52), Size = new Vector2(1280, 668) };
        AddChild(_segmentTab);

        AddRect(_segmentTab, 12, 8, 760, 392, new Color("#0d141f"));
        AddRect(_segmentTab, 12, 448, 760, 212, PanelColor);
        AddRect(_segmentTab, 784, 8, 484, 652, PanelColor);

        _grid = new SegmentGridCanvas();
        _grid.CellPainted += OnCellPainted;
        _gridScroll = new ScrollContainer
        {
            Position = new Vector2(12, 8),
            Size = new Vector2(760, 392),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        _gridScroll.AddChild(_grid);
        _segmentTab.AddChild(_gridScroll);

        Label help = MakeLabel(
            "Left-click = paint / drag.  Right-click = erase tile and marker.\n" +
            "Keys: 1 Floor  2 Wall  3 Erase  4 Raise  5 Lower  6 Entry row  7 Exit row  Q/W/E/R markers  T Chest  Esc Floor",
            12, MutedColor, wrap: true);
        Place(help, 12, 402, 760, 42);
        _segmentTab.AddChild(help);

        Label paletteTitle = MakeLabel("BRUSHES AND MARKERS", 13, GoldColor);
        Place(paletteTitle, 24, 455, 400, 20);
        _segmentTab.AddChild(paletteTitle);

        _paletteFlow = new HFlowContainer { Position = new Vector2(24, 480), Size = new Vector2(736, 172) };
        _paletteFlow.AddThemeConstantOverride("h_separation", 8);
        _paletteFlow.AddThemeConstantOverride("v_separation", 8);
        _segmentTab.AddChild(_paletteFlow);

        BuildSegmentPanel();
    }

    private void BuildSegmentPanel()
    {
        float x0 = 796;
        Label header = MakeLabel("SEGMENT", 16, GoldColor);
        Place(header, x0, 16, 460, 22);
        _segmentTab.AddChild(header);

        Label fileLabel = MakeLabel("Segment file", 12, MutedColor);
        Place(fileLabel, x0, 42, 460, 18);
        _segmentTab.AddChild(fileLabel);

        _segmentPicker = new OptionButton();
        SetupOptionButton(_segmentPicker, 13);
        Place(_segmentPicker, x0, 60, 460, 32);
        _segmentPicker.ItemSelected += OnSegmentPicked;
        _segmentTab.AddChild(_segmentPicker);

        Button newButton = MakeButton("New Segment", 13);
        Place(newButton, x0, 100, 140, 32);
        newButton.Pressed += StartNewSegment;
        _segmentTab.AddChild(newButton);

        Button saveButton = MakeButton("Save Segment", 13);
        Place(saveButton, x0 + 150, 100, 160, 32);
        saveButton.Pressed += SaveSegment;
        _segmentTab.AddChild(saveButton);

        Label idLabel = MakeLabel("Segment id (also the file name)", 12, MutedColor);
        Place(idLabel, x0, 142, 460, 18);
        _segmentTab.AddChild(idLabel);

        _segmentIdEdit = new LineEdit { PlaceholderText = "lowercase_id", MaxLength = 64 };
        StyleLineEdit(_segmentIdEdit);
        Place(_segmentIdEdit, x0, 160, 460, 30);
        _segmentIdEdit.TextChanged += OnSegmentIdChanged;
        _segmentTab.AddChild(_segmentIdEdit);

        Label typeLabel = MakeLabel("Room type", 12, MutedColor);
        Place(typeLabel, x0, 198, 200, 18);
        _segmentTab.AddChild(typeLabel);

        _themeLabel = MakeLabel("Theme: Inside", 12, MutedColor);
        _themeLabel.HorizontalAlignment = HorizontalAlignment.Right;
        Place(_themeLabel, x0 + 280, 198, 180, 18);
        _segmentTab.AddChild(_themeLabel);

        _roomTypePicker = new OptionButton();
        SetupOptionButton(_roomTypePicker, 13);
        Place(_roomTypePicker, x0, 216, 460, 32);
        for (int i = 0; i < RoomTypeValues.Length; i++) _roomTypePicker.AddItem(RoomTypeLabels[i], i);
        _roomTypePicker.ItemSelected += OnRoomTypePicked;
        _segmentTab.AddChild(_roomTypePicker);

        Button addColumn = MakeButton("Add Column", 13);
        Place(addColumn, x0, 256, 150, 32);
        addColumn.Pressed += AddColumn;
        _segmentTab.AddChild(addColumn);

        Button removeColumn = MakeButton("Remove Last Column", 13);
        Place(removeColumn, x0 + 160, 256, 190, 32);
        removeColumn.Pressed += RemoveLastColumn;
        _segmentTab.AddChild(removeColumn);

        _widthLabel = MakeLabel("", 11, MutedColor);
        _widthLabel.HorizontalAlignment = HorizontalAlignment.Right;
        Place(_widthLabel, x0 + 350, 262, 110, 20);
        _segmentTab.AddChild(_widthLabel);

        _shiftLabel = MakeLabel("", 12, MutedColor);
        Place(_shiftLabel, x0, 294, 460, 20);
        _segmentTab.AddChild(_shiftLabel);

        _segmentCheckLabel = MakeLabel("", 12, TextColor, wrap: true);
        _segmentCheckLabel.VerticalAlignment = VerticalAlignment.Top;
        Place(_segmentCheckLabel, x0, 320, 460, 254);
        _segmentTab.AddChild(_segmentCheckLabel);

        Label footer = MakeLabel("Save writes res://segments/<id>.tscn. Existing Visuals and Decorations children are kept. New segments get empty ones.", 11, MutedColor, wrap: true);
        Place(footer, x0, 590, 460, 40);
        _segmentTab.AddChild(footer);
    }

    private static string[] RoomTypeValues => RoomTypes.All;

    private void BuildLevelTab()
    {
        _levelTab = new Control { Position = new Vector2(0, 52), Size = new Vector2(1280, 668) };
        AddChild(_levelTab);
        _levelTab.Visible = false;

        AddRect(_levelTab, 12, 8, 760, 652, new Color("#0d141f"));
        AddRect(_levelTab, 784, 8, 484, 652, PanelColor);

        _previewTitle = MakeLabel("LEVEL PREVIEW (read-only)", 17, GoldColor);
        Place(_previewTitle, 24, 16, 736, 24);
        _levelTab.AddChild(_previewTitle);

        _previewSummary = MakeLabel("", 12, MutedColor);
        Place(_previewSummary, 24, 42, 736, 20);
        _levelTab.AddChild(_previewSummary);

        _preview = new LevelPreviewCanvas { Position = new Vector2(24, 68), Size = new Vector2(736, 438) };
        _preview.MouseFilter = MouseFilterEnum.Ignore;
        _levelTab.AddChild(_preview);

        Label legend = MakeLabel(
            "Legend: floor blue, wall grey, raised tiles lighter blocks (number = height), filler gold, IN green, OUT orange, red box = slot error, blue dot = player start. Markers: red = enemy, gold = chest (letter = marker name).",
            11, MutedColor, wrap: true);
        Place(legend, 24, 512, 736, 44);
        _levelTab.AddChild(legend);

        _layoutErrorScroll = new ScrollContainer
        {
            Position = new Vector2(24, 562),
            Size = new Vector2(736, 86),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        _layoutCheckLabel = MakeLabel("", 12, GoodColor, wrap: true);
        _layoutCheckLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _layoutErrorScroll.AddChild(_layoutCheckLabel);
        _levelTab.AddChild(_layoutErrorScroll);

        BuildLevelPanel();
    }

    private ScrollContainer _layoutErrorScroll = null!;
    private void BuildLevelPanel()
    {
        float x0 = 796;
        Label header = MakeLabel("LEVEL SLOTS", 16, GoldColor);
        Place(header, x0, 16, 460, 22);
        _levelTab.AddChild(header);

        Button addSlot = MakeButton("Add Slot", 12);
        Place(addSlot, x0, 42, 104, 30);
        addSlot.Pressed += AddSlot;
        _levelTab.AddChild(addSlot);

        _removeSlotButton = MakeButton("Remove", 12);
        Place(_removeSlotButton, x0 + 110, 42, 104, 30);
        _removeSlotButton.Pressed += RemoveSelectedSlot;
        _levelTab.AddChild(_removeSlotButton);

        _upSlotButton = MakeButton("Up", 12);
        Place(_upSlotButton, x0 + 220, 42, 76, 30);
        _upSlotButton.Pressed += () => MoveSelectedSlot(-1);
        _levelTab.AddChild(_upSlotButton);

        _downSlotButton = MakeButton("Down", 12);
        Place(_downSlotButton, x0 + 300, 42, 76, 30);
        _downSlotButton.Pressed += () => MoveSelectedSlot(1);
        _levelTab.AddChild(_downSlotButton);

        _slotScroll = new ScrollContainer
        {
            Position = new Vector2(x0, 82),
            Size = new Vector2(460, 186),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        _slotList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _slotList.AddThemeConstantOverride("separation", 4);
        _slotScroll.AddChild(_slotList);
        _levelTab.AddChild(_slotScroll);

        Label selectedLabel = MakeLabel("SELECTED SLOT", 14, GoldColor);
        Place(selectedLabel, x0, 276, 124, 20);
        _levelTab.AddChild(selectedLabel);

        _slotEditorHint = MakeLabel("", 11, MutedColor);
        Place(_slotEditorHint, x0 + 130, 277, 330, 18);
        _levelTab.AddChild(_slotEditorHint);

        Label slotTypeLabel = MakeLabel("Room type", 12, MutedColor);
        Place(slotTypeLabel, x0, 304, 220, 18);
        _levelTab.AddChild(slotTypeLabel);

        _slotTypePicker = new OptionButton();
        SetupOptionButton(_slotTypePicker, 13);
        Place(_slotTypePicker, x0, 322, 220, 32);
        for (int i = 0; i < RoomTypeValues.Length; i++) _slotTypePicker.AddItem(RoomTypeLabels[i], i);
        _slotTypePicker.ItemSelected += OnSlotTypePicked;
        _levelTab.AddChild(_slotTypePicker);

        Label slotSegmentLabel = MakeLabel("Segment", 12, MutedColor);
        Place(slotSegmentLabel, x0 + 236, 304, 224, 18);
        _levelTab.AddChild(slotSegmentLabel);

        _slotSegmentPicker = new OptionButton();
        SetupOptionButton(_slotSegmentPicker, 12);
        Place(_slotSegmentPicker, x0 + 236, 322, 224, 32);
        _slotSegmentPicker.ItemSelected += OnSlotSegmentPicked;
        _levelTab.AddChild(_slotSegmentPicker);

        _slotFixedCheck = new CheckBox { Text = "Fixed" };
        _slotFixedCheck.AddThemeFontSizeOverride("font_size", 13);
        _slotFixedCheck.AddThemeColorOverride("font_color", TextColor);
        _slotFixedCheck.AddThemeColorOverride("font_pressed_color", TextColor);
        _slotFixedCheck.AddThemeColorOverride("font_hover_color", TextColor);
        _slotFixedCheck.AddThemeColorOverride("font_hover_pressed_color", TextColor);
        _slotFixedCheck.FocusMode = FocusModeEnum.None;
        Place(_slotFixedCheck, x0, 362, 88, 28);
        _slotFixedCheck.Toggled += OnFixedToggled;
        _levelTab.AddChild(_slotFixedCheck);

        Label fixedHint = MakeLabel("Fixed: pick this exact scene (seed ignored).\nRandom: pick from room type + seed.", 11, MutedColor, wrap: true);
        Place(fixedHint, x0 + 92, 360, 368, 38);
        _levelTab.AddChild(fixedHint);

        Label seedLabel = MakeLabel("Seed", 12, MutedColor);
        Place(seedLabel, x0, 408, 42, 20);
        _levelTab.AddChild(seedLabel);

        _slotSeedEdit = new LineEdit { PlaceholderText = "0" };
        StyleLineEdit(_slotSeedEdit);
        Place(_slotSeedEdit, x0 + 46, 402, 176, 32);
        _slotSeedEdit.TextChanged += OnSeedTextChanged;
        _slotSeedEdit.TextSubmitted += _ => ApplySeedEdit();
        _slotSeedEdit.FocusExited += ApplySeedEdit;
        _levelTab.AddChild(_slotSeedEdit);

        _rerollButton = MakeButton("Reroll", 13);
        Place(_rerollButton, x0 + 236, 402, 100, 32);
        _rerollButton.Pressed += RerollSelectedSlot;
        _levelTab.AddChild(_rerollButton);

        Label shiftLabel = MakeLabel("Shift (rows, -6..6)", 12, MutedColor);
        Place(shiftLabel, x0, 444, 180, 18);
        _levelTab.AddChild(shiftLabel);

        Label paddingLabel = MakeLabel("Padding (columns)", 12, MutedColor);
        Place(paddingLabel, x0 + 220, 444, 200, 18);
        _levelTab.AddChild(paddingLabel);

        _slotShiftSpin = new SpinBox { MinValue = -_bandHeight, MaxValue = _bandHeight, Step = 1, AllowGreater = false, AllowLesser = false };
        Place(_slotShiftSpin, x0, 464, 150, 32);
        _slotShiftSpin.ValueChanged += OnShiftChanged;
        _levelTab.AddChild(_slotShiftSpin);

        _slotPaddingSpin = new SpinBox { MinValue = 0, MaxValue = 64, Step = 1, AllowGreater = false, AllowLesser = false };
        Place(_slotPaddingSpin, x0 + 220, 464, 150, 32);
        _slotPaddingSpin.ValueChanged += OnPaddingChanged;
        _levelTab.AddChild(_slotPaddingSpin);

        Label slotNote = MakeLabel("Shift moves the segment up or down inside rows 0..5. Padding is the filler width, used only when the seam rows do not meet (default 2).", 11, MutedColor, wrap: true);
        Place(slotNote, x0, 506, 460, 42);
        _levelTab.AddChild(slotNote);

        Button saveLevel = MakeButton("Save Level", 15);
        Place(saveLevel, x0, 606, 190, 36);
        saveLevel.Pressed += SaveLevel;
        _levelTab.AddChild(saveLevel);

        Label fileLabel = MakeLabel("Writes levels/test_level.json", 12, MutedColor);
        Place(fileLabel, x0 + 202, 612, 258, 24);
        _levelTab.AddChild(fileLabel);
    }

    private static ColorRect AddRect(Control parent, float x, float y, float width, float height, Color color)
    {
        var rect = new ColorRect { Color = color, Position = new Vector2(x, y), Size = new Vector2(width, height), MouseFilter = MouseFilterEnum.Ignore };
        parent.AddChild(rect);
        return rect;
    }

    private static void Place(Control control, float x, float y, float width, float height)
    {
        control.Position = new Vector2(x, y);
        control.Size = new Vector2(width, height);
    }

    private static Label MakeLabel(string text, int fontSize, Color color, bool wrap = false)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        if (wrap) label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return label;
    }

    private static Button MakeButton(string text, int fontSize)
    {
        var button = new Button { Text = text, ClipText = true, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", fontSize);
        button.AddThemeColorOverride("font_color", TextColor);
        button.AddThemeColorOverride("font_hover_color", TextColor);
        button.AddThemeColorOverride("font_pressed_color", TextColor);
        button.AddThemeColorOverride("font_disabled_color", new Color("#6f7f95"));
        button.AddThemeStyleboxOverride("normal", ButtonStyle(new Color("#223149"), new Color("#3f5878")));
        button.AddThemeStyleboxOverride("hover", ButtonStyle(new Color("#2d425f"), new Color("#5d7ca6")));
        button.AddThemeStyleboxOverride("pressed", ButtonStyle(new Color("#172130"), GoldColor));
        button.AddThemeStyleboxOverride("disabled", ButtonStyle(new Color("#182232"), new Color("#26364d")));
        button.AddThemeStyleboxOverride("focus", ButtonStyle(new Color("#223149"), GoldColor));
        return button;
    }

    private static void SetupOptionButton(OptionButton button, int fontSize)
    {
        button.ClipText = true;
        button.FocusMode = FocusModeEnum.None;
        button.AddThemeFontSizeOverride("font_size", fontSize);
        button.AddThemeColorOverride("font_color", TextColor);
        button.AddThemeColorOverride("font_hover_color", TextColor);
        button.AddThemeColorOverride("font_pressed_color", TextColor);
        button.AddThemeColorOverride("font_disabled_color", new Color("#6f7f95"));
        button.AddThemeStyleboxOverride("normal", ButtonStyle(new Color("#1a2638"), new Color("#3f5878")));
        button.AddThemeStyleboxOverride("hover", ButtonStyle(new Color("#24364f"), new Color("#5d7ca6")));
        button.AddThemeStyleboxOverride("pressed", ButtonStyle(new Color("#172130"), GoldColor));
        button.AddThemeStyleboxOverride("disabled", ButtonStyle(new Color("#182232"), new Color("#26364d")));
        button.AddThemeStyleboxOverride("focus", ButtonStyle(new Color("#1a2638"), GoldColor));
    }

    private static StyleBoxFlat ButtonStyle(Color background, Color border)
    {
        return new StyleBoxFlat
        {
            BgColor = background,
            BorderColor = border,
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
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

    private static void StyleLineEdit(LineEdit edit)
    {
        edit.AddThemeFontSizeOverride("font_size", 14);
        edit.AddThemeColorOverride("font_color", TextColor);
        edit.AddThemeColorOverride("font_placeholder_color", new Color("#5f7189"));
        edit.AddThemeStyleboxOverride("normal", ButtonStyle(new Color("#0e1622"), new Color("#33465f")));
        edit.AddThemeStyleboxOverride("focus", ButtonStyle(new Color("#0e1622"), GoldColor));
        edit.AddThemeStyleboxOverride("read_only", ButtonStyle(new Color("#131c29"), new Color("#26364d")));
    }

    // ------------------------------------------------------------------ mode and status

    private void SetMode(BuilderMode mode, bool announce)
    {
        _mode = mode;
        _segmentTab.Visible = mode == BuilderMode.Segment;
        _levelTab.Visible = mode == BuilderMode.Level;
        _segmentModeButton.Modulate = mode == BuilderMode.Segment ? new Color(1f, 0.9f, 0.62f) : Colors.White;
        _levelModeButton.Modulate = mode == BuilderMode.Level ? new Color(1f, 0.9f, 0.62f) : Colors.White;
        if (mode == BuilderMode.Level)
        {
            ReloadCatalog();
            RebuildPalette();
            RefreshSegmentPicker();
            RefreshLevelEditor();
            if (announce) SetStatus("Level editor: select a slot on the right. The preview on the left updates after every edit.");
        }
        else
        {
            RefreshSegmentEditor();
            if (announce) SetStatus("Segment editor: pick a segment or click New Segment. Choose a brush below the grid.");
        }
    }

    private void SetStatus(string text, bool error = false)
    {
        _statusLabel.Text = text;
        _statusLabel.AddThemeColorOverride("font_color", error ? BadColor : TextColor);
    }

    // ------------------------------------------------------------------ palette and tools

    private void RebuildPalette()
    {
        foreach (Node child in _paletteFlow.GetChildren())
        {
            _paletteFlow.RemoveChild(child);
            child.QueueFree();
        }
        _toolButtons.Clear();
        _markerPalette.Clear();

        AddPaletteButton("tool:floor", "1  Floor");
        AddPaletteButton("tool:wall", "2  Wall");
        AddPaletteButton("tool:erase", "3  Erase");
        AddPaletteButton("tool:raise", "4  Raise");
        AddPaletteButton("tool:lower", "5  Lower");
        AddPaletteButton("tool:entry", "6  Entry row");
        AddPaletteButton("tool:exit", "7  Exit row");

        CollectMarkerPalette();
        for (int i = 0; i < _markerPalette.Count; i++)
        {
            string name = _markerPalette[i];
            string label = i < MarkerKeyHints.Length ? $"{MarkerKeyHints[i]}  {name}" : name;
            AddPaletteButton("marker:" + name, label);
        }
        AddPaletteButton("marker:" + MarkerKinds.Chest, "T  Chest");
        UpdatePaletteStyles();
    }

    private void CollectMarkerPalette()
    {
        var found = new HashSet<string>(_enemyTemplates, StringComparer.Ordinal);
        foreach (var def in _segments.Values)
        {
            foreach (string markerText in def.Markers)
            {
                if (SegmentGrid.TryParseMarker(markerText, out var marker, out _) && marker.Kind != MarkerKinds.Chest)
                    found.Add(marker.Kind);
            }
        }
        foreach (string preferred in PreferredMarkers)
        {
            if (found.Remove(preferred)) _markerPalette.Add(preferred);
        }
        _markerPalette.AddRange(found.OrderBy(k => k, StringComparer.Ordinal));
    }

    private void AddPaletteButton(string toolId, string label)
    {
        Button button = MakeButton(label, 12);
        button.CustomMinimumSize = new Vector2(136, 34);
        button.Size = new Vector2(136, 34);
        button.Pressed += () => SelectTool(toolId);
        _paletteFlow.AddChild(button);
        _toolButtons[toolId] = button;
    }

    private void SelectTool(string toolId)
    {
        if (!_toolButtons.ContainsKey(toolId)) return;
        _activeTool = toolId;
        UpdatePaletteStyles();
        SetStatus(ToolHint(toolId));
    }

    private void UpdatePaletteStyles()
    {
        _grid.RowMode = _activeTool is "tool:entry" or "tool:exit";
        foreach (var (toolId, button) in _toolButtons)
        {
            button.Modulate = toolId == _activeTool ? new Color(1f, 0.9f, 0.62f) : Colors.White;
        }
    }

    private string ToolHint(string toolId)
    {
        if (toolId.StartsWith("marker:", StringComparison.Ordinal))
        {
            string kind = toolId["marker:".Length..];
            return $"Marker '{kind}': left-click a floor cell to place it. Right-click erases the tile and marker.";
        }
        return toolId switch
        {
            "tool:floor" => "Floor brush: left-click or drag to paint floor. Right-click erases the tile and marker.",
            "tool:wall" => "Wall brush: left-click or drag to paint wall. Right-click erases the tile and marker.",
            "tool:erase" => "Erase brush: left-click or drag to make cells empty and remove markers. Right-click erases too.",
            "tool:raise" => "Raise tool: left-click a tile to add 1 height (drawn as stacked blocks). Right-click erases the tile.",
            "tool:lower" => "Lower tool: left-click a tile to remove 1 height (minimum 0). Right-click erases the tile and marker.",
            "tool:entry" => "Entry row tool: left-click a row to toggle it as an entry seam row. Right-click removes it.",
            "tool:exit" => "Exit row tool: left-click a row to toggle it as an exit seam row. Right-click removes it.",
            _ => ""
        };
    }

    private string? MarkerForKey(int index)
    {
        if (index < 0 || index >= _markerPalette.Count) return null;
        return "marker:" + _markerPalette[index];
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (_mode != BuilderMode.Segment) return;
        if (@event is not InputEventKey key || !key.Pressed || key.Echo) return;
        Control? focus = GetViewport().GuiGetFocusOwner();
        if (focus is LineEdit or TextEdit) return;

        string? tool = key.Keycode switch
        {
            Key.Key1 => "tool:floor",
            Key.Key2 => "tool:wall",
            Key.Key3 => "tool:erase",
            Key.Key4 => "tool:raise",
            Key.Key5 => "tool:lower",
            Key.Key6 => "tool:entry",
            Key.Key7 => "tool:exit",
            Key.Escape => "tool:floor",
            Key.Q => MarkerForKey(0),
            Key.W => MarkerForKey(1),
            Key.E => MarkerForKey(2),
            Key.R => MarkerForKey(3),
            Key.T => "marker:" + MarkerKinds.Chest,
            _ => null
        };
        if (tool == null) return;
        SelectTool(tool);
        GetViewport().SetInputAsHandled();
    }

    // ------------------------------------------------------------------ segment editor

    private void RefreshSegmentPicker()
    {
        _suppress = true;
        _segmentPicker.Clear();
        var paths = SortedSegmentPaths();
        if (paths.Count == 0)
        {
            _segmentPicker.AddItem("(no segment scenes yet)", 0);
            _segmentPicker.Disabled = true;
            _segmentPicker.Select(-1);
            _suppress = false;
            return;
        }
        _segmentPicker.Disabled = false;
        for (int i = 0; i < paths.Count; i++)
        {
            _segmentPicker.AddItem(LevelFiles.SegmentId(paths[i]), i);
            if (paths[i] == _currentSegmentPath) _segmentPicker.Select(i);
        }
        if (_currentSegmentPath == null) _segmentPicker.Select(-1);
        _suppress = false;
    }

    private void OnSegmentPicked(long index)
    {
        if (_suppress || index < 0) return;
        var paths = SortedSegmentPaths();
        if (index >= paths.Count) return;
        SelectSegment(paths[(int)index]);
    }

    private void SelectSegment(string path)
    {
        if (!_segments.TryGetValue(path, out var def)) return;
        _editing = CloneDef(def);
        _currentSegmentPath = path;
        _parseProblems.Clear();
        ApplyEditingToControls();
        LoadEditingIntoGrid();
        RefreshSegmentPicker();
        RefreshSegmentEditor();
        SetStatus($"Loaded '{_editing.Id}'. Paint with the brushes below the grid, then click Save Segment.");
    }

    private void StartNewSegment()
    {
        string roomType = RoomTypes.CombatInside;
        if (_roomTypePicker != null && _roomTypePicker.Selected >= 0 && _roomTypePicker.Selected < RoomTypeValues.Length)
            roomType = RoomTypeValues[_roomTypePicker.Selected];
        string id = "new_segment";
        int suffix = 2;
        while (_segments.ContainsKey(LevelFiles.SegmentPath(id)) || System.IO.File.Exists(ProjectSettings.GlobalizePath(LevelFiles.SegmentPath(id))))
        {
            id = $"new_segment_{suffix}";
            suffix++;
        }
        _editing = SegmentDef.CreateRoom(id, roomType, 8, _bandHeight);
        _currentSegmentPath = null;
        _parseProblems.Clear();
        ApplyEditingToControls();
        LoadEditingIntoGrid();
        RefreshSegmentPicker();
        RefreshSegmentEditor();
        SetStatus($"Started a new {roomType} segment '{id}'. Paint it, then Save Segment.");
    }

    private void ApplyEditingToControls()
    {
        _suppress = true;
        _segmentIdEdit.Text = _editing.Id;
        int typeIndex = System.Array.IndexOf(RoomTypeValues, _editing.RoomType);
        if (typeIndex >= 0) _roomTypePicker.Select(typeIndex);
        else _roomTypePicker.Select(-1);
        _suppress = false;
    }

    private void LoadEditingIntoGrid()
    {
        int width = _editing.Columns.Length;
        _tiles = new Tile[width][];
        for (int x = 0; x < width; x++)
        {
            if (!SegmentGrid.TryParseColumn(_editing.Columns[x], _bandHeight, out _tiles[x], out string? error))
            {
                _parseProblems.Add($"Column {x}: {error}. Cells shown as empty; painting a cell rewrites the column.");
                _tiles[x] = Enumerable.Repeat(Tile.Empty, _bandHeight).ToArray();
            }
        }
        _markers.Clear();
        foreach (string markerText in _editing.Markers)
        {
            if (SegmentGrid.TryParseMarker(markerText, out var marker, out string? error)) _markers.Add(marker);
            else _parseProblems.Add(error + ".");
        }
        _entryRows = _editing.EntryRows.Distinct().OrderBy(r => r).ToArray();
        _exitRows = _editing.ExitRows.Distinct().OrderBy(r => r).ToArray();
        _editing.EntryRows = (int[])_entryRows.Clone();
        _editing.ExitRows = (int[])_exitRows.Clone();
    }

    private void SyncEditingFromGrid()
    {
        _editing.Id = _segmentIdEdit.Text.Trim();
        _editing.RoomType = CurrentRoomType();
        _editing.Theme = RoomTypes.ThemeFor(_editing.RoomType);
        _editing.Columns = _tiles.Select(SegmentGrid.FormatColumn).ToArray();
        _editing.Markers = _markers.Select(SegmentGrid.FormatMarker).ToArray();
        _editing.EntryRows = (int[])_entryRows.Clone();
        _editing.ExitRows = (int[])_exitRows.Clone();
        _parseProblems.Clear();
    }

    private string CurrentRoomType()
    {
        int index = _roomTypePicker.Selected;
        return index >= 0 && index < RoomTypeValues.Length ? RoomTypeValues[index] : _editing.RoomType;
    }

    private void OnSegmentIdChanged(string text)
    {
        if (_suppress) return;
        _editing.Id = text.Trim();
        RefreshSegmentEditor();
    }

    private void OnRoomTypePicked(long index)
    {
        if (_suppress || index < 0 || index >= RoomTypeValues.Length) return;
        _editing.RoomType = RoomTypeValues[index];
        _editing.Theme = RoomTypes.ThemeFor(_editing.RoomType);
        RefreshSegmentEditor();
        SetStatus($"Room type is {_editing.RoomType}; theme is now {_editing.Theme}.");
    }

    private void AddColumn()
    {
        var tiles = _tiles.ToList();
        tiles.Add(Enumerable.Repeat(Tile.Empty, _bandHeight).ToArray());
        _tiles = tiles.ToArray();
        SyncEditingFromGrid();
        RefreshSegmentEditor();
    }

    private void RemoveLastColumn()
    {
        if (_tiles.Length <= 1)
        {
            SetStatus("A segment needs at least 1 column.", error: true);
            return;
        }
        int removed = _tiles.Length - 1;
        _tiles = _tiles.Take(removed).ToArray();
        _markers.RemoveAll(m => m.X == removed);
        SyncEditingFromGrid();
        RefreshSegmentEditor();
    }

    private void OnCellPainted(int x, int y, int button)
    {
        if (x < 0 || x >= _tiles.Length || y < 0 || y >= _bandHeight) return;
        bool right = button == (int)MouseButton.Right;

        if (_activeTool == "tool:entry" || _activeTool == "tool:exit")
        {
            bool entry = _activeTool == "tool:entry";
            ToggleSeamRow(entry, y, right);
            SyncEditingFromGrid();
            RefreshSegmentEditor();
            return;
        }

        if (right)
        {
            RemoveMarkerAt(x, y);
            _tiles[x][y] = Tile.Empty;
            SyncEditingFromGrid();
            RefreshSegmentEditor();
            return;
        }

        if (_activeTool.StartsWith("marker:", StringComparison.Ordinal))
        {
            if (!_tiles[x][y].IsFloor)
            {
                SetStatus("Markers need a floor cell. Paint floor there first.", error: true);
                return;
            }
            string kind = _activeTool["marker:".Length..];
            RemoveMarkerAt(x, y);
            _markers.Add(new MarkerDef { Kind = kind, X = x, Y = y });
            SyncEditingFromGrid();
            RefreshSegmentEditor();
            SetStatus($"Placed '{kind}' at ({x}, {y}).");
            return;
        }

        Tile tile = _tiles[x][y];
        switch (_activeTool)
        {
            case "tool:erase":
                RemoveMarkerAt(x, y);
                _tiles[x][y] = Tile.Empty;
                break;
            case "tool:floor":
                tile = new Tile(TileKind.Floor, tile.IsEmpty ? 0 : tile.Height);
                _tiles[x][y] = tile;
                break;
            case "tool:wall":
                RemoveMarkerAt(x, y);
                tile = new Tile(TileKind.Wall, tile.IsEmpty ? 0 : tile.Height);
                _tiles[x][y] = tile;
                break;
            case "tool:raise":
                if (tile.IsEmpty) return;
                _tiles[x][y] = tile with { Height = tile.Height + 1 };
                break;
            case "tool:lower":
                if (tile.IsEmpty || tile.Height <= 0) return;
                _tiles[x][y] = tile with { Height = tile.Height - 1 };
                break;
            default:
                return;
        }
        SyncEditingFromGrid();
        RefreshSegmentEditor();
    }

    private void ToggleSeamRow(bool entry, int row, bool remove)
    {
        int[] current = entry ? _entryRows : _exitRows;
        var rows = current.ToList();
        if (remove) rows.Remove(row);
        else if (!rows.Contains(row)) rows.Add(row);
        rows.Sort();
        if (entry) _entryRows = rows.ToArray();
        else _exitRows = rows.ToArray();
        SetStatus(entry ? "Entry rows: " + RowList(_entryRows) : "Exit rows: " + RowList(_exitRows));
    }

    private static string RowList(int[] rows) => rows.Length == 0 ? "none" : string.Join(", ", rows);

    private void RemoveMarkerAt(int x, int y)
    {
        _markers.RemoveAll(m => m.X == x && m.Y == y);
    }

    private (List<string> errors, string shiftRange) ValidateEditing()
    {
        _editing.Id = _segmentIdEdit.Text.Trim();
        _editing.RoomType = CurrentRoomType();
        _editing.Theme = RoomTypes.ThemeFor(_editing.RoomType);
        var errors = new List<string>();
        if (!IsValidSegmentId(_editing.Id))
            errors.Add($"Segment id '{_editing.Id}' is not valid. Use lowercase letters, digits and _ only.");
        errors.AddRange(_parseProblems);

        string path = LevelFiles.SegmentPath(string.IsNullOrWhiteSpace(_editing.Id) ? "segment" : _editing.Id);
        var map = new Dictionary<string, SegmentDef>(StringComparer.Ordinal) { [path] = _editing };
        var level = new LevelDef
        {
            Id = "segment_check",
            Slots = { new LevelSlotDef { Type = _editing.RoomType, Segment = path, Fixed = true, Shift = 0, Padding = 2 } }
        };
        var layout = LevelLayoutBuilder.Build(level, map, _bandHeight, _viewWidth, EnemyTemplateNames());
        errors.AddRange(layout.Errors);
        foreach (string problem in _dataProblems) errors.Add("Data: " + problem);
        foreach (string problem in _catalogProblems) errors.Add("Catalog: " + problem);
        return (errors, AllowedShiftRange());
    }

    private string AllowedShiftRange()
    {
        int min = int.MaxValue;
        int max = int.MinValue;
        for (int shift = -_bandHeight; shift <= _bandHeight; shift++)
        {
            if (!ShiftIsAllowed(shift)) continue;
            min = Math.Min(min, shift);
            max = Math.Max(max, shift);
        }
        if (min == int.MaxValue) return "none";
        return min == max ? FormatShift(min) : $"{FormatShift(min)} to {FormatShift(max)}";
    }

    private bool ShiftIsAllowed(int shift)
    {
        string path = LevelFiles.SegmentPath(string.IsNullOrWhiteSpace(_editing.Id) ? "segment" : _editing.Id);
        var map = new Dictionary<string, SegmentDef>(StringComparer.Ordinal) { [path] = _editing };
        var level = new LevelDef
        {
            Id = "segment_shift_check",
            Slots = { new LevelSlotDef { Type = _editing.RoomType, Segment = path, Fixed = true, Shift = shift, Padding = 2 } }
        };
        var layout = LevelLayoutBuilder.Build(level, map, _bandHeight, _viewWidth, EnemyTemplateNames());
        return !layout.Errors.Any(e =>
            e.Contains("out of visible rows", StringComparison.Ordinal) ||
            e.Contains("moves every entry or exit row out of the visible band", StringComparison.Ordinal));
    }

    private static string FormatShift(int shift) => shift > 0 ? $"+{shift}" : shift.ToString(CultureInfo.InvariantCulture);

    private static bool IsValidSegmentId(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        foreach (char c in id)
        {
            if (!(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_')) return false;
        }
        return true;
    }

    private void RefreshSegmentEditor()
    {
        var (errors, shiftRange) = ValidateEditing();
        string bandText = $"Allowed shift: {shiftRange}";
        _grid.Refresh(_tiles, _markers, _entryRows, _exitRows, _bandHeight, bandText);
        _themeLabel.Text = $"Theme: {_editing.Theme}";
        _widthLabel.Text = $"{_tiles.Length} cols x {_bandHeight} rows";
        _shiftLabel.Text = $"Visible depth: rows 0..{_bandHeight - 1}.  {bandText}.";
        if (errors.Count == 0)
        {
            _segmentCheckLabel.Text = $"Segment check: OK\n{bandText} inside rows 0..{_bandHeight - 1}.\nEvery entry row reaches an exit row.\nAll markers have enemy templates.";
            _segmentCheckLabel.AddThemeColorOverride("font_color", GoodColor);
        }
        else
        {
            _segmentCheckLabel.Text = "Segment check - fix these before using it in a level:\n- " + string.Join("\n- ", errors);
            _segmentCheckLabel.AddThemeColorOverride("font_color", BadColor);
        }
    }

    private void SaveSegment()
    {
        _editing.Id = _segmentIdEdit.Text.Trim();
        _editing.RoomType = CurrentRoomType();
        _editing.Theme = RoomTypes.ThemeFor(_editing.RoomType);
        SyncEditingFromGrid();
        if (!IsValidSegmentId(_editing.Id))
        {
            SetStatus("Save refused: segment id must use lowercase letters, digits and _ only.", error: true);
            RefreshSegmentEditor();
            return;
        }

        string path = LevelFiles.SegmentPath(_editing.Id);
        string fullDir = ProjectSettings.GlobalizePath(SegmentFolder);
        System.IO.Directory.CreateDirectory(fullDir);
        try
        {
            SegmentScene? root = BuildSceneRootForSave(path);
            if (root == null)
            {
                SetStatus($"Save failed: {path} exists but its root is not a SegmentScene.", error: true);
                return;
            }
            root.Name = _editing.Id;
            root.ApplyDef(_editing);
            EnsureChild(root, "Visuals");
            EnsureChild(root, "Decorations");
            SetOwnerRecursive(root, root);

            var packed = new PackedScene();
            Error packError = packed.Pack(root);
            if (packError != Error.Ok)
            {
                root.Free();
                SetStatus($"Save failed: could not pack the segment scene ({packError}).", error: true);
                return;
            }
            Error saveError = ResourceSaver.Save(packed, path);
            root.Free();
            if (saveError != Error.Ok)
            {
                SetStatus($"Save failed: could not write {path} ({saveError}).", error: true);
                return;
            }

            _currentSegmentPath = path;
            _parseProblems.Clear();
            ReloadCatalog();
            if (!_segments.ContainsKey(path))
            {
                RebuildPalette();
                RefreshSegmentPicker();
                RefreshLevelEditor();
                SetStatus($"Saved {path}, but it did not reload as a SegmentScene. Check the scene root script.", error: true);
                return;
            }
            SelectSegment(path);
            RefreshSegmentPicker();
            RebuildPalette();
            RefreshLevelEditor();
            var (errors, _) = ValidateEditing();
            if (errors.Count == 0) SetStatus($"Saved {path}.");
            else SetStatus($"Saved {path}, but the segment has validation errors (see the red list).", error: true);
        }
        catch (System.Exception ex)
        {
            SetStatus("Save failed: " + ex.Message, error: true);
        }
    }

    private static SegmentScene? BuildSceneRootForSave(string path)
    {
        if (ResourceLoader.Exists(path))
        {
            PackedScene? packed = ResourceLoader.Load<PackedScene>(path, "", ResourceLoader.CacheMode.Ignore);
            if (packed == null) return null;
            Node instance = packed.Instantiate();
            if (instance is SegmentScene existing) return existing;
            instance.Free();
            return null;
        }
        if (ResourceLoader.Exists(TemplatePath))
        {
            PackedScene? template = ResourceLoader.Load<PackedScene>(TemplatePath);
            if (template != null)
            {
                Node instance = template.Instantiate();
                if (instance is SegmentScene fresh) return fresh;
                instance.Free();
            }
        }
        return new SegmentScene();
    }

    private static void EnsureChild(Node root, string childName)
    {
        if (root.GetNodeOrNull(childName) != null) return;
        root.AddChild(new Node3D { Name = childName });
    }

    private static void SetOwnerRecursive(Node node, Node owner)
    {
        foreach (Node child in node.GetChildren())
        {
            child.Owner = owner;
            SetOwnerRecursive(child, owner);
        }
    }

    // ------------------------------------------------------------------ level editor

    private LevelLayout BuildLayout()
    {
        return LevelLayoutBuilder.Build(_level, _segments, _bandHeight, _viewWidth, EnemyTemplateNames());
    }

    private void RefreshLevelEditor()
    {
        var layout = BuildLayout();
        _preview.SetLayout(layout);
        _previewTitle.Text = $"LEVEL PREVIEW (read-only) - {_level.Id}";
        _previewSummary.Text = $"Total width: {layout.Width} columns  |  {_level.Slots.Count} slots  |  depth rows 0..{_bandHeight - 1}  |  camera shows {_viewWidth} columns";
        var checkErrors = layout.Errors.ToList();
        if (!string.IsNullOrEmpty(_levelLoadProblem)) checkErrors.Insert(0, _levelLoadProblem);
        if (checkErrors.Count == 0)
        {
            _layoutCheckLabel.Text = "Layout check: OK. The whole level is valid: all seams meet, all shifts stay in the visible rows, and every marker has an enemy template.";
            _layoutCheckLabel.AddThemeColorOverride("font_color", GoodColor);
        }
        else
        {
            _layoutCheckLabel.Text = "Layout check - fix these:\n- " + string.Join("\n- ", checkErrors);
            _layoutCheckLabel.AddThemeColorOverride("font_color", BadColor);
        }

        RefreshSlotList(layout);
        RefreshSelectedSlotControls();
    }

    private void RefreshSlotList(LevelLayout layout)
    {
        foreach (Node child in _slotList.GetChildren())
        {
            _slotList.RemoveChild(child);
            child.QueueFree();
        }
        if (_level.Slots.Count == 0)
        {
            Label empty = MakeLabel("No slots yet. Click Add Slot.", 12, MutedColor, wrap: true);
            empty.CustomMinimumSize = new Vector2(430, 30);
            _slotList.AddChild(empty);
        }
        else
        {
            for (int i = 0; i < _level.Slots.Count; i++)
            {
                var slot = _level.Slots[i];
                string segmentName = string.IsNullOrWhiteSpace(slot.Segment) ? "(none)" : LevelFiles.SegmentId(slot.Segment);
                string summary = $"{i + 1}. {slot.Type}  |  {segmentName}  |  shift {FormatShift(slot.Shift)}  |  pad {slot.Padding}  |  {(slot.Fixed ? "fixed" : "random")}";
                Button button = MakeButton(summary, 12);
                button.Alignment = HorizontalAlignment.Left;
                button.CustomMinimumSize = new Vector2(430, 30);
                button.TooltipText = summary;
                if (i == _selectedSlot) button.Modulate = new Color(1f, 0.9f, 0.62f);
                int index = i;
                button.Pressed += () => SelectSlot(index);
                _slotList.AddChild(button);
            }
        }

        bool hasSelection = _selectedSlot >= 0 && _selectedSlot < _level.Slots.Count;
        _removeSlotButton.Disabled = !hasSelection;
        _upSlotButton.Disabled = !hasSelection || _selectedSlot <= 0;
        _downSlotButton.Disabled = !hasSelection || _selectedSlot >= _level.Slots.Count - 1;
    }

    private void SelectSlot(int index)
    {
        if (index < 0 || index >= _level.Slots.Count) return;
        _selectedSlot = index;
        RefreshLevelEditor();
        SetStatus($"Selected slot {index + 1}. Change its type, segment, shift or padding on the right.");
    }

    private void RefreshSelectedSlotControls()
    {
        _suppress = true;
        bool hasSelection = _selectedSlot >= 0 && _selectedSlot < _level.Slots.Count;
        if (!hasSelection)
        {
            _slotEditorHint.Text = "Add a slot to edit it.";
            _slotTypePicker.Disabled = true;
            _slotSegmentPicker.Disabled = true;
            _slotFixedCheck.Disabled = true;
            _slotSeedEdit.Editable = false;
            _rerollButton.Disabled = true;
            _slotShiftSpin.Editable = false;
            _slotPaddingSpin.Editable = false;
            _slotSegmentPicker.Clear();
            _suppress = false;
            return;
        }

        var slot = _level.Slots[_selectedSlot];
        _slotEditorHint.Text = $"Slot {_selectedSlot + 1} of {_level.Slots.Count}";
        _slotTypePicker.Disabled = false;
        _slotFixedCheck.Disabled = false;
        _slotShiftSpin.Editable = true;
        _slotPaddingSpin.Editable = true;

        int typeIndex = System.Array.IndexOf(RoomTypeValues, slot.Type);
        _slotTypePicker.Select(typeIndex);
        _slotFixedCheck.ButtonPressed = slot.Fixed;
        _slotSeedEdit.Editable = !slot.Fixed;
        _slotSeedEdit.Text = slot.Seed.ToString(CultureInfo.InvariantCulture);
        _rerollButton.Disabled = slot.Fixed;
        _slotShiftSpin.MinValue = -_bandHeight;
        _slotShiftSpin.MaxValue = _bandHeight;
        if (slot.Shift < -_bandHeight) _slotShiftSpin.MinValue = slot.Shift;
        if (slot.Shift > _bandHeight) _slotShiftSpin.MaxValue = slot.Shift;
        _slotShiftSpin.Value = slot.Shift;
        _slotPaddingSpin.MinValue = 0;
        _slotPaddingSpin.Value = slot.Padding;

        _slotSegmentPicker.Clear();
        _slotSegmentPaths.Clear();
        var paths = SortedSegmentPaths();
        for (int i = 0; i < paths.Count; i++)
        {
            _slotSegmentPaths.Add(paths[i]);
            _slotSegmentPicker.AddItem(LevelFiles.SegmentId(paths[i]), i);
        }
        int selectedPath = _slotSegmentPaths.IndexOf(slot.Segment);
        if (selectedPath < 0 && !string.IsNullOrWhiteSpace(slot.Segment))
        {
            _slotSegmentPaths.Add(slot.Segment);
            _slotSegmentPicker.AddItem(LevelFiles.SegmentId(slot.Segment) + " (missing)", _slotSegmentPaths.Count - 1);
            selectedPath = _slotSegmentPaths.Count - 1;
        }
        if (selectedPath >= 0) _slotSegmentPicker.Select(selectedPath);
        else _slotSegmentPicker.Select(-1);
        _slotSegmentPicker.Disabled = !slot.Fixed;
        _suppress = false;
    }

    private static long NewSeed()
    {
        return Random.Shared.Next(0, 1_000_000);
    }

    private void AddSlot()
    {
        string type = RoomTypes.CombatInside;
        long seed = NewSeed();
        string? pick = LevelRules.PickSegment(type, seed, _segments);
        _level.Slots.Add(new LevelSlotDef
        {
            Type = type,
            Segment = pick ?? "",
            Fixed = false,
            Seed = seed,
            Shift = 0,
            Padding = 2
        });
        _selectedSlot = _level.Slots.Count - 1;
        RefreshLevelEditor();
        if (pick == null) SetStatus("Added a slot, but no segment of type combat_inside exists yet. Save one in the segment editor first.", error: true);
        else SetStatus($"Added slot {_selectedSlot + 1} with a random {type} segment.");
    }

    private void RemoveSelectedSlot()
    {
        if (_selectedSlot < 0 || _selectedSlot >= _level.Slots.Count) return;
        _level.Slots.RemoveAt(_selectedSlot);
        if (_level.Slots.Count == 0) _selectedSlot = -1;
        else if (_selectedSlot >= _level.Slots.Count) _selectedSlot = _level.Slots.Count - 1;
        RefreshLevelEditor();
        SetStatus("Removed the selected slot.");
    }

    private void MoveSelectedSlot(int delta)
    {
        int from = _selectedSlot;
        int to = from + delta;
        if (from < 0 || from >= _level.Slots.Count || to < 0 || to >= _level.Slots.Count) return;
        (_level.Slots[from], _level.Slots[to]) = (_level.Slots[to], _level.Slots[from]);
        _selectedSlot = to;
        RefreshLevelEditor();
        SetStatus($"Moved slot {from + 1} to position {to + 1}.");
    }

    private void OnSlotTypePicked(long index)
    {
        if (_suppress || !ValidSelectedSlot() || index < 0 || index >= RoomTypeValues.Length) return;
        var slot = _level.Slots[_selectedSlot];
        slot.Type = RoomTypeValues[index];
        if (!slot.Fixed)
        {
            string? pick = LevelRules.PickSegment(slot.Type, slot.Seed, _segments);
            slot.Segment = pick ?? "";
            if (pick == null) SetStatus($"No segment of type {slot.Type} exists yet. Pick another type or save a segment first.", error: true);
        }
        RefreshLevelEditor();
    }

    private void OnSlotSegmentPicked(long index)
    {
        if (_suppress || !ValidSelectedSlot() || index < 0 || index >= _slotSegmentPaths.Count) return;
        _level.Slots[_selectedSlot].Segment = _slotSegmentPaths[(int)index];
        RefreshLevelEditor();
    }

    private void OnFixedToggled(bool toggled)
    {
        if (_suppress || !ValidSelectedSlot()) return;
        var slot = _level.Slots[_selectedSlot];
        slot.Fixed = toggled;
        if (!toggled)
        {
            string? pick = LevelRules.PickSegment(slot.Type, slot.Seed, _segments);
            slot.Segment = pick ?? "";
            if (pick == null) SetStatus($"No segment of type {slot.Type} exists for the seed pick.", error: true);
        }
        RefreshLevelEditor();
    }

    private void OnSeedTextChanged(string text)
    {
        if (_suppress || !ValidSelectedSlot()) return;
        if (long.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long seed))
            _level.Slots[_selectedSlot].Seed = seed;
    }

    private void ApplySeedEdit()
    {
        if (_suppress || !ValidSelectedSlot()) return;
        var slot = _level.Slots[_selectedSlot];
        if (!long.TryParse(_slotSeedEdit.Text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long seed))
        {
            SetStatus("Seed must be a whole number. Kept the old seed.", error: true);
            _suppress = true;
            _slotSeedEdit.Text = slot.Seed.ToString(CultureInfo.InvariantCulture);
            _suppress = false;
            return;
        }
        slot.Seed = seed;
        if (!slot.Fixed)
        {
            string? pick = LevelRules.PickSegment(slot.Type, seed, _segments);
            slot.Segment = pick ?? "";
            if (pick == null) SetStatus($"No segment of type {slot.Type} exists for seed {seed}.", error: true);
            else SetStatus($"Seed {seed} picks {LevelFiles.SegmentId(pick)} for slot {_selectedSlot + 1}.");
        }
        RefreshLevelEditor();
    }

    private void RerollSelectedSlot()
    {
        if (_suppress || !ValidSelectedSlot()) return;
        var slot = _level.Slots[_selectedSlot];
        if (slot.Fixed)
        {
            SetStatus("This slot is fixed. Uncheck Fixed to reroll it.", error: true);
            return;
        }
        long seed = NewSeed();
        slot.Seed = seed;
        string? pick = LevelRules.PickSegment(slot.Type, seed, _segments);
        slot.Segment = pick ?? "";
        RefreshLevelEditor();
        if (pick == null) SetStatus($"No segment of type {slot.Type} exists yet, so Reroll could not pick one.", error: true);
        else SetStatus($"Rerolled slot {_selectedSlot + 1}: seed {seed} picks {LevelFiles.SegmentId(pick)}.");
    }

    private void OnShiftChanged(double value)
    {
        if (_suppress || !ValidSelectedSlot()) return;
        _level.Slots[_selectedSlot].Shift = (int)value;
        RefreshLevelEditor();
    }

    private void OnPaddingChanged(double value)
    {
        if (_suppress || !ValidSelectedSlot()) return;
        _level.Slots[_selectedSlot].Padding = (int)value;
        RefreshLevelEditor();
    }

    private bool ValidSelectedSlot() => _selectedSlot >= 0 && _selectedSlot < _level.Slots.Count;

    private void SaveLevel()
    {
        try
        {
            string fullPath = ProjectSettings.GlobalizePath(LevelPath);
            string? dir = System.IO.Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(fullPath, LevelFiles.Serialize(_level));
            var layout = BuildLayout();
            RefreshLevelEditor();
            if (layout.IsValid) SetStatus("Saved levels/test_level.json. Layout check is OK.");
            else SetStatus("Saved levels/test_level.json, but the layout has errors. See the red Layout check list.", error: true);
        }
        catch (System.Exception ex)
        {
            SetStatus("Save Level failed: " + ex.Message, error: true);
        }
    }

}
