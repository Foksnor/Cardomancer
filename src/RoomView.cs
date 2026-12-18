using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// The board as an inked survey map on cloth: a trapezoid 6x6 grid, a dashed route to the church,
/// wax-seal actor tokens with pinned name slips and tally-bar health, lunge/flash/death feedback and ink splats.
/// </summary>
public partial class RoomView : Control
{
    private sealed class ActorNode
    {
        public string Id = "";
        public string NameKey = "";
        public string Name = "";
        public bool IsPlayer;
        public bool IsCorpse;
        public bool IsCarrion;
        public Vector2 Pos;
        public Vector2 VisualOffset;
        public float Scale = 1f;
        public float Alpha = 1f;
        public int Hp;
        public int MaxHp;
        public float Flash;
        public Color FlashColor = Colors.White;
        public bool IsMoving;
    }

    private sealed class Splat
    {
        public Vector2 Pos;
        public Color Color;
        public float Size;
        public float Age;
        public float Duration;
        public int Seed;
    }

    private static readonly Vector2 BoardTL = new(438f, 82f);
    private static readonly Vector2 BoardTR = new(876f, 82f);
    private static readonly Vector2 BoardBR = new(1018f, 398f);
    private static readonly Vector2 BoardBL = new(304f, 398f);

    private int _gridWidth = 6;
    private int _gridHeight = 6;
    private readonly Dictionary<string, ActorNode> _actors = new();
    private readonly Dictionary<int, ActorNode> _corpses = new();
    private readonly List<ActorNode> _fading = new();
    private readonly List<Splat> _splats = new();

    public RoomView()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    private Vector2 BoardPoint(float u, float v)
    {
        Vector2 top = BoardTL.Lerp(BoardTR, u);
        Vector2 bottom = BoardBL.Lerp(BoardBR, u);
        return top.Lerp(bottom, v);
    }

    private Vector2 CellPoint(int x, int y)
    {
        return BoardPoint((x + 0.5f) / _gridWidth, (y + 0.5f) / _gridHeight);
    }

    /// <summary>World position of a grid cell. X and Y are screen pixels on the map; Z is unused.</summary>
    public Vector3 CellPosition(int x, int y)
    {
        Vector2 p = CellPoint(x, y);
        return new Vector3(p.X, p.Y, 0f);
    }

    // ---------------------------------------------------------------- state sync

    /// <summary>Updates the map view from a state. animate=true plays death fades, ink splats and corpse pop-ins.</summary>
    public void Sync(GameState state, GameData data, Loc loc, bool animate = false)
    {
        _gridWidth = state.GridWidth;
        _gridHeight = state.GridHeight;

        var aliveIds = new HashSet<string>();
        foreach (var actor in state.Actors)
        {
            if (!actor.Alive) continue;
            aliveIds.Add(actor.Id);
            if (!_actors.TryGetValue(actor.Id, out var node))
            {
                node = new ActorNode { Id = actor.Id, Pos = CellPoint(actor.X, actor.Y) };
                _actors[actor.Id] = node;
            }
            node.NameKey = actor.NameKey;
            node.Name = loc.T(actor.NameKey);
            node.IsPlayer = actor.Kind == ActorKinds.Player;
            node.IsCorpse = false;
            node.IsCarrion = actor.NameKey.Contains("carrion", System.StringComparison.OrdinalIgnoreCase);
            node.Hp = actor.Hp;
            node.MaxHp = actor.MaxHp;
            node.Alpha = 1f;
            node.Scale = 1f;
            if (!node.IsMoving) node.Pos = CellPoint(actor.X, actor.Y);
        }
        foreach (var id in _actors.Keys.ToList())
        {
            if (aliveIds.Contains(id)) continue;
            var node = _actors[id];
            _actors.Remove(id);
            if (!animate) continue;
            AddSplat(node.Pos, node.IsPlayer ? RegisterTheme.StampBlue : new Color("#7a1e18"), node.IsPlayer ? 20f : 24f, 0.95f);
            AddFading(node);
        }

        // Corpses: faded grey-brown ghost seals with 1 HP.
        var corpseIds = new HashSet<int>();
        foreach (var corpse in state.Corpses)
        {
            if (corpse.Hp <= 0) continue;
            corpseIds.Add(corpse.Id);
            bool fresh = !_corpses.TryGetValue(corpse.Id, out var node);
            if (node == null)
            {
                node = new ActorNode
                {
                    Id = "corpse_" + corpse.Id,
                    Pos = CellPoint(corpse.X, corpse.Y),
                    IsCorpse = true,
                    Scale = animate ? 0.05f : 1f
                };
                _corpses[corpse.Id] = node;
                if (animate)
                {
                    var popNode = node;
                    var pop = CreateTween();
                    pop.TweenMethod(Callable.From<float>(v => { popNode.Scale = v; QueueRedraw(); }), 0.05f, 1f, Anim.CorpsePop)
                        .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
                }
            }
            node.NameKey = corpse.NameKey;
            node.Name = loc.T(corpse.NameKey);
            node.IsPlayer = false;
            node.IsCorpse = true;
            node.Hp = corpse.Hp;
            node.MaxHp = corpse.MaxHp;
            node.Pos = CellPoint(corpse.X, corpse.Y);
            node.Alpha = 1f;
            if (!fresh && !animate) node.Scale = 1f;
        }
        foreach (var id in _corpses.Keys.ToList())
        {
            if (corpseIds.Contains(id)) continue;
            var node = _corpses[id];
            _corpses.Remove(id);
            if (!animate) continue;
            AddSplat(node.Pos, new Color("#4c4238"), 15f, 0.8f);
            AddFading(node);
        }

        QueueRedraw();
    }

