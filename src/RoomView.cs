using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>Simple angled 3D test room: grid cells, white icon tokens, health bars, and animations.</summary>
public partial class RoomView : Node3D
{
    private sealed class ActorNode
    {
        public Node3D Root = null!;
        public Node3D Visual = null!;
        public Sprite3D Icon = null!;
        public MeshInstance3D Ring = null!;
        public QuadMesh HpFillMesh = null!;
        public MeshInstance3D HpFill = null!;
        public Node3D IntentRoot = null!;
        public QuadMesh IntentPlateMesh = null!;
        public MeshInstance3D IntentPlate = null!;
        public MeshInstance3D IntentTile = null!;
        public StandardMaterial3D IntentTileMaterial = null!;
        public Sprite3D IntentIcon = null!;
        public Label3D IntentLabel = null!;
        public float HpBarY;
        public bool IsMoving;
    }

    private sealed class CorpseNode
    {
        public Node3D Root = null!;
        public Sprite3D Icon = null!;
        public QuadMesh HpFillMesh = null!;
        public MeshInstance3D HpFill = null!;
        public float HpBarY;
    }

    private static readonly Color ActorIconColor = Colors.White;
    private static readonly Color CorpseIconColor = new(0.72f, 0.76f, 0.84f, 0.95f);
    private static readonly Color DangerCellColor = new(0.9f, 0.33f, 0.29f, 0.38f);
    private static readonly Color PullCellColor = new(0.88f, 0.7f, 0.25f, 0.36f);
    private static readonly Color NeutralIntentColor = new("#eef4ff");
    private static readonly Color DamageIntentColor = new("#ff7a6b");
    private static readonly Color PullIntentColor = new("#ffd24a");
    private static readonly Color BadgePlateColor = new(0.027f, 0.043f, 0.071f, 0.94f);
    private static readonly Color BoardOutlineColor = new("#070a10");
    private const int IntentFontSize = 40;
    private const float IntentPixelSize = 0.011f;
    private const float IntentIconTileSize = 0.62f;
    private const float IntentBadgeHeight = 0.8f;
    private const float IntentBadgePad = 0.12f;
    private const float IntentBadgeGap = 0.1f;
    private const int NameFontSize = 40;
    private const float NamePixelSize = 0.0095f;

    private Node3D? _dynamic;
    private Node3D? _warnRoot;
    private Node3D? _tilesRoot;
    private int _tilesW;
    private int _tilesH;
    private bool _built;
    private Camera3D? _camera;
    private int _gridWidth = 6;
    private int _gridHeight = 6;
    private readonly Dictionary<string, ActorNode> _actors = new();
    private readonly Dictionary<int, CorpseNode> _corpses = new();

    public override void _Ready()
    {
        BuildStatic();
    }

