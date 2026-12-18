using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// The "Nachtrit" board: a woodcut heath under a deep night sky. Knevelaar and the ghouls stand
/// on a hand-printed 6x6 grid, with a pale moon, flying bucks, a gallows and a distant church spire.
/// </summary>
public partial class RoomView : Control
{
    private sealed class BuckRider
    {
        public float X;
        public float Speed;
        public float Y;
        public float Scale;
        public bool FacingRight;
        public bool CarriesRider;
        public int Seed;
    }

    private static readonly Vector2 FootOffset = new(RoomActor.AnchorX, RoomActor.AnchorY);

    private int _gridWidth = 6;
    private int _gridHeight = 6;
    private float _time;
    private float _ambientTimer;
    private readonly Dictionary<string, RoomActor> _actors = new();
    private readonly Dictionary<string, bool> _moving = new();
    private readonly Dictionary<int, RoomActor> _corpses = new();
    private readonly List<BuckRider> _bucks = new();
    private readonly (float X, float Y, float Size, float Phase, int Kind)[] _stars = BuildStars();
    private Control _actorRoot = null!;
    private RoomFx _fx = null!;

    public RoomView()
    {
        Size = new Vector2(1280f, 412f);
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    public override void _Ready()
    {
        _actorRoot = new Control { MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(1280f, 412f) };
        AddChild(_actorRoot);
        _fx = new RoomFx();
        AddChild(_fx);

        _bucks.Add(new BuckRider { X = 980f, Speed = 16f, Y = 76f, Scale = 0.78f, FacingRight = false, CarriesRider = true, Seed = 1 });
        _bucks.Add(new BuckRider { X = 1120f, Speed = 11f, Y = 118f, Scale = 0.55f, FacingRight = false, CarriesRider = true, Seed = 2 });
        _bucks.Add(new BuckRider { X = 640f, Speed = 22f, Y = 42f, Scale = 0.48f, FacingRight = true, CarriesRider = false, Seed = 3 });
        _bucks.Add(new BuckRider { X = 300f, Speed = 14f, Y = 60f, Scale = 0.62f, FacingRight = false, CarriesRider = true, Seed = 4 });
    }

    private static (float X, float Y, float Size, float Phase, int Kind)[] BuildStars()
    {
        var stars = new (float, float, float, float, int)[74];
        for (int i = 0; i < stars.Length; i++)
        {
            float x = Nachtrit.Hash(i * 17 + 1) * 1280f;
            float y = 8f + Nachtrit.Hash(i * 31 + 3) * 268f;
            float size = 0.8f + Nachtrit.Hash(i * 7 + 5) * 2.6f;
            stars[i] = (x, y, size, Nachtrit.Hash(i * 13) * Mathf.Tau, i % 5 == 0 ? 1 : 0);
        }
        return stars;
    }

    // ------------------------------------------------------------------ grid and sync

    /// <summary>Screen position of a grid cell centre.</summary>
    public Vector2 CellPosition(int x, int y)
    {
        float sx = 188f + x * 136f + (y - (_gridHeight - 1) / 2f) * 7f;
        float sy = 102f + y * 45f - (x - (_gridWidth - 1) / 2f) * 3f;
        return new Vector2(sx, sy);
    }

    public void Sync(GameState state, GameData data, Loc loc, bool animate = false)
    {
        _gridWidth = state.GridWidth;
        _gridHeight = state.GridHeight;
        QueueRedraw();

        var aliveIds = new HashSet<string>();
        var cellTotals = new Dictionary<(int, int), int>();
        foreach (var actor in state.Actors)
        {
            if (!actor.Alive) continue;
            cellTotals.TryGetValue((actor.X, actor.Y), out int seen);
            cellTotals[(actor.X, actor.Y)] = seen + 1;
        }
        var cellSeen = new Dictionary<(int, int), int>();
        foreach (var actor in state.Actors)
        {
            if (!actor.Alive) continue;
            aliveIds.Add(actor.Id);
            // When two actors share a cell, lean them apart so both figures stay readable.
            cellSeen.TryGetValue((actor.X, actor.Y), out int ordinal);
            cellSeen[(actor.X, actor.Y)] = ordinal + 1;
            Vector2 offset = cellTotals[(actor.X, actor.Y)] > 1
                ? (ordinal == 0 ? new Vector2(-19f, -1f) : new Vector2(16f + (ordinal - 1) * 17f, 2f))
                : Vector2.Zero;
            Vector2 home = CellPosition(actor.X, actor.Y) - FootOffset + offset;
            if (!_actors.TryGetValue(actor.Id, out var node))
            {
                node = new RoomActor { Position = home };
                node.Configure(actor, loc.T(actor.NameKey));
                _actorRoot.AddChild(node);
                _actors[actor.Id] = node;
            }
            else
            {
                node.Configure(actor, loc.T(actor.NameKey));
            }
            if (!IsMoving(actor.Id))
                node.Position = home;
            node.PlateLift = cellTotals[(actor.X, actor.Y)] > 1 && ordinal > 0 ? -22f : 0f;
            node.UpdateHp(actor.Hp, actor.MaxHp);
        }
        foreach (var id in _actors.Keys.ToList())
        {
            if (aliveIds.Contains(id)) continue;
            var node = _actors[id];
            _actors.Remove(id);
            _moving.Remove(id);
            if (animate)
            {
                _fx.Feathers(node.Position + FootOffset + new Vector2(0f, -46f), 10);
                _fx.Splat(node.Position + FootOffset + new Vector2(0f, -40f), Nachtrit.Ink, 10);
                ShrinkThenFree(node, Anim.DeathAnim);
            }
            else
            {
                node.QueueFree();
            }
        }

        var corpseIds = new HashSet<int>();
        foreach (var corpse in state.Corpses)
        {
            if (corpse.Hp <= 0) continue;
            corpseIds.Add(corpse.Id);
            if (!_corpses.TryGetValue(corpse.Id, out var node))
            {
                node = new RoomActor { Position = CellPosition(corpse.X, corpse.Y) - FootOffset };
                node.ConfigureCorpse(corpse, loc.T(corpse.NameKey));
                _actorRoot.AddChild(node);
                _corpses[corpse.Id] = node;
                if (animate)
                {
                    _fx.Dust(CellPosition(corpse.X, corpse.Y));
                    node.Scale = new Vector2(0.01f, 0.01f);
                    var pop = node.CreateTween();
                    pop.TweenProperty(node, "scale", Vector2.One, Anim.CorpsePop).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                }
            }
            else
            {
                node.ConfigureCorpse(corpse, loc.T(corpse.NameKey));
            }
            node.Position = CellPosition(corpse.X, corpse.Y) - FootOffset;
            node.UpdateHp(corpse.Hp, corpse.MaxHp);
        }
        foreach (var id in _corpses.Keys.ToList())
        {
            if (corpseIds.Contains(id)) continue;
            var node = _corpses[id];
            _corpses.Remove(id);
            if (animate) ShrinkThenFree(node, Anim.DeathAnim * 0.8);
            else node.QueueFree();
        }
    }

    private bool IsMoving(string actorId) => _moving.TryGetValue(actorId, out bool moving) && moving;

    // ------------------------------------------------------------------ animations

    public async Task MoveActorAsync(string actorId, int x, int y, double duration)
    {
        if (!_actors.TryGetValue(actorId, out var node)) return;
        Vector2 from = node.Position;
        Vector2 to = CellPosition(x, y) - FootOffset;
        if (from.DistanceTo(to) < 1f) return;

        _moving[actorId] = true;
        _fx.Dust(from + FootOffset);
        var tween = node.CreateTween();
        tween.TweenProperty(node, "position", to, duration).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        await ToSignal(tween, Tween.SignalName.Finished);
        if (GodotObject.IsInstanceValid(node)) node.Position = to;
        _moving[actorId] = false;
        _fx.Dust(to + FootOffset);
    }

    public async Task LungeActorAsync(string actorId, Vector2 targetWorld, double outDuration, double backDuration)
    {
        if (!_actors.TryGetValue(actorId, out var node)) return;
        Vector2 delta = targetWorld - (node.Position + FootOffset);
        delta.Y = 0f;
        Vector2 dir = delta.LengthSquared() > 0.0001f ? delta.Normalized() : Vector2.Zero;
        Vector2 rest = node.Position;
        Vector2 hit = rest + dir * 38f + new Vector2(0f, -5f);
        var tween = node.CreateTween();
        tween.TweenProperty(node, "position", hit, outDuration).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(node, "position", rest, backDuration).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        await ToSignal(tween, Tween.SignalName.Finished);
        if (GodotObject.IsInstanceValid(node)) node.Position = rest;
    }

    public async Task FlashActorAsync(string actorId, Color color, double duration)
    {
        if (!_actors.TryGetValue(actorId, out var node)) return;
        _fx.Splat(node.Position + FootOffset + new Vector2(0f, -52f), color == Nachtrit.ParchmentLight ? Nachtrit.Parchment : Nachtrit.SealRed, 12);
        await FlashNodeAsync(node, color, duration);
    }

    public async Task FlashCorpseAsync(int corpseId, Color color, double duration)
    {
        if (!_corpses.TryGetValue(corpseId, out var node)) return;
        _fx.Splat(node.Position + FootOffset + new Vector2(0f, -24f), Nachtrit.Ink, 10);
        await FlashNodeAsync(node, color, duration);
    }

    private static async Task FlashNodeAsync(RoomActor node, Color color, double duration)
    {
        if (!GodotObject.IsInstanceValid(node)) return;
        node.FlashColor = color;
        double inTime = System.Math.Min(0.06, duration * 0.3);
        double outTime = System.Math.Max(0.02, duration - inTime);
        var tween = node.CreateTween();
        tween.TweenProperty(node, "FlashAmount", 1f, inTime);
        tween.Parallel().TweenProperty(node, "scale", new Vector2(1.12f, 1.12f), inTime);
        tween.TweenProperty(node, "FlashAmount", 0f, outTime);
        tween.Parallel().TweenProperty(node, "scale", Vector2.One, outTime);
        await node.ToSignal(tween, Tween.SignalName.Finished);
        if (GodotObject.IsInstanceValid(node))
        {
            node.FlashAmount = 0f;
            node.Scale = Vector2.One;
        }
    }

    private void ShrinkThenFree(RoomActor node, double duration)
    {
        node.PivotOffset = new Vector2(RoomActor.AnchorX, RoomActor.AnchorY);
        var tween = node.CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(node, "scale", new Vector2(0.01f, 0.01f), duration).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
        tween.TweenProperty(node, "rotation", 0.6f, duration);
        tween.TweenProperty(node, "modulate", new Color(1f, 1f, 1f, 0f), duration);
        tween.Finished += () =>
        {
            if (GodotObject.IsInstanceValid(node)) node.QueueFree();
        };
    }

    // ------------------------------------------------------------------ ambient loop and drawing

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        foreach (var buck in _bucks)
        {
            buck.X += (buck.FacingRight ? 1f : -1f) * buck.Speed * dt;
            if (buck.X < -110f) buck.X = 1390f;
            if (buck.X > 1390f) buck.X = -110f;
        }
        _ambientTimer += dt;
        if (_ambientTimer >= 0.05f)
        {
            _ambientTimer = 0f;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawSky();
        DrawMoonAndBucks();
        DrawHorizon();
        DrawBoard();
        DrawForeground();
    }

    private void DrawSky()
    {
        // Layered night bands, darker at the top and warmer near the heath.
        var full = new Rect2(0f, 0f, 1280f, 412f);
        DrawRect(full, Nachtrit.Midnight);
        DrawRect(new Rect2(0f, 70f, 1280f, 250f), new Color("#0c1528"));
        DrawRect(new Rect2(0f, 150f, 1280f, 180f), Nachtrit.MidnightLow);
        DrawRect(new Rect2(0f, 230f, 1280f, 110f), new Color("#14213a"));
        DrawRect(new Rect2(0f, 286f, 1280f, 60f), new Color("#1b2c4a"));

        // Drifting woodcut cloud bands.
        for (int i = 0; i < 5; i++)
        {
            float y = 38f + i * 34f + Nachtrit.Jitter(i * 11, 8f);
            DrawCloudBand(y, 240f + i * 68f + Mathf.Sin(_time * (0.05f + i * 0.01f) + i) * 26f, 150f + (i % 2) * 90f, -i);
        }

        // Stars with a slow twinkle.
        foreach (var (sx, sy, size, phase, kind) in _stars)
        {
            float tw = 0.5f + 0.5f * Mathf.Sin(_time * 1.1f + phase);
            float alpha = 0.3f + 0.5f * tw;
            if (kind == 1) Nachtrit.DrawStar(this, new Vector2(sx, sy), size + 1.2f, Nachtrit.WithAlpha(Nachtrit.Starlight, alpha));
            else DrawCircle(new Vector2(sx, sy), size, Nachtrit.WithAlpha(Nachtrit.Starlight, alpha));
        }
    }

    private void DrawCloudBand(float y, float x, float width, int seed)
    {
        var pts = new List<Vector2>();
        pts.Add(new Vector2(x, y + 10f));
        for (int i = 0; i <= 6; i++)
        {
            float px = x + width * i / 6f;
            float py = y - 4f + (i % 2 == 0 ? -6f : 4f) + Nachtrit.Jitter(seed * 31 + i, 4f);
            pts.Add(new Vector2(px, py));
        }
        pts.Add(new Vector2(x + width, y + 12f));
        pts.Add(new Vector2(x + width * 0.7f, y + 15f));
        pts.Add(new Vector2(x + width * 0.3f, y + 13f));
        DrawColoredPolygon(pts.ToArray(), new Color(0.17f, 0.25f, 0.4f, 0.55f));
        for (int i = 0; i < 3; i++)
            DrawLine(new Vector2(x + 26f + i * 30f, y + 4f + i * 3f), new Vector2(x + width * 0.6f + i * 20f, y + 5f + i * 3f), new Color(0.06f, 0.1f, 0.18f, 0.5f), 1.4f, true);
    }

    private void DrawMoonAndBucks()
    {
        Vector2 moon = new(1098f, 86f);
        float r = 56f;
        float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 0.7f);
        DrawCircle(moon, r + 34f + pulse * 4f, Nachtrit.WithAlpha(Nachtrit.MoonHalo, 0.08f));
        DrawCircle(moon, r + 16f, Nachtrit.WithAlpha(Nachtrit.MoonHalo, 0.16f));
        DrawCircle(moon, r, Nachtrit.Moon);
        // Craters and engraving marks.
        DrawCircle(moon + new Vector2(-20f, -14f), 11f, Nachtrit.WithAlpha(Nachtrit.ParchmentShade, 0.55f));
        DrawCircle(moon + new Vector2(16f, 10f), 15f, Nachtrit.WithAlpha(Nachtrit.ParchmentShade, 0.45f));
        DrawCircle(moon + new Vector2(-6f, 26f), 7f, Nachtrit.WithAlpha(Nachtrit.ParchmentShade, 0.5f));
        DrawCircle(moon + new Vector2(26f, -22f), 5f, Nachtrit.WithAlpha(Nachtrit.ParchmentShade, 0.45f));
        Nachtrit.HatchCircle(this, moon, r - 4f, Nachtrit.WithAlpha(Nachtrit.InkSoft, 0.16f), 7f, 1.2f);
        DrawArc(moon, r, 0f, Mathf.Tau, 48, Nachtrit.WithAlpha(Nachtrit.Ink, 0.55f), 2f, true);

        // Thin cloud veil across the moon.
        var veil = new[]
        {
            moon + new Vector2(-96f, 22f), moon + new Vector2(-40f, 12f), moon + new Vector2(10f, 18f),
            moon + new Vector2(70f, 10f), moon + new Vector2(106f, 20f), moon + new Vector2(60f, 30f),
            moon + new Vector2(-30f, 30f)
        };
        DrawColoredPolygon(veil, Nachtrit.WithAlpha(Nachtrit.MidnightLow, 0.88f));

        // The night ride: flying bucks crossing the sky, some with riders.
        foreach (var buck in _bucks)
        {
            Vector2 pos = new(buck.X, buck.Y + Mathf.Sin(_time * 1.4f + buck.Seed) * 5f);
            Color silhouette = Nachtrit.WithAlpha(Nachtrit.Bone, 0.78f);
            Nachtrit.DrawFlyingBuck(this, pos, buck.Scale, silhouette, buck.FacingRight);
            if (buck.CarriesRider) DrawRider(pos, buck.Scale, buck.FacingRight, silhouette);
        }
    }

