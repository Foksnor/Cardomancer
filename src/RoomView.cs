using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>Simple angled 3D test room: grid cells, white icon tokens, health bars.</summary>
public partial class RoomView : Node3D
{
    private Node3D? _dynamic;
    private bool _built;
    private Camera3D? _camera;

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
        var worldEnv = new WorldEnvironment { Environment = env };
        AddChild(worldEnv);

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

    public void Sync(GameState state, GameData data, Loc loc)
    {
        if (!_built) BuildStatic();
        if (_dynamic == null) return;
        foreach (var child in _dynamic.GetChildren())
            child.QueueFree();

        float w = state.GridWidth;
        float h = state.GridHeight;

        // Base slab.
        var slab = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(w + 0.35f, 0.12f, h + 0.35f) },
            Position = new Vector3(0, -0.09f, 0),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#060910"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }
        };
        _dynamic.AddChild(slab);

        var tileA = new StandardMaterial3D { AlbedoColor = new Color("#232d40"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var tileB = new StandardMaterial3D { AlbedoColor = new Color("#1c2535"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var boxMesh = new BoxMesh { Size = new Vector3(0.92f, 0.08f, 0.92f) };
        for (int x = 0; x < state.GridWidth; x++)
        {
            for (int y = 0; y < state.GridHeight; y++)
            {
                var tile = new MeshInstance3D
                {
                    Mesh = boxMesh,
                    MaterialOverride = (x + y) % 2 == 0 ? tileA : tileB,
                    Position = CellWorld(state, x, y)
                };
                _dynamic.AddChild(tile);
            }
        }

        // Activate camera if it is not current (new viewport).
        if (_camera != null && !_camera.Current) _camera.MakeCurrent();

        // Actors as white icon tokens with health bars.
        foreach (var actor in state.Actors)
        {
            if (!actor.Alive) continue;
            var root = new Node3D { Position = CellWorld(state, actor.X, actor.Y) };
            _dynamic.AddChild(root);

            bool isPlayer = actor.Kind == ActorKinds.Player;
            Color ringColor = isPlayer ? new Color("#3f8fd1") : new Color("#d9534f");
            var ring = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.4f, BottomRadius = 0.4f, Height = 0.06f },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = ringColor.Darkened(0.25f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
                Position = new Vector3(0, 0.08f, 0)
            };
            root.AddChild(ring);

            var icon = new Sprite3D
            {
                Texture = IconLibrary.Get(isPlayer ? "player" : "enemy"),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Shaded = false,
                Modulate = Colors.White,
                PixelSize = 0.0115f,
                Position = new Vector3(0, 0.62f, 0)
            };
            root.AddChild(icon);

            AddHealthBar(root, actor.Hp, actor.MaxHp, isPlayer ? new Color("#4cc38a") : new Color("#e5534b"), 1.25f);
            AddLabel(root, loc.T(actor.NameKey), 1.62f, Colors.White);
        }

        // Corpses: dim white tokens, 1 HP.
        foreach (var corpse in state.Corpses)
        {
            if (corpse.Hp <= 0) continue;
            var root = new Node3D { Position = CellWorld(state, corpse.X, corpse.Y) };
            _dynamic.AddChild(root);

            var icon = new Sprite3D
            {
                Texture = IconLibrary.Get("corpse"),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Shaded = false,
                Modulate = new Color(0.72f, 0.76f, 0.84f, 0.95f),
                PixelSize = 0.0085f,
                Position = new Vector3(0, 0.36f, 0)
            };
            root.AddChild(icon);

            AddHealthBar(root, corpse.Hp, corpse.MaxHp, new Color("#9aa7b8"), 0.85f);
            AddLabel(root, loc.T(corpse.NameKey), 1.12f, new Color("#b9c3d1"), 22);
        }
    }

    private static Vector3 CellWorld(GameState state, int x, int y)
    {
        return new Vector3(x - (state.GridWidth - 1) / 2f, 0f, y - (state.GridHeight - 1) / 2f);
    }

    private static void AddHealthBar(Node3D parent, int hp, int maxHp, Color fillColor, float y)
    {
        float width = 0.86f;
        float height = 0.13f;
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

        float ratio = maxHp <= 0 ? 0f : Mathf.Clamp((float)hp / maxHp, 0f, 1f);
        if (ratio > 0f)
        {
            float fillWidth = (width - 0.05f) * ratio;
            var fill = new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new Vector2(fillWidth, height - 0.05f) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = fillColor,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
                    NoDepthTest = true
                },
                Position = new Vector3(-(width - 0.05f) / 2f + fillWidth / 2f, y, z + 0.02f)
            };
            parent.AddChild(fill);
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
