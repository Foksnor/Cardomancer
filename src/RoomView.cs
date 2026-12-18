using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// Layered paper-cut heath board: painted sage tiles on a peat-and-moss base, drifting fog,
/// folk tokens for actors, stitched health bars and petal bursts on death.
/// </summary>
public partial class RoomView : Node3D
{
    private sealed class ActorNode
    {
        public Node3D Root = null!;
        public Node3D Visual = null!;
        public Sprite3D Icon = null!;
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

    private const string FogShaderCode = @"
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix;
uniform vec4 fog_color : source_color = vec4(0.86, 0.89, 0.85, 1.0);
uniform float density = 0.5;
uniform float speed = 0.035;
uniform float frequency = 1.4;
uniform float seed = 0.0;
uniform float edge_fade = 0.28;
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
    vec2 i = floor(p); vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}
float fbm(vec2 p) {
    float v = 0.0; float a = 0.5;
    for (int i = 0; i < 4; i++) { v += a * noise(p); p = p * 2.03 + vec2(17.0, 9.0); a *= 0.5; }
    return v;
}
void fragment() {
    vec2 uv = UV;
    vec2 p = vec2(uv.x * frequency * 3.0 + TIME * speed + seed, uv.y * frequency + seed * 0.7);
    float n = fbm(p);
    n = smoothstep(0.32, 0.82, n);
    float fade = smoothstep(0.0, edge_fade, uv.x) * smoothstep(1.0, 1.0 - edge_fade, uv.x)
        * smoothstep(0.0, 0.24, uv.y) * smoothstep(1.0, 0.76, uv.y);
    ALBEDO = fog_color.rgb;
    ALPHA = clamp(n * density * fade, 0.0, 1.0);
}";

    private static readonly Color ActorIconColor = Colors.White;
    private static readonly Color CorpseIconColor = new(0.78f, 0.82f, 0.78f, 0.95f);
    private static readonly Color PlayerBase = new("#39493a");
    private static readonly Color EnemyBase = new("#4c3a63");
    private static readonly Color PlayerRing = new("#d3a045");
    private static readonly Color EnemyRing = new("#c9b4dd");
    private static readonly Color PlayerHp = new("#8ea57f");
    private static readonly Color EnemyHp = new("#b18fcf");