    private void DrawRider(Vector2 pos, float scale, bool facingRight, Color color)
    {
        float d = facingRight ? 1f : -1f;
        Vector2 P(float x, float y) => pos + new Vector2(x * d * scale, y * scale);
        DrawColoredPolygon(new[] { P(0, -7), P(6, -8), P(3, -24), P(-8, -20), P(-5, -8) }, color);
        DrawCircle(P(2, -27), 3.6f * scale, color);
        DrawColoredPolygon(new[] { P(-6, -29), P(10, -30), P(4, -36) }, color);
    }

    private void DrawHorizon()
    {
        // Distant hills and the heath.
        var farHill = new List<Vector2> { new(0f, 330f) };
        for (int i = 0; i <= 12; i++)
        {
            float x = i * 1280f / 12f;
            float y = 300f - Mathf.Sin(i * 0.9f) * 16f - Mathf.Sin(i * 0.31f + 1f) * 12f;
            farHill.Add(new Vector2(x, y));
        }
        farHill.Add(new Vector2(1280f, 334f));
        farHill.Add(new Vector2(0f, 334f));
        DrawColoredPolygon(farHill.ToArray(), new Color("#0d1729"));

        var nearHill = new List<Vector2> { new(0f, 340f) };
        for (int i = 0; i <= 10; i++)
        {
            float x = i * 1280f / 10f;
            float y = 322f - Mathf.Sin(i * 0.7f + 2f) * 10f;
            nearHill.Add(new Vector2(x, y));
        }
        nearHill.Add(new Vector2(1280f, 344f));
        nearHill.Add(new Vector2(0f, 344f));
        DrawColoredPolygon(nearHill.ToArray(), new Color("#0a1220"));
        for (int i = 0; i < 26; i++)
        {
            float x = i * 52f + 14f;
            float y = 318f - Mathf.Sin(i * 0.7f + 2f) * 10f;
            DrawLine(new Vector2(x, y), new Vector2(x + Nachtrit.Jitter(i, 4f), y - 9f - Nachtrit.Hash(i) * 6f), Nachtrit.WithAlpha(Nachtrit.ParchmentDark, 0.45f), 1.4f, true);
        }

        // Gallows on the left heath.
        Nachtrit.DrawGallows(this, new Vector2(70f, 326f), 0.92f, Nachtrit.Ink);
        Nachtrit.DrawCrow(this, new Vector2(132f, 242f + Mathf.Sin(_time * 0.8f) * 4f), 8f, Nachtrit.Ink);
        Nachtrit.DrawCrow(this, new Vector2(158f, 264f + Mathf.Cos(_time * 0.9f) * 4f), 6f, Nachtrit.Ink);

        // Distant church spire on the right, with a warm window.
        float glow = 0.65f + 0.35f * Mathf.Sin(_time * 1.7f);
        DrawCircle(new Vector2(1212f, 300f), 28f, Nachtrit.WithAlpha(Nachtrit.SealRedBright, 0.10f * glow));
        Nachtrit.DrawChurchSpire(this, new Vector2(1212f, 332f), 1.08f, new Color("#070c16"), Nachtrit.WithAlpha(Nachtrit.SealRedBright, 0.7f + 0.3f * glow));
        // A small moonlit path toward the church.
        DrawPolyline(new[]
        {
            new Vector2(900f, 356f), new Vector2(1010f, 348f), new Vector2(1120f, 350f), new Vector2(1212f, 342f)
        }, Nachtrit.WithAlpha(Nachtrit.ParchmentDark, 0.3f), 2.2f, true);

        // A dead tree on the heath.
        DrawDeadTree(new Vector2(1002f, 338f), 0.8f);
    }

