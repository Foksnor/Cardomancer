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

    private static readonly Color ActorIconColor = new("#ffe6b8");
    private static readonly Color CorpseIconColor = new(0.82f, 0.78f, 0.72f, 0.95f);

    private sealed class CandleNode
    {
        public OmniLight3D Light = null!;
        public MeshInstance3D Flame = null!;
        public float BaseEnergy;
        public float Range;
        public float Phase;
        public Vector3 FlameHome;
    }

    private Node3D? _dynamic;
    private Node3D? _tilesRoot;
    private int _tilesW;
    private int _tilesH;
    private bool _built;
    private Camera3D? _camera;
    private int _gridWidth = 6;
    private int _gridHeight = 6;
    private double _time;
    private Vector3 _cameraHome;
    private readonly List<CandleNode> _candles = new();
    private readonly Dictionary<string, ActorNode> _actors = new();
    private readonly Dictionary<int, CorpseNode> _corpses = new();

    public override void _Ready()
    {
        BuildStatic();
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        float t = (float)_time;
        for (int i = 0; i < _candles.Count; i++)
        {
            var c = _candles[i];
            if (!GodotObject.IsInstanceValid(c.Light) || !GodotObject.IsInstanceValid(c.Flame)) continue;
            float flicker = 0.86f + 0.10f * Mathf.Sin(t * 8.7f + c.Phase) + 0.05f * Mathf.Sin(t * 17.3f + c.Phase * 2.1f) + 0.03f * Mathf.Sin(t * 3.1f + c.Phase);
            c.Light.LightEnergy = c.BaseEnergy * flicker;
            c.Light.OmniRange = c.Range * (0.97f + 0.03f * flicker);
            c.Flame.Position = c.FlameHome + new Vector3(Mathf.Sin(t * 6.1f + c.Phase) * 0.012f, 0f, 0f);
            c.Flame.Scale = new Vector3(1f, 0.9f + 0.16f * flicker, 1f);
        }
        if (_camera != null && GodotObject.IsInstanceValid(_camera))
        {
            _camera.Position = _cameraHome + new Vector3(Mathf.Sin(t * 0.13f) * 0.10f, Mathf.Sin(t * 0.21f) * 0.045f, 0f);
            _camera.LookAt(new Vector3(0f, 0.15f, -0.35f), Vector3.Up);
        }
        int idx = 0;
        foreach (var node in _actors.Values)
        {
            if (node.Icon == null || !GodotObject.IsInstanceValid(node.Icon)) continue;
            idx++;
            node.Icon.Position = new Vector3(0f, 0.62f + Mathf.Sin(t * 1.5f + idx * 1.9f) * 0.028f, 0f);
        }
    }

    private void BuildStatic()
    {
        if (_built) return;
        _built = true;

        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0f, 0f, 0f, 0f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("#d8b894"),
            AmbientLightEnergy = 0.72f
        };
        AddChild(new WorldEnvironment { Environment = env });

        var light = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-54f, -28f, 0f),
            LightEnergy = 0.58f,
            LightColor = new Color("#ffd6a0"),
            ShadowEnabled = false
        };
        AddChild(light);

        _cameraHome = new Vector3(0f, 6.9f, 7.6f);
        _camera = new Camera3D
        {
            Fov = 38f,
            Position = _cameraHome,
            Current = true
        };
        AddChild(_camera);
        _camera.LookAt(new Vector3(0f, 0.15f, -0.35f), Vector3.Up);

        _dynamic = new Node3D { Name = "Dynamic" };
        AddChild(_dynamic);
        AddCandles();
        AddMotes();
    }

    private void AddCandles()
    {
        var wax = new StandardMaterial3D { AlbedoColor = new Color("#e9d6b2"), Roughness = 0.85f };
        var brass = new StandardMaterial3D { AlbedoColor = new Color("#b38d4c"), Metallic = 0.6f, Roughness = 0.4f };
        var flameMat = new StandardMaterial3D
        {
            AlbedoColor = new Color("#fff0b8"),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        (Vector3 pos, float[] heights)[] clusters =
        {
            (new Vector3(-4.55f, 0.04f, 2.55f), new[] { 0.42f, 0.62f, 0.34f }),
            (new Vector3(4.55f, 0.04f, 2.55f), new[] { 0.38f, 0.66f, 0.48f, 0.30f }),
            (new Vector3(-4.55f, 0.04f, -1.3f), new[] { 0.44f, 0.66f, 0.36f }),
            (new Vector3(4.55f, 0.04f, -1.3f), new[] { 0.40f, 0.68f, 0.46f })
        };
        int phase = 0;
        foreach (var (pos, heights) in clusters)
        {
            var root = new Node3D { Position = pos, Name = "Candelabra" };
            AddChild(root);
            float spread = 0.18f;
            for (int i = 0; i < heights.Length; i++)
            {
                float h = heights[i];
                float ox = (i - (heights.Length - 1) * 0.5f) * spread;
                float oz = (i % 2 == 0 ? 0.06f : -0.06f);
                var stick = new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.048f, Height = h, RadialSegments = 8 },
                    MaterialOverride = wax,
                    Position = new Vector3(ox, h * 0.5f, oz)
                };
                root.AddChild(stick);
                var cup = new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.075f, BottomRadius = 0.05f, Height = 0.05f, RadialSegments = 10 },
                    MaterialOverride = brass,
                    Position = new Vector3(ox, 0.03f, oz)
                };
                root.AddChild(cup);
                Vector3 flameHome = pos + new Vector3(ox, h + 0.07f, oz);
                var flame = new MeshInstance3D
                {
                    Mesh = new SphereMesh { Radius = 0.052f, Height = 0.17f, RadialSegments = 8, Rings = 4 },
                    MaterialOverride = flameMat,
                    Position = flameHome
                };
                AddChild(flame);
                var omni = new OmniLight3D
                {
                    Position = flameHome + new Vector3(0f, 0.08f, 0.05f),
                    LightColor = new Color("#ffab52"),
                    LightEnergy = 1.8f,
                    OmniRange = 3.4f,
                    ShadowEnabled = false
                };
                AddChild(omni);
                _candles.Add(new CandleNode { Light = omni, Flame = flame, BaseEnergy = 1.8f, Range = 3.4f, Phase = 0.9f + phase * 1.37f, FlameHome = flameHome });
                phase++;
            }
            var foot = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.10f, BottomRadius = 0.22f, Height = 0.14f, RadialSegments = 8 },
                MaterialOverride = brass,
                Position = new Vector3(0f, 0.07f, 0f)
            };
            root.AddChild(foot);
        }
    }

    private void AddMotes()
    {
        var moteMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(1f, 0.80f, 0.46f, 0.75f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true
        };
        var motes = new CpuParticles3D
        {
            Name = "CandleMotes",
            Amount = 46,
            Lifetime = 9.0,
            Preprocess = 9.0,
            Position = new Vector3(0f, 1.5f, 0.4f),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(4.4f, 1.1f, 2.6f),
            Direction = new Vector3(0.15f, -0.45f, 0f),
            Spread = 70f,
            Gravity = new Vector3(0f, -0.035f, 0f),
            InitialVelocityMin = 0.03f,
            InitialVelocityMax = 0.16f,
            ScaleAmountMin = 0.6f,
            ScaleAmountMax = 1.4f,
            Color = Kerk.Candle,
            Mesh = new SphereMesh { Radius = 0.022f, Height = 0.044f, RadialSegments = 6, Rings = 3, Material = moteMat }
        };
        AddChild(motes);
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
            Mesh = new BoxMesh { Size = new Vector3(width + 3.4f, 0.22f, height + 1.6f) },
            Position = new Vector3(0f, -0.16f, 0.2f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#0a0709"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }
        };
        _tilesRoot.AddChild(slab);

        var tileA = new StandardMaterial3D { AlbedoColor = new Color("#5c4d40"), Roughness = 0.92f };
        var tileB = new StandardMaterial3D { AlbedoColor = new Color("#403633"), Roughness = 0.95f };
        var grout = new StandardMaterial3D { AlbedoColor = new Color("#171214"), Roughness = 1f };
        var runner = new StandardMaterial3D { AlbedoColor = new Color("#5c1420"), Roughness = 0.9f };
        var runnerEdge = new StandardMaterial3D { AlbedoColor = new Color("#b38d4c"), Roughness = 0.55f, Metallic = 0.35f };

        var boxMesh = new BoxMesh { Size = new Vector3(0.90f, 0.075f, 0.90f) };
        var groutMesh = new BoxMesh { Size = new Vector3(0.98f, 0.03f, 0.98f) };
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
                var seam = new MeshInstance3D
                {
                    Mesh = groutMesh,
                    MaterialOverride = grout,
                    Position = CellPosition(x, y) + new Vector3(0f, -0.045f, 0f)
                };
                _tilesRoot.AddChild(seam);
            }
        }

        // Crimson runner with gilt borders along the centre row, where Knevelaar starts.
        float aisleZ = 2f - (height - 1) / 2f;
        var carpet = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(width - 0.1f, 0.018f, 0.76f) },
            Position = new Vector3(0f, 0.044f, aisleZ),
            MaterialOverride = runner
        };
        _tilesRoot.AddChild(carpet);
        foreach (float dz in new[] { -0.40f, 0.40f })
        {
            var trim = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(width - 0.1f, 0.022f, 0.035f) },
                Position = new Vector3(0f, 0.046f, aisleZ + dz),
                MaterialOverride = runnerEdge
            };
            _tilesRoot.AddChild(trim);
        }
    }

    /// <summary>World position of a grid cell. Uses the current grid size.</summary>
    public Vector3 CellPosition(int x, int y)
    {
        return new Vector3(x - (_gridWidth - 1) / 2f, 0f, y - (_gridHeight - 1) / 2f);
    }

    /// <summary>Updates the room view from a state. animate=true plays death fades and corpse pop-ins.</summary>
    public void Sync(GameState state, GameData data, Loc loc, bool animate = false)
    {
        if (!_built) BuildStatic();
        if (_dynamic == null) return;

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
        Color ringColor = isPlayer ? new Color("#c9a45c") : new Color("#8a1f2b");
        Color glowColor = isPlayer ? new Color(1f, 0.76f, 0.38f, 0.85f) : new Color(0.85f, 0.16f, 0.22f, 0.8f);
        var halo = new Sprite3D
        {
            Texture = IconLibrary.Get("actor_glow"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Shaded = false,
            Modulate = glowColor,
            PixelSize = 0.0145f,
            Position = new Vector3(0, 0.66f, -0.04f)
        };
        visual.AddChild(halo);

        var ring = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.44f, BottomRadius = 0.44f, Height = 0.07f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = ringColor, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            Position = new Vector3(0, 0.075f, 0)
        };
        visual.AddChild(ring);
        var ringInset = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.34f, BottomRadius = 0.34f, Height = 0.08f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#140d10"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            Position = new Vector3(0, 0.08f, 0)
        };
        visual.AddChild(ringInset);

        var icon = new Sprite3D
        {
            Texture = IconLibrary.Get(isPlayer ? "player" : "enemy"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Shaded = false,
            Modulate = isPlayer ? new Color("#fff0cc") : new Color("#f0d6c8"),
            PixelSize = 0.0125f,
            Position = new Vector3(0, 0.62f, 0)
        };
        visual.AddChild(icon);

        AddHealthBar(visual, out var fillMesh, out var fill, isPlayer ? new Color("#d8b25a") : new Color("#c64a4a"), 1.25f, actor.Hp, actor.MaxHp);
        AddLabel(visual, loc.T(actor.NameKey), isPlayer ? 1.74f : 1.58f, isPlayer ? Kerk.GoldBright : Kerk.Ivory, 24);

        return new ActorNode
        {
            Root = root,
            Visual = visual,
            Icon = icon,
            Ring = ring,
            HpFillMesh = fillMesh,
            HpFill = fill,
            HpBarY = 1.25f
        };
    }

    private CorpseNode CreateCorpseNode(CorpseState corpse, Loc loc, Vector3 position, bool animate)
    {
        var root = new Node3D { Position = position };

        var dust = new Sprite3D
        {
            Texture = IconLibrary.Get("actor_glow"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Shaded = false,
            Modulate = new Color(0.62f, 0.52f, 0.72f, 0.55f),
            PixelSize = 0.010f,
            Position = new Vector3(0, 0.38f, -0.04f)
        };
        root.AddChild(dust);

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

        AddHealthBar(root, out var fillMesh, out var fill, new Color("#9a8f86"), 0.85f, corpse.Hp, corpse.MaxHp);
        AddLabel(root, loc.T(corpse.NameKey), 1.12f, new Color("#cbbfae"), 22);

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

    private static void AddLabel(Node3D parent, string text, float y, Color color, int fontSize = 28)
    {
        var label = new Label3D
        {
            Text = text,
            Font = Kerk.HeadingBold(),
            FontSize = fontSize,
            PixelSize = 0.0048f,
            Modulate = color,
            OutlineSize = 9,
            OutlineModulate = new Color("#0b0709"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Position = new Vector3(0, y, 0.03f)
        };
        parent.AddChild(label);
    }
}