    private void BuildStatic()
    {
        if (_built) return;
        _built = true;

        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("#0a0e15"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("#c9d4e6"),
            AmbientLightEnergy = 0.85f
        };
        AddChild(new WorldEnvironment { Environment = env });

        var light = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-52, -32, 0),
            LightEnergy = 1.1f,
            LightColor = new Color("#fff4e0"),
            ShadowEnabled = false
        };
        AddChild(light);

        _camera = new Camera3D
        {
            Fov = 40f,
            Position = new Vector3(0f, 7.6f, 6.2f),
            Current = true
        };
        AddChild(_camera);
        _camera.LookAt(new Vector3(0f, 0f, 0.25f), Vector3.Up);

        _dynamic = new Node3D { Name = "Dynamic" };
        AddChild(_dynamic);
    }

    private void BuildTiles(int width, int height)
    {
        if (_tilesRoot != null)
        {
            _tilesRoot.QueueFree();
            _tilesRoot = null;
        }
        _tilesW = width;
        _tilesH = height;
        _tilesRoot = new Node3D { Name = "Tiles" };
        AddChild(_tilesRoot);

        var slab = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(width + 0.35f, 0.12f, height + 0.35f) },
            Position = new Vector3(0, -0.09f, 0),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#060910"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }
        };
        _tilesRoot.AddChild(slab);

        var tileA = new StandardMaterial3D { AlbedoColor = new Color("#232d40"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var tileB = new StandardMaterial3D { AlbedoColor = new Color("#1c2535"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var boxMesh = new BoxMesh { Size = new Vector3(0.92f, 0.08f, 0.92f) };
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                var tile = new MeshInstance3D
                {
                    Mesh = boxMesh,
                    MaterialOverride = (x + y) % 2 == 0 ? tileA : tileB,
                    Position = CellPosition(x, y)
                };
                _tilesRoot.AddChild(tile);
            }
        }
    }

    /// <summary>World position of a grid cell. Uses the current grid size.</summary>
    public Vector3 CellPosition(int x, int y)
    {
        return new Vector3(x - (_gridWidth - 1) / 2f, 0f, y - (_gridHeight - 1) / 2f);
    }

    /// <summary>Updates the room view from a state. animate=true plays death fades and corpse pop-ins.</summary>
    public void Sync(GameState state, GameData data, Loc loc, bool animate = false, IReadOnlyDictionary<string, EnemyIntent>? intents = null)
    {
        if (!_built) BuildStatic();
        if (_dynamic == null) return;
        _warnRoot ??= new Node3D { Name = "Warnings" };
        if (_warnRoot.GetParent() == null) _dynamic.AddChild(_warnRoot);

        _gridWidth = state.GridWidth;
        _gridHeight = state.GridHeight;
        if (_tilesRoot == null || _tilesW != state.GridWidth || _tilesH != state.GridHeight)
            BuildTiles(state.GridWidth, state.GridHeight);
        if (_camera != null && !_camera.Current) _camera.MakeCurrent();

        // Actors.
        var aliveIds = new HashSet<string>();
        foreach (var actor in state.Actors)
        {
            if (!actor.Alive) continue;
            aliveIds.Add(actor.Id);
            if (!_actors.TryGetValue(actor.Id, out var node))
            {
                node = CreateActorNode(actor, loc, CellPosition(actor.X, actor.Y));
                _dynamic.AddChild(node.Root);
                _actors[actor.Id] = node;
            }
            if (!node.IsMoving)
                node.Root.Position = CellPosition(actor.X, actor.Y);
            UpdateHealthBar(node.HpFillMesh, node.HpFill, node.HpBarY, actor.Hp, actor.MaxHp);
            UpdateIntent(node, actor, intents);
        }
        ShowWarningCells(intents);
        foreach (var id in _actors.Keys.ToList())
        {
            if (aliveIds.Contains(id)) continue;
            var node = _actors[id];
            _actors.Remove(id);
            if (animate)
                ShrinkThenFree(node.Root, node.Visual, Anim.DeathAnim);
            else
                node.Root.QueueFree();
        }

        // Corpses: dim white tokens, 1 HP.
        var corpseIds = new HashSet<int>();
        foreach (var corpse in state.Corpses)
        {
            if (corpse.Hp <= 0) continue;
            corpseIds.Add(corpse.Id);
            if (!_corpses.TryGetValue(corpse.Id, out var node))
            {
                node = CreateCorpseNode(corpse, loc, CellPosition(corpse.X, corpse.Y), animate);
                _dynamic.AddChild(node.Root);
                _corpses[corpse.Id] = node;
            }
            node.Root.Position = CellPosition(corpse.X, corpse.Y);
            UpdateHealthBar(node.HpFillMesh, node.HpFill, node.HpBarY, corpse.Hp, corpse.MaxHp);
        }
        foreach (var id in _corpses.Keys.ToList())
        {
            if (corpseIds.Contains(id)) continue;
            var node = _corpses[id];
            _corpses.Remove(id);
            if (animate)
                ShrinkThenFree(node.Root, node.Root, Anim.DeathAnim * 0.8);
            else
                node.Root.QueueFree();
        }
    }

    private ActorNode CreateActorNode(ActorState actor, Loc loc, Vector3 position)
    {
        var root = new Node3D { Position = position };
        var visual = new Node3D();
        root.AddChild(visual);

        bool isPlayer = actor.Kind == ActorKinds.Player;
        Color ringColor = isPlayer ? new Color("#3f8fd1") : new Color("#d9534f");
        var ring = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.4f, BottomRadius = 0.4f, Height = 0.06f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = ringColor.Darkened(0.25f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            Position = new Vector3(0, 0.08f, 0)
        };
        visual.AddChild(ring);

        var icon = new Sprite3D
        {
            Texture = IconLibrary.Get(isPlayer ? "player" : "enemy"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Shaded = false,
            Modulate = ActorIconColor,
            PixelSize = 0.0115f,
            Position = new Vector3(0, 0.62f, 0)
        };
        visual.AddChild(icon);

        AddHealthBar(visual, out var fillMesh, out var fill, isPlayer ? new Color("#4cc38a") : new Color("#e5534b"), 1.25f, actor.Hp, actor.MaxHp);
        AddLabel(visual, loc.T(actor.NameKey), 1.62f, Colors.White);

        // Intent badge: dark plate behind a colored icon tile and a large outlined label.
        var intentRoot = new Node3D { Position = new Vector3(0, 2.2f, 0), Visible = false };
        visual.AddChild(intentRoot);
        var intentPlateMesh = new QuadMesh { Size = new Vector2(1f, IntentBadgeHeight) };
        var intentPlate = new MeshInstance3D
        {
            Mesh = intentPlateMesh,
            MaterialOverride = BadgeMaterial(BadgePlateColor, 1),
            Position = new Vector3(0, 0, 0.02f)
        };
        intentRoot.AddChild(intentPlate);
        var intentTileMaterial = BadgeMaterial(new Color("#1f4f78"), 2);
        var intentTile = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(IntentIconTileSize, IntentIconTileSize) },
            MaterialOverride = intentTileMaterial,
            Position = new Vector3(0, 0, 0.03f)
        };
        intentRoot.AddChild(intentTile);
        var intentIcon = new Sprite3D
        {
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Shaded = false,
            NoDepthTest = true,
            RenderPriority = 3,
            PixelSize = 0.0105f,
            Position = new Vector3(0, 0, 0.05f),
            Visible = false
        };
        intentRoot.AddChild(intentIcon);
        var intentLabel = new Label3D
        {
            Text = "",
            FontSize = IntentFontSize,
            PixelSize = IntentPixelSize,
            Modulate = NeutralIntentColor,
            OutlineSize = 16,
            OutlineModulate = BoardOutlineColor,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            RenderPriority = 4,
            Position = new Vector3(0, 0, 0.07f),
            Visible = false
        };
        intentRoot.AddChild(intentLabel);

        return new ActorNode
        {
            Root = root,
            Visual = visual,
            Icon = icon,
            Ring = ring,
            HpFillMesh = fillMesh,
            HpFill = fill,
            IntentRoot = intentRoot,
            IntentPlateMesh = intentPlateMesh,
            IntentPlate = intentPlate,
            IntentTile = intentTile,
            IntentTileMaterial = intentTileMaterial,
            IntentIcon = intentIcon,
            IntentLabel = intentLabel,
            HpBarY = 1.25f
        };
    }

    private static void UpdateIntent(ActorNode node, ActorState actor, IReadOnlyDictionary<string, EnemyIntent>? intents)
    {
        EnemyIntent? intent = null;
        if (actor.Kind == ActorKinds.Enemy && intents != null) intents.TryGetValue(actor.Id, out intent);
        if (intent == null)
        {
            node.IntentRoot.Visible = false;
            node.IntentIcon.Visible = false;
            node.IntentLabel.Visible = false;
            return;
        }
        (Color iconColor, Color tileColor) = intent.Kind switch
        {
            IntentKind.Damage => (DamageIntentColor, new Color("#7d1d1d")),
            IntentKind.Pull => (PullIntentColor, new Color("#6b5112")),
            _ => (NeutralIntentColor, new Color("#1f4f78"))
        };
        float textWidth = ThemeDB.FallbackFont.GetStringSize(intent.Label, HorizontalAlignment.Left, -1, IntentFontSize).X * IntentPixelSize;
        float badgeWidth = IntentBadgePad * 2f + IntentIconTileSize + IntentBadgeGap + textWidth;
        float iconX = -badgeWidth * 0.5f + IntentBadgePad + IntentIconTileSize * 0.5f;
        float textX = iconX + IntentIconTileSize * 0.5f + IntentBadgeGap + textWidth * 0.5f;

        node.IntentPlateMesh.Size = new Vector2(badgeWidth, IntentBadgeHeight);
        node.IntentPlate.Position = new Vector3(0, 0, 0.02f);
        node.IntentTileMaterial.AlbedoColor = tileColor;
        node.IntentTile.Position = new Vector3(iconX, 0, 0.03f);
        node.IntentIcon.Texture = IconLibrary.Get(intent.Icon);
        node.IntentIcon.Modulate = iconColor;
        node.IntentIcon.Position = new Vector3(iconX, 0, 0.05f);
        node.IntentIcon.Visible = true;
        node.IntentLabel.Text = intent.Label;
        node.IntentLabel.Modulate = iconColor;
        node.IntentLabel.Position = new Vector3(textX, 0, 0.07f);
        node.IntentLabel.Visible = true;
        node.IntentRoot.Visible = true;
    }

    private static StandardMaterial3D BadgeMaterial(Color color, int priority)
    {
        return new StandardMaterial3D
        {
            AlbedoColor = color,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            RenderPriority = priority
        };
    }

    private void ShowWarningCells(IReadOnlyDictionary<string, EnemyIntent>? intents)
    {
        if (_warnRoot == null) return;
        foreach (var child in _warnRoot.GetChildren())
        {
            _warnRoot.RemoveChild(child);
            child.QueueFree();
        }
        if (intents == null) return;

        var seen = new HashSet<(int, int)>();
        var mesh = new BoxMesh { Size = new Vector3(0.86f, 0.02f, 0.86f) };
        foreach (var intent in intents.Values)
        {
            if (intent.Kind == IntentKind.Move) continue;
            var material = new StandardMaterial3D
            {
                AlbedoColor = intent.Kind == IntentKind.Pull ? PullCellColor : DangerCellColor,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha
            };
            foreach (var cell in intent.Cells)
            {
                if (!seen.Add((cell.X, cell.Y))) continue;
                var marker = new MeshInstance3D
                {
                    Mesh = mesh,
                    MaterialOverride = material,
                    Position = CellPosition(cell.X, cell.Y) + new Vector3(0, 0.07f, 0)
                };
                _warnRoot.AddChild(marker);
            }
        }
    }

    private CorpseNode CreateCorpseNode(CorpseState corpse, Loc loc, Vector3 position, bool animate)
    {
        var root = new Node3D { Position = position };

        var icon = new Sprite3D
        {
            Texture = IconLibrary.Get("corpse"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Shaded = false,
            Modulate = CorpseIconColor,
            PixelSize = 0.0085f,
            Position = new Vector3(0, 0.36f, 0)
        };
        root.AddChild(icon);

        AddHealthBar(root, out var fillMesh, out var fill, new Color("#9aa7b8"), 0.85f, corpse.Hp, corpse.MaxHp);
        AddLabel(root, loc.T(corpse.NameKey), 1.12f, new Color("#d9e1ec"));

        if (animate)
        {
            root.Scale = new Vector3(0.01f, 0.01f, 0.01f);
            var pop = root.CreateTween();
            pop.TweenProperty(root, "scale", Vector3.One, Anim.CorpsePop).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }

        return new CorpseNode
        {
            Root = root,
            Icon = icon,
            HpFillMesh = fillMesh,
            HpFill = fill,
            HpBarY = 0.85f
        };
    }

    // ---------------------------------------------------------------- animations

    /// <summary>Slides an actor token to a new cell over the given time.</summary>
    public async Task MoveActorAsync(string actorId, int x, int y, double duration)
    {
        if (!_actors.TryGetValue(actorId, out var node)) return;
        var to = CellPosition(x, y);
        var from = node.Root.Position;
        if (from.DistanceTo(to) < 0.001f) return;

        node.IsMoving = true;
        var tween = node.Root.CreateTween();
        tween.TweenProperty(node.Root, "position", to, duration).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        await ToSignal(tween, Tween.SignalName.Finished);
        if (GodotObject.IsInstanceValid(node.Root)) node.Root.Position = to;
        node.IsMoving = false;
    }

    /// <summary>Small lunge toward the target position, then back to the cell.</summary>
    public async Task LungeActorAsync(string actorId, Vector3 targetWorld, double outDuration, double backDuration)
    {
        if (!_actors.TryGetValue(actorId, out var node)) return;
        Vector3 delta = targetWorld - node.Root.Position;
        delta.Y = 0f;
        Vector3 dir = delta.LengthSquared() > 0.0001f ? delta.Normalized() : Vector3.Zero;
        Vector3 rest = Vector3.Zero;
        Vector3 hit = dir * Anim.LungeDistance + Vector3.Up * 0.14f;
        var visual = node.Visual;
        var tween = visual.CreateTween();
        tween.TweenProperty(visual, "position", hit, outDuration).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(visual, "position", rest, backDuration).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        await ToSignal(tween, Tween.SignalName.Finished);
        if (GodotObject.IsInstanceValid(visual)) visual.Position = rest;
    }

    public async Task FlashActorAsync(string actorId, Color color, double duration)
    {
        if (!_actors.TryGetValue(actorId, out var node)) return;
        await FlashSpriteAsync(node.Icon, ActorIconColor, color, duration);
    }

    public async Task FlashCorpseAsync(int corpseId, Color color, double duration)
    {
        if (!_corpses.TryGetValue(corpseId, out var node)) return;
        await FlashSpriteAsync(node.Icon, CorpseIconColor, color, duration);
    }

    private async Task FlashSpriteAsync(Sprite3D icon, Color baseColor, Color flashColor, double duration)
    {
        if (!GodotObject.IsInstanceValid(icon)) return;
        double inTime = System.Math.Min(0.06, duration * 0.3);
        double outTime = System.Math.Max(0.02, duration - inTime);
        var tween = icon.CreateTween();
        tween.TweenProperty(icon, "modulate", flashColor, inTime);
        tween.Parallel().TweenProperty(icon, "scale", new Vector3(1.3f, 1.3f, 1.3f), inTime);
        tween.TweenProperty(icon, "modulate", baseColor, outTime);
        tween.Parallel().TweenProperty(icon, "scale", Vector3.One, outTime);
        await ToSignal(tween, Tween.SignalName.Finished);
        if (GodotObject.IsInstanceValid(icon))
        {
            icon.Modulate = baseColor;
            icon.Scale = Vector3.One;
        }
    }

    private static void ShrinkThenFree(Node3D root, Node3D scaleNode, double duration)
    {
        var tween = scaleNode.CreateTween();
        tween.TweenProperty(scaleNode, "scale", Vector3.Zero, duration).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(root)) root.QueueFree();
        }));
    }

    // ---------------------------------------------------------------- helpers

    private static void AddHealthBar(Node3D parent, out QuadMesh fillMesh, out MeshInstance3D fill, Color fillColor, float y, int hp, int maxHp)
    {
        const float width = 0.86f;
        const float height = 0.13f;
        const float z = 0.02f;

        var bg = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(width, height) },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color("#070a10"),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true
            },
            Position = new Vector3(0, y, z)
        };
        parent.AddChild(bg);

        fillMesh = new QuadMesh { Size = new Vector2(0.01f, height - 0.05f) };
        fill = new MeshInstance3D
        {
            Mesh = fillMesh,
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = fillColor,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true
            },
            Position = new Vector3(0, y, z + 0.02f)
        };
        parent.AddChild(fill);
        UpdateHealthBar(fillMesh, fill, y, hp, maxHp);
    }

    private static void UpdateHealthBar(QuadMesh fillMesh, MeshInstance3D fill, float y, int hp, int maxHp)
    {
        const float maxFillWidth = 0.81f;
        const float fillHeight = 0.08f;
        float ratio = maxHp <= 0 ? 0f : Mathf.Clamp((float)hp / maxHp, 0f, 1f);
        float w = maxFillWidth * ratio;
        fill.Visible = w > 0.001f;
        if (w > 0.001f)
        {
            fillMesh.Size = new Vector2(w, fillHeight);
            fill.Position = new Vector3(-maxFillWidth / 2f + w / 2f, y, 0.04f);
        }
    }

    private static Label3D AddLabel(Node3D parent, string text, float y, Color color)
    {
        var label = new Label3D
        {
            Text = text,
            FontSize = NameFontSize,
            PixelSize = NamePixelSize,
            Modulate = color,
            OutlineSize = 14,
            OutlineModulate = BoardOutlineColor,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Position = new Vector3(0, y, 0.03f)
        };
        parent.AddChild(label);
        return label;
    }
}