    private Node3D? _dynamic;
    private Node3D? _tilesRoot;
    private Node3D? _fogRoot;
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
            BackgroundMode = Godot.Environment.BGMode.ClearColor,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("#e9e2d2"),
            AmbientLightEnergy = 1.0f
        };
        AddChild(new WorldEnvironment { Environment = env });

        var light = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-58, -28, 0),
            LightEnergy = 1.05f,
            LightColor = new Color("#fff1d6"),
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
        BuildFog();
    }

    private static ShaderMaterial FogMaterial(float density, float speed, float seed, float frequency, float edgeFade, Color color)
    {
        var shader = new Shader { Code = FogShaderCode };
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter("density", density);
        material.SetShaderParameter("speed", speed);
        material.SetShaderParameter("seed", seed);
        material.SetShaderParameter("frequency", frequency);
        material.SetShaderParameter("edge_fade", edgeFade);
        material.SetShaderParameter("fog_color", color);
        return material;
    }

    private void BuildFog()
    {
        _fogRoot = new Node3D { Name = "Fog" };
        AddChild(_fogRoot);

        // Mist rolling across the far heath behind the board.
        _fogRoot.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(18f, 3.4f), Material = FogMaterial(0.6f, 0.03f, 0.7f, 1.2f, 0.3f, new Color(0.88f, 0.9f, 0.86f)) },
            Position = new Vector3(0f, 1.05f, -3.3f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        // Low ground mist drifting over the tiles.
        _fogRoot.AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(17f, 10f), Material = FogMaterial(0.34f, 0.022f, 2.3f, 1.5f, 0.3f, new Color(0.9f, 0.91f, 0.87f)) },
            Position = new Vector3(0f, 0.16f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        // A thin wisp in front of the board edge for depth.
        _fogRoot.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(16f, 2.2f), Material = FogMaterial(0.26f, 0.045f, 5.1f, 1.1f, 0.35f, new Color(0.86f, 0.87f, 0.84f)) },
            Position = new Vector3(0f, 0.55f, 2.9f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    private static StandardMaterial3D Flat(Color color)
    {
        return new StandardMaterial3D { AlbedoColor = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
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

        // Three stacked paper layers: moss, peat, then the painted heath tiles.
        _tilesRoot.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(width + 0.9f, 0.1f, height + 0.9f) },
            Position = new Vector3(0f, -0.2f, 0f),
            MaterialOverride = Flat(new Color("#39493a"))
        });
        _tilesRoot.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(width + 0.42f, 0.1f, height + 0.42f) },
            Position = new Vector3(0f, -0.11f, 0f),
            MaterialOverride = Flat(new Color("#3a302b"))
        });

        var tileA = Flat(new Color("#b9c1ab"));
        var tileB = Flat(new Color("#a9b39f"));
        var tileRim = Flat(new Color("#7f8c78"));
        var heatherA = Flat(new Color("#7a5f97"));
        var heatherB = Flat(new Color("#a58cbe"));
        var ochreDot = Flat(new Color("#d3a045"));
        var boxMesh = new BoxMesh { Size = new Vector3(0.9f, 0.055f, 0.9f) };
        var rimMesh = new BoxMesh { Size = new Vector3(0.95f, 0.035f, 0.95f) };
        var dotMesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.04f, Height = 0.03f, RadialSegments = 8 };
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 cell = CellPosition(x, y);
                _tilesRoot.AddChild(new MeshInstance3D
                {
                    Mesh = rimMesh,
                    MaterialOverride = tileRim,
                    Position = cell + new Vector3(0f, -0.015f, 0f)
                });
                _tilesRoot.AddChild(new MeshInstance3D
                {
                    Mesh = boxMesh,
                    MaterialOverride = (x + y) % 2 == 0 ? tileA : tileB,
                    Position = cell
                });
                // Sparse heather and ochre blossoms stitched onto the heath tiles.
                int pattern = (x * 7 + y * 13) % 5;
                if (pattern != 0) continue;
                float side = (x + y) % 2 == 0 ? 1f : -1f;
                _tilesRoot.AddChild(new MeshInstance3D { Mesh = dotMesh, MaterialOverride = heatherA, Position = cell + new Vector3(0.28f * side, 0.04f, -0.26f) });
                _tilesRoot.AddChild(new MeshInstance3D { Mesh = dotMesh, MaterialOverride = heatherB, Position = cell + new Vector3(0.20f * side, 0.04f, -0.33f) });
                _tilesRoot.AddChild(new MeshInstance3D { Mesh = dotMesh, MaterialOverride = ochreDot, Position = cell + new Vector3(0.33f * side, 0.04f, -0.16f) });
            }
        }
    }

    /// <summary>World position of a grid cell. Uses the current grid size.</summary>
    public Vector3 CellPosition(int x, int y)
    {
        return new Vector3(x - (_gridWidth - 1) / 2f, 0f, y - (_gridHeight - 1) / 2f);
    }

    /// <summary>Updates the room view from a state. animate=true plays death fades, petal bursts and corpse pop-ins.</summary>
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
            {
                SpawnPetals(node.Root.Position + new Vector3(0f, 0.55f, 0f), node.IsPlayer ? PlayerRing : EnemyRing);
                ShrinkThenFree(node.Root, node.Visual, Anim.DeathAnim);
            }
            else
            {
                node.Root.QueueFree();
            }
        }

        // Corpses: quiet mist tokens, 1 HP.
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
            {
                SpawnPetals(node.Root.Position + new Vector3(0f, 0.35f, 0f), HeideStyle.MistDim);
                ShrinkThenFree(node.Root, node.Root, Anim.DeathAnim * 0.8);
            }
            else
            {
                node.Root.QueueFree();
            }
        }
    }

    private ActorNode CreateActorNode(ActorState actor, Loc loc, Vector3 position)
    {
        var root = new Node3D { Position = position };
        var visual = new Node3D();
        root.AddChild(visual);

        bool isPlayer = actor.Kind == ActorKinds.Player;
        // Painted wooden token: dark disc with a bright folk ring.
        visual.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 0.38f, BottomRadius = 0.4f, Height = 0.06f },
            MaterialOverride = Flat(isPlayer ? PlayerBase : EnemyBase),
            Position = new Vector3(0f, 0.1f, 0f)
        });
        visual.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.33f, OuterRadius = 0.42f, Rings = 28, RingSegments = 10 },
            MaterialOverride = Flat(isPlayer ? PlayerRing : EnemyRing),
            Position = new Vector3(0f, 0.125f, 0f),
            Scale = new Vector3(1f, 0.55f, 1f)
        });

        var icon = new Sprite3D
        {
            Texture = IconLibrary.Get(isPlayer ? "player" : "enemy"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Shaded = false,
            Modulate = ActorIconColor,
            PixelSize = 0.0118f,
            Position = new Vector3(0f, 0.66f, 0f)
        };
        visual.AddChild(icon);

        AddHealthBar(visual, out var fillMesh, out var fill, isPlayer ? PlayerHp : EnemyHp, 1.32f, actor.Hp, actor.MaxHp);
        AddLabel(visual, loc.T(actor.NameKey), 1.72f, isPlayer ? HeideStyle.Bone : HeideStyle.Fog);

        return new ActorNode
        {
            Root = root,
            Visual = visual,
            Icon = icon,
            HpFillMesh = fillMesh,
            HpFill = fill,
            HpBarY = 1.32f,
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
            PixelSize = 0.0092f,
            Position = new Vector3(0f, 0.4f, 0f)
        };
        root.AddChild(icon);

        AddHealthBar(root, out var fillMesh, out var fill, HeideStyle.MistDim, 0.86f, corpse.Hp, corpse.MaxHp);
        AddLabel(root, loc.T(corpse.NameKey), 1.16f, HeideStyle.MistDim, 22);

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
            HpBarY = 0.86f
        };
    }

    /// <summary>A small burst of ochre and heather petals when an actor leaves the board.</summary>
    private void SpawnPetals(Vector3 position, Color accent)
    {
        Color[] colors = { HeideStyle.Ochre, accent, HeideStyle.HeatherLight, HeideStyle.Bone };
        for (int i = 0; i < colors.Length; i++)
        {
            var material = new StandardMaterial3D
            {
                AlbedoColor = colors[i],
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled
            };
            var petals = new CpuParticles3D
            {
                Amount = 7,
                Lifetime = (float)Anim.DeathPetalLife,
                OneShot = true,
                Explosiveness = 0.9f,
                Direction = Vector3.Up,
                Spread = 180f,
                InitialVelocityMin = 0.9f + i * 0.15f,
                InitialVelocityMax = 2.4f + i * 0.25f,
                Gravity = new Vector3(0f, -2.8f, 0f),
                ScaleAmountMin = 0.55f,
                ScaleAmountMax = 1.15f,
                AngularVelocityMin = -220f,
                AngularVelocityMax = 220f,
                Mesh = new QuadMesh { Size = new Vector2(0.12f, 0.075f), Material = material },
                Position = position + new Vector3((i - 1.5f) * 0.06f, 0f, 0f),
                Emitting = true
            };
            AddChild(petals);
            var timer = GetTree().CreateTimer(Anim.DeathPetalLife + 0.25);
            timer.Timeout += () =>
            {
                if (GodotObject.IsInstanceValid(petals)) petals.QueueFree();
            };
        }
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
        Vector3 hit = dir * Anim.LungeDistance + Vector3.Up * 0.16f;
        var visual = node.Visual;
        var tween = visual.CreateTween();
        tween.TweenProperty(visual, "position", hit, outDuration).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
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

    private static StandardMaterial3D BarMaterial(Color color, int priority)
    {
        return new StandardMaterial3D
        {
            AlbedoColor = color,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            RenderPriority = priority
        };
    }

    private static void AddHealthBar(Node3D parent, out QuadMesh fillMesh, out MeshInstance3D fill, Color fillColor, float y, int hp, int maxHp)
    {
        const float width = 0.94f;
        const float height = 0.15f;
        const float z = 0.02f;

        // Render priority keeps the bone frame, dark cloth and coloured fill in order
        // even though the billboarded bar ignores depth.
        var frame = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(width + 0.06f, height + 0.06f) },
            MaterialOverride = BarMaterial(new Color("#e5d8bd"), 1),
            Position = new Vector3(0, y, z - 0.005f)
        };
        parent.AddChild(frame);

        var bg = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(width, height) },
            MaterialOverride = BarMaterial(new Color("#241f26"), 2),
            Position = new Vector3(0, y, z)
        };
        parent.AddChild(bg);

        fillMesh = new QuadMesh { Size = new Vector2(0.01f, height - 0.06f) };
        fill = new MeshInstance3D
        {
            Mesh = fillMesh,
            MaterialOverride = BarMaterial(fillColor, 3),
            Position = new Vector3(0, y, z + 0.02f)
        };
        parent.AddChild(fill);
        UpdateHealthBar(fillMesh, fill, y, hp, maxHp);
    }

    private static void UpdateHealthBar(QuadMesh fillMesh, MeshInstance3D fill, float y, int hp, int maxHp)
    {
        const float maxFillWidth = 0.82f;
        const float fillHeight = 0.085f;
        float ratio = maxHp <= 0 ? 0f : Mathf.Clamp((float)hp / maxHp, 0f, 1f);
        float w = maxFillWidth * ratio;
        fill.Visible = w > 0.001f;
        if (w > 0.001f)
        {
            fillMesh.Size = new Vector2(w, fillHeight);
            fill.Position = new Vector3(-maxFillWidth / 2f + w / 2f, y, 0.04f);
        }
    }

    private static void AddLabel(Node3D parent, string text, float y, Color color, int fontSize = 26)
    {
        var label = new Label3D
        {
            Text = text,
            Font = HeideStyle.BodyBold,
            FontSize = fontSize,
            PixelSize = 0.005f,
            Modulate = color,
            OutlineSize = 10,
            OutlineModulate = new Color("#211d20"),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Position = new Vector3(0, y, 0.03f)
        };
        parent.AddChild(label);
    }
}