    private void DrawDeadTree(Vector2 basePos, float scale)
    {
        if (scale <= 0f) return;
        Color ink = Nachtrit.Ink;
        DrawLine(basePos, basePos + new Vector2(-3f, -46f) * scale, ink, 4f * scale, true);
        DrawPolyline(new[] { basePos + new Vector2(-2f, -30f) * scale, basePos + new Vector2(-18f, -48f) * scale, basePos + new Vector2(-22f, -62f) * scale }, ink, 2.4f * scale, true);
        DrawPolyline(new[] { basePos + new Vector2(-2f, -36f) * scale, basePos + new Vector2(14f, -52f) * scale, basePos + new Vector2(18f, -68f) * scale }, ink, 2.4f * scale, true);
        DrawLine(basePos + new Vector2(-10f, -42f) * scale, basePos + new Vector2(-16f, -52f) * scale, ink, 1.8f * scale, true);
    }

    private void DrawBoard()
    {
        // Dark heath slab behind the tiles, slightly larger than the grid.
        Vector2 tl = CellPosition(0, 0) + new Vector2(-72f, -26f);
        Vector2 tr = CellPosition(_gridWidth - 1, 0) + new Vector2(74f, -26f);
        Vector2 br = CellPosition(_gridWidth - 1, _gridHeight - 1) + new Vector2(74f, 26f);
        Vector2 bl = CellPosition(0, _gridHeight - 1) + new Vector2(-72f, 26f);
        DrawColoredPolygon(new[] { tl + new Vector2(6f, 8f), tr + new Vector2(6f, 8f), br + new Vector2(6f, 8f), bl + new Vector2(6f, 8f) }, new Color(0f, 0f, 0f, 0.45f));
        DrawColoredPolygon(new[] { tl, tr, br, bl }, new Color("#0a1220"));
        Nachtrit.HatchRect(this, new Rect2(tl.X + 8f, tl.Y + 8f, tr.X - tl.X - 16f, 42f), Nachtrit.WithAlpha(Nachtrit.ParchmentDark, 0.16f), 7f, 1f, 4);

        for (int y = 0; y < _gridHeight; y++)
        {
            for (int x = 0; x < _gridWidth; x++)
            {
                Vector2 c = CellPosition(x, y);
                var quad = new[]
                {
                    c + new Vector2(-60f, -19.5f), c + new Vector2(58f, -19.5f),
                    c + new Vector2(62f, 19.5f), c + new Vector2(-62f, 19.5f)
                };
                bool light = (x + y) % 2 == 0;
                Color fill = light ? new Color("#1a2a44") : new Color("#141f36");
                DrawColoredPolygon(quad, fill);
                // Hatching gives each tile an engraved texture.
                if (light)
                    Nachtrit.HatchRect(this, new Rect2(c.X - 58f, c.Y - 17f, 116f, 34f), Nachtrit.WithAlpha(Nachtrit.MidnightHigh, 0.55f), 7f, 1.1f, x * 7 + y * 13);
                else
                    Nachtrit.HatchRectVertical(this, new Rect2(c.X - 58f, c.Y - 17f, 116f, 34f), Nachtrit.WithAlpha(Nachtrit.Midnight, 0.55f), 9f, 1.1f);
                DrawPolyline(Nachtrit.Closed(quad), Nachtrit.WithAlpha(Nachtrit.ParchmentDark, 0.42f), 1.4f, true);
                // Corner ticks.
                Vector2 tick = c + new Vector2(-52f, -14f);
                DrawLine(tick, tick + new Vector2(6f, 0f), Nachtrit.WithAlpha(Nachtrit.Parchment, 0.4f), 1.2f, true);
                DrawLine(tick, tick + new Vector2(0f, 4f), Nachtrit.WithAlpha(Nachtrit.Parchment, 0.4f), 1.2f, true);
                if (light)
                    Nachtrit.DrawStar(this, c + new Vector2(42f, 6f), 2.4f, Nachtrit.WithAlpha(Nachtrit.Parchment, 0.32f));
            }
        }

        // Inked board frame with hand-cut corners.
        Color frame = Nachtrit.WithAlpha(Nachtrit.ParchmentDark, 0.8f);
        DrawPolyline(new[] { tl, tr, br, bl, tl }, frame, 2.6f, true);
        DrawPolyline(new[] { tl + new Vector2(0f, 5f), bl + new Vector2(0f, -5f) }, Nachtrit.WithAlpha(Nachtrit.SealRed, 0.7f), 1.6f, true);
        Nachtrit.DrawStar(this, tl + new Vector2(-4f, -4f), 5f, Nachtrit.SealRed);
        Nachtrit.DrawStar(this, tr + new Vector2(4f, -4f), 5f, Nachtrit.SealRed);
        Nachtrit.DrawStar(this, bl + new Vector2(-4f, 4f), 5f, Nachtrit.SealRed);
        Nachtrit.DrawStar(this, br + new Vector2(4f, 4f), 5f, Nachtrit.SealRed);
    }