    private static ActorNode CopyNode(ActorNode a)
    {
        return new ActorNode
        {
            Id = a.Id,
            NameKey = a.NameKey,
            Name = a.Name,
            IsPlayer = a.IsPlayer,
            IsCorpse = a.IsCorpse,
            IsCarrion = a.IsCarrion,
            Pos = a.Pos,
            VisualOffset = Vector2.Zero,
            Scale = a.Scale,
            Alpha = 1f,
            Hp = a.Hp,
            MaxHp = a.MaxHp
        };
    }

    private void AddFading(ActorNode node)
    {
        var ghost = CopyNode(node);
        ghost.VisualOffset = Vector2.Zero;
        ghost.Flash = 0f;
        _fading.Add(ghost);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v =>
        {
            ghost.Scale = v;
            ghost.Alpha = Mathf.Clamp(v * 1.2f, 0f, 1f);
            QueueRedraw();
        }), 1f, 0f, Anim.DeathAnim).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() =>
        {
            _fading.Remove(ghost);
            QueueRedraw();
        }));
        QueueRedraw();
    }

    private void AddSplat(Vector2 pos, Color color, float size, float duration)
    {
        _splats.Add(new Splat
        {
            Pos = pos,
            Color = color,
            Size = size,
            Age = 0f,
            Duration = duration,
            Seed = (int)(pos.X * 13f + pos.Y * 7f) + _splats.Count * 19
        });
    }

    // ---------------------------------------------------------------- animations

    /// <summary>Slides a token to a new cell over the given time.</summary>
    public async Task MoveActorAsync(string actorId, int x, int y, double duration)
    {
        if (!_actors.TryGetValue(actorId, out var node)) return;
        Vector2 to = CellPoint(x, y);
        Vector2 from = node.Pos;
        if (from.DistanceTo(to) < 0.5f) return;

        node.IsMoving = true;
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<Vector2>(v => { node.Pos = v; QueueRedraw(); }), from, to, duration)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        await ToSignal(tween, Tween.SignalName.Finished);
        node.Pos = to;
        node.IsMoving = false;
        QueueRedraw();
    }

    /// <summary>Small lunge toward the target on the map, then back to the cell.</summary>
    public async Task LungeActorAsync(string actorId, Vector3 targetWorld, double outDuration, double backDuration)
    {
        if (!_actors.TryGetValue(actorId, out var node)) return;
        Vector2 delta = new Vector2(targetWorld.X, targetWorld.Y) - node.Pos;
        Vector2 dir = delta.LengthSquared() > 0.01f ? delta.Normalized() : Vector2.Zero;
        Vector2 rest = Vector2.Zero;
        Vector2 hit = dir * Anim.LungeDistance * 58f + Vector2.Up * 6f;
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<Vector2>(v => { node.VisualOffset = v; QueueRedraw(); }), rest, hit, outDuration)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenMethod(Callable.From<Vector2>(v => { node.VisualOffset = v; QueueRedraw(); }), hit, rest, backDuration)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        await ToSignal(tween, Tween.SignalName.Finished);
        node.VisualOffset = rest;
        QueueRedraw();
    }

    public async Task FlashActorAsync(string actorId, Color color, double duration)
    {
        if (!_actors.TryGetValue(actorId, out var node)) return;
        await FlashNodeAsync(node, color, duration, isHit: color.R > color.G * 1.35f);
    }

    public async Task FlashCorpseAsync(int corpseId, Color color, double duration)
    {
        if (!_corpses.TryGetValue(corpseId, out var node)) return;
        await FlashNodeAsync(node, color, duration, isHit: true);
    }

    private async Task FlashNodeAsync(ActorNode node, Color color, double duration, bool isHit)
    {
        node.FlashColor = color;
        node.Flash = 0f;
        if (isHit)
            AddSplat(node.Pos + new Vector2((RegisterTheme.Hash01(node.GetHashCode()) - 0.5f) * 16f, -4f), new Color("#7a1e18"), 11f, 0.55f);
        QueueRedraw();
        double inTime = System.Math.Min(0.06, duration * 0.3);
        double outTime = System.Math.Max(0.02, duration - inTime);
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => { node.Flash = v; QueueRedraw(); }), 0f, 1f, inTime);
        tween.TweenMethod(Callable.From<float>(v => { node.Flash = v; QueueRedraw(); }), 1f, 0f, outTime);
        await ToSignal(tween, Tween.SignalName.Finished);
        node.Flash = 0f;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_splats.Count == 0) return;
        float dt = (float)delta;
        for (int i = _splats.Count - 1; i >= 0; i--)
        {
            _splats[i].Age += dt;
            if (_splats[i].Age >= _splats[i].Duration) _splats.RemoveAt(i);
        }
        QueueRedraw();
    }

    // ---------------------------------------------------------------- drawing

    public override void _Draw()
    {
        DrawCloth();
        DrawLeftOrnaments();
        DrawRightOrnaments();
        DrawBoardCells();
        DrawRoute();
        DrawBoardLinesAndLabels();
        DrawChurch();
        foreach (var node in _corpses.Values) DrawToken(node, avoidOverlap: true);
        foreach (var node in _actors.Values) DrawToken(node, avoidOverlap: true);
        foreach (var ghost in _fading) DrawToken(ghost, avoidOverlap: false);
        foreach (var splat in _splats) DrawSplat(splat);
    }

    private void DrawCloth()
    {
        float w = Size.X;
        float h = Size.Y;
        DrawRect(new Rect2(0, 0, w, h), RegisterTheme.Cloth);

        // Dyed plaid bands.
        for (float x = 18f; x < w; x += 74f)
            DrawRect(new Rect2(x, 0, 20f, h), new Color(RegisterTheme.InkSoft, 0.030f));
        for (float y = 12f; y < h; y += 68f)
            DrawRect(new Rect2(0, y, w, 16f), new Color(RegisterTheme.InkSoft, 0.026f));

        // Woven threads.
        Color weaveV = new(RegisterTheme.InkSoft, 0.055f);
        Color weaveH = new(RegisterTheme.InkSoft, 0.045f);
        for (float x = 0f; x < w; x += 6f) DrawLine(new Vector2(x, 0), new Vector2(x, h), weaveV, 1f);
        for (float y = 0f; y < h; y += 6f) DrawLine(new Vector2(0, y), new Vector2(w, y), weaveH, 1f);

        // Soft fold shadows and highlights.
        foreach (float foldX in new[] { 414f, 842f })
        {
            DrawRect(new Rect2(foldX, 0, 7f, h), new Color(RegisterTheme.InkSoft, 0.055f));
            DrawRect(new Rect2(foldX + 7f, 0, 4f, h), new Color(1f, 0.96f, 0.86f, 0.08f));
        }
        DrawRect(new Rect2(0, 202f, w, 5f), new Color(RegisterTheme.InkSoft, 0.045f));
        DrawRect(new Rect2(0, 207f, w, 3f), new Color(1f, 0.96f, 0.86f, 0.07f));

        // Aged edges and foxing.
        DrawRect(new Rect2(0, 0, w, h), new Color(RegisterTheme.OchreDark, 0.14f), false, 12f);
        DrawRect(new Rect2(0, 0, 26f, h), new Color(RegisterTheme.InkSoft, 0.08f));
        DrawRect(new Rect2(w - 26f, 0, 26f, h), new Color(RegisterTheme.InkSoft, 0.08f));
        DrawRect(new Rect2(0, 0, w, 18f), new Color(RegisterTheme.InkSoft, 0.07f));
        DrawRect(new Rect2(0, h - 20f, w, 20f), new Color(RegisterTheme.InkSoft, 0.09f));
        RegisterTheme.DrawPaperSpecks(this, new Rect2(14, 14, w - 28, h - 28), 611, 260, new Color(RegisterTheme.InkSoft, 0.22f), 2.0f);

        // Coffee rings and old stains on the cloth.
        DrawStainRing(new Vector2(206, 304), 55f, 1);
        DrawStainRing(new Vector2(1104, 356), 32f, 2);
        DrawStainRing(new Vector2(260, 56), 24f, 3);

        // Double-ruled map border.
        DrawRect(new Rect2(9, 9, w - 18, h - 18), new Color(RegisterTheme.Ink, 0.62f), false, 2f);
        DrawRect(new Rect2(14, 14, w - 28, h - 28), new Color(RegisterTheme.Ink, 0.30f), false, 1f);
        foreach (var corner in new[] { new Vector2(9, 9), new Vector2(w - 9, 9), new Vector2(9, h - 9), new Vector2(w - 9, h - 9) })
            RegisterTheme.DrawDiamond(this, corner, 4.5f, new Color(RegisterTheme.Ink, 0.7f));
    }

    private void DrawStainRing(Vector2 c, float radius, int seed)
    {
        float start = RegisterTheme.Hash01(seed * 17) * 1.5f;
        DrawArc(c, radius, start, start + 5.4f, 40, new Color(RegisterTheme.InkSoft, 0.12f), 4.2f, true);
        DrawArc(c, radius - 4f, start + 0.5f, start + 5.0f, 40, new Color(RegisterTheme.InkSoft, 0.07f), 2f, true);
        DrawCircle(c + new Vector2(radius * 0.7f, radius * 0.55f), 3.2f, new Color(RegisterTheme.InkSoft, 0.10f));
    }

    private void DrawLeftOrnaments()
    {
        // Compass rose.
        Vector2 c = new(84, 128);
        DrawCircle(c, 43f, new Color(RegisterTheme.ParchmentLight, 0.30f));
        DrawArc(c, 43f, 0, Mathf.Tau, 48, new Color(RegisterTheme.Ink, 0.60f), 1.8f, true);
        DrawArc(c, 45.5f, 0, Mathf.Tau, 48, new Color(RegisterTheme.Ink, 0.35f), 1f, true);
        DrawArc(c, 34f, 0, Mathf.Tau, 40, new Color(RegisterTheme.Ink, 0.32f), 1f, true);
        for (int k = 0; k < 16; k++)
        {
            float a = k * Mathf.Tau / 16f - Mathf.Pi / 2f;
            Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
            DrawLine(c + dir * 38f, c + dir * 43f, new Color(RegisterTheme.Ink, 0.50f), 1.2f, true);
        }
        for (int k = 7; k >= 0; k--)
        {
            float a = k * Mathf.Tau / 8f - Mathf.Pi / 2f;
            Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
            bool cardinal = k % 2 == 0;
            float len = cardinal ? 34f : 22f;
            float half = cardinal ? 6.5f : 4.5f;
            Vector2 side = new(-dir.Y, dir.X);
            Vector2[] pts = { c + dir * len, c + side * half, c - dir * (cardinal ? 8f : 5f), c - side * half };
            Color fill = k == 0 ? new Color(RegisterTheme.WaxRed, 0.88f) : cardinal ? new Color(RegisterTheme.Ink, 0.78f) : new Color(RegisterTheme.OchreDark, 0.62f);
            DrawColoredPolygon(pts, fill);
            DrawPolyline(new[] { pts[0], pts[1], pts[2], pts[3], pts[0] }, new Color(RegisterTheme.Ink, 0.55f), 1f, true);
        }
        DrawCircle(c, 5f, RegisterTheme.WaxRed);
        DrawCircle(c, 2f, RegisterTheme.CreamText);

        // Hill lines on the lower left.
        DrawHillArc(new Vector2(150, 386), 118f, 0.16f, 0.54f);
        DrawHillArc(new Vector2(166, 392), 86f, 0.20f, 0.50f);

        DrawTree(new Vector2(40, 356), 18f);
        DrawTree(new Vector2(68, 378), 14f);
        DrawTree(new Vector2(116, 384), 12f);
        DrawTree(new Vector2(258, 372), 16f);
        DrawTree(new Vector2(284, 384), 11f);
        DrawTree(new Vector2(36, 86), 12f);
    }

    private void DrawHillArc(Vector2 center, float radius, float from, float to)
    {
        DrawArc(center, radius, Mathf.Pi + from, Mathf.Pi + to, 28, new Color(RegisterTheme.Ink, 0.34f), 1.6f, true);
        DrawArc(center + new Vector2(0, 5f), radius - 7f, Mathf.Pi + from + 0.05f, Mathf.Pi + to - 0.05f, 24, new Color(RegisterTheme.Ink, 0.18f), 1f, true);
    }

    private void DrawRightOrnaments()
    {
        DrawHillArc(new Vector2(1210, 392), 104f, 0.12f, 0.55f);
        DrawTree(new Vector2(1022, 66), 11f);
        DrawTree(new Vector2(1048, 88), 13f);
        DrawTree(new Vector2(1076, 64), 9f);
        DrawTree(new Vector2(1040, 362), 12f);
        DrawTree(new Vector2(1066, 384), 10f);
        DrawTree(new Vector2(1248, 336), 14f);
        DrawTree(new Vector2(1226, 388), 11f);
    }

    private void DrawTree(Vector2 basePos, float size)
    {
        Color ink = new(RegisterTheme.Ink, 0.58f);
        DrawLine(basePos, basePos + new Vector2(0, -size * 0.45f), ink, 1.8f, true);
        for (int layer = 0; layer < 3; layer++)
        {
            float half = size * (0.46f - layer * 0.10f);
            float yTip = basePos.Y - size * (0.55f + layer * 0.42f);
            float yBase = yTip + size * 0.62f;
            Vector2[] tri = { new(basePos.X, yTip), new(basePos.X + half, yBase), new(basePos.X - half, yBase) };
            DrawColoredPolygon(tri, new Color(RegisterTheme.Olive, 0.38f));
            DrawPolyline(new[] { tri[0], tri[1], tri[2], tri[0] }, ink, 1.4f, true);
        }
    }

    private void DrawBoardCells()
    {
        for (int x = 0; x < _gridWidth; x++)
        {
            for (int y = 0; y < _gridHeight; y++)
            {
                Vector2 a = BoardPoint((float)x / _gridWidth, (float)y / _gridHeight);
                Vector2 b = BoardPoint((float)(x + 1) / _gridWidth, (float)y / _gridHeight);
                Vector2 c = BoardPoint((float)(x + 1) / _gridWidth, (float)(y + 1) / _gridHeight);
                Vector2 d = BoardPoint((float)x / _gridWidth, (float)(y + 1) / _gridHeight);
                Color fill = (x + y) % 2 == 0
                    ? new Color(0.96f, 0.90f, 0.76f, 0.58f)
                    : new Color(0.87f, 0.79f, 0.62f, 0.42f);
                DrawColoredPolygon(new[] { a, b, c, d }, fill);

                // A few cells carry a light ink wash, like a surveyor's shading.
                if (RegisterTheme.Hash01(x * 37 + y * 71 + 5) > 0.68f)
                {
                    Vector2 center = (a + b + c + d) * 0.25f;
                    DrawCircle(center + new Vector2(4f, 3f), 17f, new Color(RegisterTheme.OchreDark, 0.065f));
                    DrawCircle(center - new Vector2(12f, 8f), 7f, new Color(RegisterTheme.OchreDark, 0.05f));
                }
            }
        }
    }

    private void DrawRoute()
    {
        if (_gridWidth <= 0 || _gridHeight <= 0) return;
        int row = Mathf.Clamp(2, 0, _gridHeight - 1);
        var way = new List<Vector2>();
        for (int x = 0; x < _gridWidth; x++) way.Add(CellPoint(x, row));
        way.Add(BoardPoint(1.10f, (row + 0.5f) / _gridHeight));
        way.Add(new Vector2(1060f, 208f));
        way.Add(new Vector2(1108f, 224f));
        way.Add(new Vector2(1150f, 240f));
        way.Add(new Vector2(1172f, 248f));

        var curve = new List<Vector2>();
        for (int i = 0; i < way.Count - 1; i++)
        {
            Vector2 p0 = way[System.Math.Max(0, i - 1)];
            Vector2 p1 = way[i];
            Vector2 p2 = way[i + 1];
            Vector2 p3 = way[System.Math.Min(way.Count - 1, i + 2)];
            int steps = Mathf.Max(4, Mathf.CeilToInt(p1.DistanceTo(p2) / 6f));
            for (int s = 0; s < steps; s++)
                curve.Add(CatmullRom(p0, p1, p2, p3, (float)s / steps));
        }
        curve.Add(way[^1]);
        RegisterTheme.DrawDashedPolyline(this, curve, new Color(RegisterTheme.WaxRed, 0.68f), 2.6f, 9f, 6f);
        DrawLine(new Vector2(1163f, 241f), new Vector2(1181f, 257f), RegisterTheme.WaxRed, 3f, true);
        DrawLine(new Vector2(1181f, 241f), new Vector2(1163f, 257f), RegisterTheme.WaxRed, 3f, true);
    }

    private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    private void DrawBoardLinesAndLabels()
    {
        Color ink = new(RegisterTheme.Ink, 0.82f);
        // Outer double frame.
        Vector2[] frame =
        {
            BoardTL + new Vector2(-7f, -5f), BoardTR + new Vector2(7f, -5f),
            BoardBR + new Vector2(8f, 4f), BoardBL + new Vector2(-8f, 4f)
        };
        DrawPolyline(RegisterTheme.Closed(frame), new Color(RegisterTheme.Ink, 0.42f), 1.3f, true);

        for (int x = 0; x <= _gridWidth; x++)
        {
            Vector2 a = BoardPoint((float)x / _gridWidth, 0f);
            Vector2 b = BoardPoint((float)x / _gridWidth, 1f);
            DrawLine(a, b, ink, x == 0 || x == _gridWidth ? 2.6f : 1.5f, true);
            if (x > 0 && x < _gridWidth)
                DrawLine(a + new Vector2(1.5f, 0), b + new Vector2(1.5f, 0), new Color(RegisterTheme.Ink, 0.18f), 1f);
        }
        for (int y = 0; y <= _gridHeight; y++)
        {
            Vector2 a = BoardPoint(0f, (float)y / _gridHeight);
            Vector2 b = BoardPoint(1f, (float)y / _gridHeight);
            DrawLine(a, b, ink, y == 0 || y == _gridHeight ? 2.6f : 1.5f, true);
            if (y > 0 && y < _gridHeight)
                DrawLine(a + new Vector2(0, 1.5f), b + new Vector2(0, 1.5f), new Color(RegisterTheme.Ink, 0.18f), 1f);
        }

        // Column letters and row numbers.
        for (int x = 0; x < _gridWidth; x++)
        {
            Vector2 top = BoardPoint((x + 0.5f) / _gridWidth, 0f);
            string label = ((char)('A' + x)).ToString();
            RegisterTheme.DrawCenteredText(this, RegisterTheme.TypewriterBoldFont, label, new Vector2(top.X, BoardTL.Y - 14f), 11, new Color(RegisterTheme.Ink, 0.66f));
        }
        for (int y = 0; y < _gridHeight; y++)
        {
            Vector2 left = BoardPoint(0f, (y + 0.5f) / _gridHeight);
            string label = (y + 1).ToString();
            float tw = RegisterTheme.TypewriterBoldFont.GetStringSize(label, HorizontalAlignment.Left, -1, 11).X;
            DrawString(RegisterTheme.TypewriterBoldFont, new Vector2(left.X - 17f - tw, left.Y + 4f), label, HorizontalAlignment.Left, -1, 11, new Color(RegisterTheme.Ink, 0.66f));
        }
    }

    private void DrawChurch()
    {
        // Mound.
        Vector2[] mound =
        {
            new(1088f, 238f), new(1112f, 225f), new(1150f, 219f), new(1198f, 221f), new(1236f, 229f), new(1258f, 240f),
            new(1258f, 252f), new(1088f, 252f)
        };
        DrawColoredPolygon(mound, new Color(RegisterTheme.ClothDark, 0.72f));
        DrawPolyline(new[] { mound[0], mound[1], mound[2], mound[3], mound[4], mound[5] }, new Color(RegisterTheme.Ink, 0.60f), 1.7f, true);

        Color ink = new(RegisterTheme.Ink, 0.90f);
        Color paper = new(RegisterTheme.ParchmentLight, 0.94f);

        // Nave.
        DrawRect(new Rect2(1136, 160, 70, 72), paper);
        DrawRect(new Rect2(1136, 160, 70, 72), ink, false, 2f);
        for (int i = 0; i < 5; i++)
            DrawLine(new Vector2(1198 + i * 2f, 164), new Vector2(1198 + i * 2f, 229), new Color(RegisterTheme.Ink, 0.20f), 1f);

        // Roof.
        Vector2[] roof = { new(1127f, 163f), new(1171f, 133f), new(1215f, 163f) };
        DrawColoredPolygon(roof, new Color(RegisterTheme.Ink, 0.90f));

        // Tower and steeple.
        DrawRect(new Rect2(1160, 112, 24, 52), paper);
        DrawRect(new Rect2(1160, 112, 24, 52), ink, false, 2f);
        Vector2[] steeple = { new(1155f, 114f), new(1172f, 76f), new(1189f, 114f) };
        DrawColoredPolygon(steeple, new Color(RegisterTheme.Ink, 0.94f));

        // Cross and red pennant.
        DrawLine(new Vector2(1172, 61), new Vector2(1172, 80), ink, 2.4f, true);
        DrawLine(new Vector2(1164, 68), new Vector2(1180, 68), ink, 2.2f, true);
        DrawColoredPolygon(new[] { new Vector2(1174f, 62f), new Vector2(1192f, 66f), new Vector2(1174f, 71f) }, RegisterTheme.WaxRed);

        // Door and lancet windows.
        DrawCircle(new Vector2(1172, 208), 7.5f, ink);
        DrawRect(new Rect2(1164.5f, 208, 15f, 24f), ink);
        DrawRect(new Rect2(1145, 172, 7, 17), ink);
        DrawCircle(new Vector2(1148.5f, 172), 3.5f, ink);
        DrawRect(new Rect2(1189, 172, 7, 17), ink);
        DrawCircle(new Vector2(1192.5f, 172), 3.5f, ink);
        DrawRect(new Rect2(1170, 124, 4, 14), ink);
        DrawArc(new Vector2(1172, 136), 12f, Mathf.Pi, Mathf.Tau, 12, new Color(RegisterTheme.Ink, 0.45f), 1.4f, true);
    }

    /// <summary>True when another seal sits right above this one, so the name slip moves under the health bar.</summary>
    private bool LabelBelow(ActorNode a)
    {
        foreach (var other in _actors.Values)
        {
            if (ReferenceEquals(other, a)) continue;
            float dx = Mathf.Abs(other.Pos.X - a.Pos.X);
            float dy = other.Pos.Y - a.Pos.Y;
            if (dx < 60f && dy < -8f && dy > -72f) return true;
        }
        return false;
    }

    private void DrawToken(ActorNode a, bool avoidOverlap)
    {
        if (a.Scale <= 0.001f || a.Alpha <= 0.001f) return;
        float s = a.Scale;
        float r = a.IsCorpse ? 16f : 23f;
        Vector2 p = a.Pos + a.VisualOffset;

        DrawCircle(p + new Vector2(2.6f, 3.6f) * s, r * s * 1.02f, new Color(0.07f, 0.05f, 0.03f, 0.30f * a.Alpha));

        Color baseColor;
        Color rim;
        if (a.IsCorpse)
        {
            baseColor = new Color("#8a7b64");
            rim = new Color("#5b4e3e");
        }
        else if (a.IsPlayer)
        {
            baseColor = RegisterTheme.StampBlue;
            rim = RegisterTheme.StampBlueDark;
        }
        else if (a.IsCarrion)
        {
            baseColor = new Color("#7d3b2c");
            rim = new Color("#532018");
        }
        else
        {
            baseColor = RegisterTheme.WaxRed;
            rim = RegisterTheme.WaxRedDark;
        }
        baseColor = new Color(baseColor, a.Alpha);
        rim = new Color(rim, a.Alpha);

        // Wax-seal token with an uneven pressed edge.
        int seed = RegisterTheme.SeedOf(a.Id);
        int n = 28;
        var pts = new Vector2[n];
        for (int k = 0; k < n; k++)
        {
            float ang = k * Mathf.Tau / n;
            float wob = 0.93f + 0.085f * RegisterTheme.Hash01(seed + k * 41);
            pts[k] = p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r * s * wob;
        }
        DrawColoredPolygon(pts, baseColor);
        DrawPolyline(RegisterTheme.Closed(pts), rim, 2.2f, true);
        DrawArc(p, r * s * 0.72f, 0, Mathf.Tau, 32, new Color(RegisterTheme.CreamText, 0.46f * a.Alpha), 1.2f, true);
        DrawArc(p, r * s * 0.85f, Mathf.Pi * 1.04f, Mathf.Pi * 1.56f, 12, new Color(RegisterTheme.CreamText, 0.30f * a.Alpha), 2f, true);

        string iconName = a.IsCorpse ? "corpse" : a.IsPlayer ? "player" : "enemy";
        float iconSize = (a.IsCorpse ? 18f : a.IsPlayer ? 29f : 27f) * s;
        Color iconColor = new Color(RegisterTheme.CreamText.Lerp(a.FlashColor, Mathf.Clamp(a.Flash, 0f, 1f) * 0.85f), a.Alpha);
        DrawTextureRect(IconLibrary.Get(iconName), new Rect2(p - new Vector2(iconSize, iconSize) * 0.5f, new Vector2(iconSize, iconSize)), false, iconColor);

        if (a.Flash > 0.001f)
            DrawCircle(p, r * s * 0.92f, new Color(a.FlashColor, a.Flash * 0.5f * a.Alpha));

        // Name slip pinned above the seal.
        if (!string.IsNullOrEmpty(a.Name))
        {
            int labelSize = a.IsCorpse ? 9 : 11;
            float labelHeight = a.IsCorpse ? 14f : 17f;
            bool below = avoidOverlap && LabelBelow(a);
            float labelY = below ? p.Y + r * s + 7f + labelHeight * 0.5f : p.Y - r * s - labelHeight * 0.5f - 5f;
            Vector2 labelCenter = new(p.X, labelY);
            Color plateFill = new Color(RegisterTheme.ParchmentLight, 0.94f * a.Alpha);
            Color plateBorder = new Color(RegisterTheme.Ink, 0.72f * a.Alpha);
            Color textColor = new Color(RegisterTheme.Ink, a.Alpha);
            RegisterTheme.DrawTag(this, a.Name, RegisterTheme.TypewriterBoldFont, labelSize, labelCenter, plateFill, plateBorder, textColor, padX: 6f, height: labelHeight);
        }

        // Tally-bar health.
        float bw = a.IsCorpse ? 38f : 54f;
        float bh = a.IsCorpse ? 6f : 7f;
        Vector2 barPos = new(Mathf.Round(p.X - bw * 0.5f), Mathf.Round(p.Y + r * s - (a.IsCorpse ? 3f : 5f)));
        DrawRect(new Rect2(barPos - new Vector2(1f, 1f), new Vector2(bw + 2f, bh + 2f)), new Color(RegisterTheme.Ink, 0.88f * a.Alpha));
        DrawRect(new Rect2(barPos, new Vector2(bw, bh)), new Color(RegisterTheme.ParchmentLight, 0.94f * a.Alpha));
        float ratio = a.MaxHp <= 0 ? 0f : Mathf.Clamp((float)a.Hp / a.MaxHp, 0f, 1f);
        Color fill = a.IsCorpse ? new Color("#7a6c57") : a.IsPlayer ? new Color("#587653") : new Color("#9c382b");
        if (ratio > 0.001f)
            DrawRect(new Rect2(barPos + new Vector2(1.2f, 1.2f), new Vector2((bw - 2.4f) * ratio, bh - 2.4f)), new Color(fill, a.Alpha));
        for (int k = 1; k < 4; k++)
        {
            float x = barPos.X + bw * k / 4f;
            DrawLine(new Vector2(x, barPos.Y + 1f), new Vector2(x, barPos.Y + bh - 1f), new Color(RegisterTheme.Ink, 0.30f * a.Alpha), 1f);
        }
        DrawRect(new Rect2(barPos, new Vector2(bw, bh)), new Color(RegisterTheme.Ink, 0.92f * a.Alpha), false, 1f);
    }

    private void DrawSplat(Splat s)
    {
        float t = Mathf.Clamp(s.Age / s.Duration, 0f, 1f);
        float alpha = (1f - t) * (1f - t) * 0.52f;
        if (alpha <= 0.001f) return;
        float rad = s.Size * (0.55f + 0.45f * t);
        DrawCircle(s.Pos, rad, new Color(s.Color, alpha));
        for (int i = 0; i < 9; i++)
        {
            float ang = RegisterTheme.Hash01(s.Seed + i * 23) * Mathf.Tau;
            float dist = rad * (1.15f + RegisterTheme.Hash01(s.Seed + i * 31 + 7) * 1.5f);
            float drop = rad * (0.08f + RegisterTheme.Hash01(s.Seed + i * 47 + 3) * 0.20f);
            DrawCircle(s.Pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist, drop, new Color(s.Color, alpha * 0.85f));
        }
    }
}
