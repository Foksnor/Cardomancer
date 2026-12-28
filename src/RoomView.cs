using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>Level view: draws the placed segment grid, follows the player with a camera rig, and animates actors.</summary>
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
        public float HpBarY;
        public bool IsMoving;
        public bool IsPlayer;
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

    // Perspective camera tilted down at the row band, like main's test room. The rig follows the player.
    private static readonly Vector3 CameraLookTarget = new(0f, 0f, LevelCamera.LookTargetZ);
    private static readonly Vector3 CameraPosition = new(0f, LevelCamera.Height, LevelCamera.LookTargetZ + LevelCamera.Back);

    private Node3D? _dynamic;
    private Node3D? _levelRoot;
    private Node3D? _cameraRig;
    private Camera3D? _camera;
    private LevelLayout? _layout;
    private IReadOnlyList<SegmentScene?> _segmentScenes = System.Array.Empty<SegmentScene?>();
    private bool _built;
    private bool _cameraPanning;
    private Tween? _cameraPan;
    private readonly Dictionary<string, StandardMaterial3D> _materials = new();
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
            AmbientLightEnergy = 0.55f
        };
        AddChild(new WorldEnvironment { Environment = env });

        // Global cool moonlight. Inside segments add a warm torch accent on top of it.
        var light = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-52, -32, 0),
            LightEnergy = 0.85f,
            LightColor = new Color("#d0e0ff"),
            ShadowEnabled = false
        };
        AddChild(light);

        _cameraRig = new Node3D { Name = "CameraRig" };
        AddChild(_cameraRig);
        _camera = new Camera3D
        {
            Fov = LevelCamera.FovDegrees,
            KeepAspect = Camera3D.KeepAspectEnum.Height,
            Position = CameraPosition,
            Current = true
        };
        _cameraRig.AddChild(_camera);
        _camera.LookAt(CameraLookTarget, Vector3.Up);

        _dynamic = new Node3D { Name = "Dynamic" };
        AddChild(_dynamic);
    }

    /// <summary>Sets the level to draw. Replaces the old level visuals, instances, actors and corpses.</summary>
    public void SetLevel(LevelLayout layout, IReadOnlyList<SegmentScene?> scenes)
    {
        if (!_built) BuildStatic();
        ClearDynamicNodes();
        if (_cameraPan != null && GodotObject.IsInstanceValid(_cameraPan)) _cameraPan.Kill();
        _cameraPan = null;
        _cameraPanning = false;
        if (_levelRoot != null)
        {
            RemoveChild(_levelRoot);
            _levelRoot.QueueFree();
            _levelRoot = null;
        }

        _layout = layout;
        _segmentScenes = scenes;
        _layout.OnScreenTest = IsCellOnScreen;
        _levelRoot = new Node3D { Name = "Level" };
        AddChild(_levelRoot);
        if (_dynamic != null) MoveChild(_levelRoot, _dynamic.GetIndex());
        BuildLevelVisuals();

        if (_cameraRig != null) _cameraRig.Position = new Vector3(layout.CameraCenterX(layout.StartX), 0f, 0f);
    }

    public override void _ExitTree()
    {
        if (_layout != null) _layout.OnScreenTest = null;
    }

    private void ClearDynamicNodes()
    {
        if (_dynamic != null)
        {
            foreach (var child in _dynamic.GetChildren())
            {
                _dynamic.RemoveChild(child);
                child.QueueFree();
            }
        }
        _actors.Clear();
        _corpses.Clear();
    }

    private void BuildLevelVisuals()
    {
        if (_layout == null || _levelRoot == null || _layout.Width <= 0) return;
        var layout = _layout;
        float zCenter = (layout.BandHeight - 1) / 2f;

        var slab = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(layout.Width + 0.35f, 0.12f, layout.BandHeight + 0.35f) },
            Position = new Vector3((layout.Width - 1) * 0.5f, -0.09f, 0f),
            MaterialOverride = Material("slab", new Color("#060910"))
        };
        _levelRoot.AddChild(slab);

        var columnThemes = BuildColumnThemes(layout);
        for (int x = 0; x < layout.Width; x++)
        {
            for (int y = 0; y < layout.BandHeight; y++)
            {
                var tile = layout.TileAt(x, y);
                if (!tile.IsEmpty) AddTile(x, y, tile, columnThemes[x]);
            }
        }

        for (int slot = 0; slot < layout.Segments.Count; slot++)
        {
            var placed = layout.Segments[slot];
            SegmentScene? scene = placed.SlotIndex >= 0 && placed.SlotIndex < _segmentScenes.Count
                ? _segmentScenes[placed.SlotIndex]
                : null;
            if (scene != null)
            {
                if (scene.GetParent() is Node oldParent) oldParent.RemoveChild(scene);
                scene.Name = $"Segment_{placed.SlotIndex + 1}_{placed.Def.Id}";
                scene.Position = new Vector3(placed.StartX, 0f, placed.Shift - zCenter);
                _levelRoot.AddChild(scene);
            }
            if (scene == null || !HasCustomLight(scene)) AddThemeLights(placed);
        }

        foreach (var marker in layout.Markers)
        {
            if (marker.Kind != MarkerKinds.Chest) continue;
            _levelRoot.AddChild(CreateChestNode(marker.X, marker.Y));
        }
    }

    private string[] BuildColumnThemes(LevelLayout layout)
    {
        var themes = new string[layout.Width];
        for (int i = 0; i < themes.Length; i++) themes[i] = LevelThemes.Inside;
        foreach (var placed in layout.Segments)
        {
            for (int localX = 0; localX < placed.Width; localX++)
            {
                int x = placed.StartX + localX;
                if (x >= 0 && x < themes.Length) themes[x] = ThemeForColumn(placed.Def, localX);
            }
        }
        foreach (var filler in layout.Fillers)
        {
            string theme = filler.StartX > 0 && filler.StartX - 1 < themes.Length
                ? themes[filler.StartX - 1]
                : (filler.StartX + filler.Width < themes.Length ? themes[filler.StartX + filler.Width] : LevelThemes.Inside);
            for (int c = 0; c < filler.Width; c++)
            {
                int x = filler.StartX + c;
                if (x >= 0 && x < themes.Length) themes[x] = theme;
            }
        }
        return themes;
    }

    private static string ThemeForColumn(SegmentDef def, int localX)
    {
        if (def.Theme != LevelThemes.Transition) return def.Theme;
        bool leftHalf = localX < def.Columns.Length / 2;
        bool insideOnLeft = RoomTypes.InsideOnLeft(def.RoomType);
        return insideOnLeft == leftHalf ? LevelThemes.Inside : LevelThemes.Outside;
    }

    private static bool HasCustomLight(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is Light3D) return true;
            if (HasCustomLight(child)) return true;
        }
        return false;
    }

    private void AddThemeLights(PlacedSegment placed)
    {
        if (_levelRoot == null) return;
        float halfWidth = placed.Width * 0.5f;
        float centerX = placed.StartX + halfWidth;
        if (placed.Def.Theme == LevelThemes.Inside)
        {
            AddLocalLight(new Vector3(centerX, 2.4f, 0f), new Color("#ffd2a0"), 0.75f, Mathf.Max(5.5f, placed.Width * 0.8f));
        }
        else if (placed.Def.Theme == LevelThemes.Transition)
        {
            bool insideLeft = RoomTypes.InsideOnLeft(placed.Def.RoomType);
            float insideX = placed.StartX + (insideLeft ? halfWidth * 0.5f : halfWidth * 1.5f);
            float outsideX = placed.StartX + (insideLeft ? halfWidth * 1.5f : halfWidth * 0.5f);
            AddLocalLight(new Vector3(insideX, 2.4f, 0f), new Color("#ffd2a0"), 0.65f, Mathf.Max(5f, halfWidth * 0.9f));
            AddLocalLight(new Vector3(outsideX, 2.4f, 0f), new Color("#8fb0ff"), 0.6f, Mathf.Max(5f, halfWidth * 0.9f));
        }
    }

    private void AddLocalLight(Vector3 position, Color color, float energy, float range)
    {
        _levelRoot!.AddChild(new OmniLight3D
        {
            Position = position,
            LightColor = color,
            LightEnergy = energy,
            OmniRange = range,
            ShadowEnabled = false
        });
    }

    private void AddTile(int x, int y, Tile tile, string theme)
    {
        if (_levelRoot == null) return;
        Vector3 position = CellPosition(x, y);
        bool alternate = (x + y) % 2 == 0;
        var colors = Palette(theme);
        if (tile.IsFloor)
        {
            AddBox(_levelRoot, new Vector3(0.92f, 0.08f, 0.92f), position,
                TileMaterial($"floor:{theme}:{alternate}", alternate ? colors.floorA : colors.floorB));
            for (int layer = 0; layer < tile.Height; layer++)
            {
                AddBox(_levelRoot, new Vector3(0.84f, 0.18f, 0.84f), position + new Vector3(0f, 0.13f + layer * 0.18f, 0f),
                    TileMaterial($"raised:{theme}:{alternate}", alternate ? colors.raisedA : colors.raisedB));
            }
        }
        else if (tile.IsWall)
        {
            AddBox(_levelRoot, new Vector3(0.92f, 1.1f, 0.92f), position + new Vector3(0f, 0.51f, 0f),
                TileMaterial($"wall:{theme}:{alternate}", alternate ? colors.wallA : colors.wallB));
            for (int layer = 0; layer < tile.Height; layer++)
            {
                AddBox(_levelRoot, new Vector3(0.84f, 0.18f, 0.84f), position + new Vector3(0f, 1.15f + layer * 0.18f, 0f),
                    TileMaterial($"raised:{theme}:{alternate}", alternate ? colors.raisedA : colors.raisedB));
            }
        }
    }

    // Grimdark stone: cool blue-grey floors with a clear checker, lighter blue-grey walls and a third colour for raised tops.
    private static (Color floorA, Color floorB, Color wallA, Color wallB, Color raisedA, Color raisedB) Palette(string theme)
    {
        if (theme == LevelThemes.Outside)
        {
            return (new Color("#1f2b3f"), new Color("#162032"), new Color("#42597a"), new Color("#38506f"),
                new Color("#6f8db5"), new Color("#5f7ca2"));
        }
        return (new Color("#28364e"), new Color("#1b2537"), new Color("#506480"), new Color("#445873"),
            new Color("#a8864f"), new Color("#927345"));
    }

    /// <summary>Unshaded material for flat props.</summary>
    private StandardMaterial3D Material(string key, Color color)
    {
        if (!_materials.TryGetValue(key, out var material))
        {
            material = new StandardMaterial3D
            {
                AlbedoColor = color,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
            };
            _materials[key] = material;
        }
        return material;
    }

    /// <summary>Lit stone material, so wall fronts, wall tops and floor show different shading in the 3D view.</summary>
    private StandardMaterial3D TileMaterial(string key, Color color)
    {
        if (!_materials.TryGetValue(key, out var material))
        {
            material = new StandardMaterial3D
            {
                AlbedoColor = color,
                Roughness = 0.92f
            };
            _materials[key] = material;
        }
        return material;
    }

    private static void AddBox(Node3D parent, Vector3 size, Vector3 position, Material material)
    {
        parent.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            Position = position,
            MaterialOverride = material
        });
    }

    private Node3D CreateChestNode(int x, int y)
    {
        var root = new Node3D { Position = CellPosition(x, y) };
        AddBox(root, new Vector3(0.62f, 0.32f, 0.46f), new Vector3(0f, 0.2f, 0f), Material("chest:wood", new Color("#6b4526")));
        AddBox(root, new Vector3(0.66f, 0.14f, 0.5f), new Vector3(0f, 0.42f, 0f), Material("chest:lid", new Color("#d9a93f")));
        AddBox(root, new Vector3(0.12f, 0.13f, 0.06f), new Vector3(0f, 0.33f, 0.25f), Material("chest:lock", new Color("#ffe08a")));
        AddLabel(root, "Chest", 0.92f, new Color("#ffd98a"), 20);
        return root;
    }

    /// <summary>
    /// True when the centre of cell (x, y) is really drawn in the room viewport while the player stands
    /// at playerX. It projects the cell through the actual Camera3D at the camera centre for that player
    /// column; the rig only moves along x, so shifting the point by the rig difference gives that view.
    /// </summary>
    public bool IsCellOnScreen(int x, int y, int playerX)
    {
        if (_layout == null || _camera == null || _cameraRig == null) return true;
        float rigShift = _layout.CameraCenterX(playerX) - _cameraRig.Position.X;
        var point = CellScreenPoint(x, y) - new Vector3(rigShift, 0f, 0f);
        if (_camera.IsPositionBehind(point)) return false;
        var viewport = _camera.GetViewport();
        if (viewport == null) return true;
        Vector2 screen = _camera.UnprojectPosition(point);
        return viewport.GetVisibleRect().HasPoint(screen);
    }

    /// <summary>World point at the centre of a cell that the on-screen test projects.</summary>
    private Vector3 CellScreenPoint(int x, int y)
    {
        var cell = CellPosition(x, y);
        cell.Y = LevelCamera.CellCentreHeight;
        return cell;
    }

    /// <summary>World position of a grid cell on the whole level. Height is visual only.</summary>
    public Vector3 CellPosition(int x, int y)
    {
        if (_layout == null) return Vector3.Zero;
        return new Vector3(x, 0f, y - (_layout.BandHeight - 1) / 2f);
    }

    /// <summary>Updates the room view from a state. animate=true plays death fades and corpse pop-ins.</summary>
    public void Sync(GameState state, GameData data, Loc loc, bool animate = false)
    {
        if (!_built) BuildStatic();
        if (_dynamic == null || _layout == null) return;

        var player = state.Actors.FirstOrDefault(a => a.Kind == ActorKinds.Player);
        bool hasPlayer = player != null;
        if (player != null && _cameraRig != null && !_cameraPanning)
            _cameraRig.Position = new Vector3(_layout.CameraCenterX(player.X), 0f, 0f);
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
            node.Root.Visible = !hasPlayer || actor.Kind == ActorKinds.Player || _layout.IsOnScreen(actor.X, actor.Y, player!.X);
            UpdateHealthBar(node.HpFillMesh, node.HpFill, node.HpBarY, actor.Hp, actor.MaxHp);
        }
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
            node.Root.Visible = !hasPlayer || _layout.IsOnScreen(corpse.X, corpse.Y, player!.X);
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
        var root = new Node3D { Name = actor.Id, Position = position };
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

        return new ActorNode
        {
            Root = root,
            Visual = visual,
            Icon = icon,
            Ring = ring,
            HpFillMesh = fillMesh,
            HpFill = fill,
            HpBarY = 1.25f,
            IsPlayer = isPlayer
        };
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
        AddLabel(root, loc.T(corpse.NameKey), 1.12f, new Color("#b9c3d1"), 22);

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

        // The camera pans with the player's step instead of jumping ahead of the token.
        // While it pans, it owns the rig: a Sync from another event must not snap it.
        if (node.IsPlayer && _cameraRig != null)
        {
            if (_cameraPan != null && GodotObject.IsInstanceValid(_cameraPan)) _cameraPan.Kill();
            _cameraPan = null;
            _cameraPanning = false;
            float cameraTo = _layout != null ? _layout.CameraCenterX(x) : 0f;
            if (_layout != null && Mathf.Abs(cameraTo - _cameraRig.Position.X) > 0.001f)
            {
                _cameraPanning = true;
                _cameraPan = _cameraRig.CreateTween();
                _cameraPan.TweenProperty(_cameraRig, "position", new Vector3(cameraTo, 0f, 0f), duration)
                    .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            }
        }

        node.IsMoving = true;
        var tween = node.Root.CreateTween();
        tween.TweenProperty(node.Root, "position", to, duration).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        await ToSignal(tween, Tween.SignalName.Finished);
        if (GodotObject.IsInstanceValid(node.Root)) node.Root.Position = to;
        if (node.IsPlayer && _layout != null && _cameraRig != null)
        {
            if (_cameraPan != null && GodotObject.IsInstanceValid(_cameraPan)) _cameraPan.Kill();
            _cameraPan = null;
            _cameraRig.Position = new Vector3(_layout.CameraCenterX(x), 0f, 0f);
            _cameraPanning = false;
        }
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

    /// <summary>Health bar background draw order. The fill uses a higher priority so it always draws on top.</summary>
    private const int HealthBarBackPriority = 1;
    private const int HealthBarFillPriority = 2;

    private static void AddHealthBar(Node3D parent, out QuadMesh fillMesh, out MeshInstance3D fill, Color fillColor, float y, int hp, int maxHp)
    {
        const float width = 0.92f;
        const float height = 0.16f;
        const float z = 0.02f;

        var bg = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(width, height) },
            MaterialOverride = HealthBarMaterial(new Color("#070a10"), HealthBarBackPriority),
            Position = new Vector3(0, y, z)
        };
        parent.AddChild(bg);

        fillMesh = new QuadMesh { Size = new Vector2(0.01f, height - 0.06f) };
        fill = new MeshInstance3D
        {
            Mesh = fillMesh,
            MaterialOverride = HealthBarMaterial(fillColor, HealthBarFillPriority),
            Position = new Vector3(0, y, z + 0.02f)
        };
        parent.AddChild(fill);
        UpdateHealthBar(fillMesh, fill, y, hp, maxHp);
    }

    /// <summary>
    /// Billboard material for a health bar. It is in the transparent pass with no depth test, so the dark
    /// background and the coloured fill draw over tokens, and the render priority keeps the fill on top.
    /// </summary>
    private static StandardMaterial3D HealthBarMaterial(Color color, int renderPriority) => new()
    {
        AlbedoColor = color,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
        NoDepthTest = true,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        RenderPriority = renderPriority
    };

    private static void UpdateHealthBar(QuadMesh fillMesh, MeshInstance3D fill, float y, int hp, int maxHp)
    {
        const float maxFillWidth = 0.86f;
        const float fillHeight = 0.10f;
        float ratio = maxHp <= 0 ? 0f : Mathf.Clamp((float)hp / maxHp, 0f, 1f);
        float w = maxFillWidth * ratio;
        fill.Visible = w > 0.001f;
        if (w > 0.001f)
        {
            fillMesh.Size = new Vector2(w, fillHeight);
            fill.Position = new Vector3(-maxFillWidth / 2f + w / 2f, y, 0.04f);
        }
    }

    private static void AddLabel(Node3D parent, string text, float y, Color color, int fontSize = 28)
    {
        var label = new Label3D
        {
            Text = text,
            FontSize = fontSize,
            PixelSize = 0.0048f,
            Modulate = color,
            OutlineSize = 8,
            OutlineModulate = new Color("#070a10"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Position = new Vector3(0, y, 0.03f)
        };
        parent.AddChild(label);
    }
}