    private void DrawForeground()
    {
        // Heath floor below the board.
        DrawRect(new Rect2(0f, 348f, 1280f, 64f), new Color("#070c17"));
        DrawLine(new Vector2(0f, 348f), new Vector2(1280f, 348f), Nachtrit.WithAlpha(Nachtrit.ParchmentDark, 0.28f), 1.6f, true);
        Nachtrit.HatchRect(this, new Rect2(0f, 352f, 1280f, 48f), Nachtrit.WithAlpha(Nachtrit.MidnightHigh, 0.45f), 8f, 1f, 9);
        for (int i = 0; i < 30; i++)
        {
            float x = i * 44f + Nachtrit.Jitter(i * 5, 12f);
            float h = 7f + Nachtrit.Hash(i * 3) * 10f;
            DrawLine(new Vector2(x, 392f), new Vector2(x + Nachtrit.Jitter(i, 4f), 392f - h), Nachtrit.WithAlpha(Nachtrit.ParchmentDark, 0.35f), 1.4f, true);
        }

        // Floating ash embers over the heath.
        for (int i = 0; i < 22; i++)
        {
            float phase = _time * (0.25f + Nachtrit.Hash(i * 7) * 0.4f) + Nachtrit.Hash(i * 13) * 10f;
            float x = (Nachtrit.Hash(i * 17) * 1280f + Mathf.Sin(phase * 0.8f) * 24f + 1280f) % 1280f;
            float y = 360f - ((phase * 26f) % 260f);
            float alpha = 0.18f + 0.2f * Mathf.Sin(phase * 3f);
            Color ember = i % 3 == 0 ? Nachtrit.SealRedBright : Nachtrit.Parchment;
            DrawCircle(new Vector2(x, y), 1.4f + Nachtrit.Hash(i) * 1.4f, Nachtrit.WithAlpha(ember, Mathf.Max(0f, alpha)));
        }
    }
}
