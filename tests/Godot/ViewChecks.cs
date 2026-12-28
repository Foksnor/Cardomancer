using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cardomancer.Core;
using Cardomancer.Game;
using Godot;

namespace Cardomancer.Tests;

/// <summary>Godot-side checks for the room camera and LevelCatalog.Load. Run with the ViewChecks scene headless.</summary>
public partial class ViewChecks : Node
{
    private int _passed;
    private int _failed;

    public override async void _Ready()
    {
        var data = GameData.Load(
            Godot.FileAccess.GetFileAsString("res://data/balance.json"),
            Godot.FileAccess.GetFileAsString("res://data/cards.json"));
        var loc = Loc.FromJson(Godot.FileAccess.GetFileAsString("res://translations/en.json"));

        CheckCatalog(data);
        await CheckCamera(data, loc);

        GD.Print($"Godot checks passed: {_passed}, failed: {_failed}");
        GetTree().Quit(_failed == 0 ? 0 : 1);
    }

    private void Check(bool condition, string message)
    {
        if (condition)
        {
            _passed++;
            return;
        }
        _failed++;
        GD.PrintErr("[FAIL] " + message);
    }

    private static string Slot(string segment, string type = RoomTypes.CombatInside) =>
        $"{{\"type\":\"{type}\",\"segment\":\"{segment}\",\"shift\":0,\"padding\":2}}";

    private static void WriteTempLevel(string id, string json)
    {
        string path = $"res://levels/{id}.json";
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write);
        file.StoreString(json);
    }

    private static void RemoveTempLevel(string id)
    {
        string path = $"res://levels/{id}.json";
        if (Godot.FileAccess.FileExists(path)) DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
    }

    private void CheckCatalog(GameData data)
    {
        const string missingId = "tmp_check_missing";
        try
        {
            WriteTempLevel(missingId, $"{{\"id\":\"{missingId}\",\"slots\":[{Slot("res://segments/missing_scene.tscn")}]}}");
            var level = LevelCatalog.Load($"res://levels/{missingId}.json", data, out string error);
            Check(level == null, "LevelCatalog.Load refuses a missing segment scene");
            Check(error.Contains("Slot 1") && error.Contains("missing_scene.tscn") && error.Contains("was not found"),
                "missing segment scene error names the slot and the scene: " + error);
        }
        finally
        {
            RemoveTempLevel(missingId);
        }

        const string duplicateId = "tmp_check_duplicate";
        try
        {
            string slot = Slot("res://segments/combat_inside_a.tscn");
            WriteTempLevel(duplicateId, $"{{\"id\":\"{duplicateId}\",\"slots\":[{slot},{slot}]}}");
            var level = LevelCatalog.Load($"res://levels/{duplicateId}.json", data, out string error);
            Check(level != null, "LevelCatalog.Load accepts the same scene in two slots: " + error);
            if (level != null)
            {
                Check(level.Scenes.Count == 2 && level.Scenes[0] != null && level.Scenes[1] != null,
                    "duplicate scene slots both load");
                Check(!ReferenceEquals(level.Scenes[0], level.Scenes[1]),
                    "duplicate scene slots get separate scene instances");
                foreach (var scene in level.Scenes)
                    if (scene != null && GodotObject.IsInstanceValid(scene)) scene.Free();
            }
        }
        finally
        {
            RemoveTempLevel(duplicateId);
        }

        const string badId = "tmp_check_badid";
        try
        {
            WriteTempLevel(badId, $"{{\"id\":\"other_id\",\"slots\":[{Slot("res://segments/combat_inside_a.tscn")}]}}");
            var level = LevelCatalog.Load($"res://levels/{badId}.json", data, out string error);
            Check(level == null, "LevelCatalog.Load refuses a level id that does not match its file name");
            Check(error.Contains("does not match"), "bad level id error explains the mismatch: " + error);
        }
        finally
        {
            RemoveTempLevel(badId);
        }
    }

    private async System.Threading.Tasks.Task CheckCamera(GameData data, Loc loc)
    {
        var level = LevelCatalog.Load(LevelCatalog.TestLevelPath, data, out string error);
        Check(level != null, "real test level loads through LevelCatalog.Load: " + error);
        if (level == null) return;

        // Use the same room viewport as GameRoot, so the projection is the real one.
        var container = new SubViewportContainer { Size = new Vector2(LevelCamera.RoomWidth, LevelCamera.RoomHeight) };
        AddChild(container);
        var viewport = new SubViewport
        {
            Size = new Vector2I((int)LevelCamera.RoomWidth, LevelCamera.RoomHeight),
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };
        container.AddChild(viewport);
        var room = new RoomView();
        viewport.AddChild(room);
        room.SetLevel(level.Layout, level.Scenes);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        var camera = room.FindChildren("*", "Camera3D", true, false).OfType<Camera3D>().Single();
        var rig = room.GetNode<Node3D>("CameraRig");
        Check(camera.Projection == Camera3D.ProjectionType.Perspective, "RoomView camera is perspective");
        Check(Mathf.IsEqualApprox(camera.Fov, LevelCamera.FovDegrees), "RoomView camera uses the tuned field of view");
        Check(camera.KeepAspect == Camera3D.KeepAspectEnum.Height, "RoomView camera keeps the height aspect like main");
        Check(Mathf.IsEqualApprox(rig.Position.X, level.Layout.CameraCenterX(level.Layout.StartX)),
            "RoomView camera starts at the centre for the level start");
        Check(Mathf.IsEqualApprox(camera.Position.Y, LevelCamera.Height) && Mathf.IsEqualApprox(camera.Position.Z, LevelCamera.LookTargetZ + LevelCamera.Back),
            "RoomView camera sits at the shared perspective position");

        var engine = new GameEngine(data, loc);
        var state = engine.NewLevelGame(level.Layout, 77);
        var player = engine.Player(state)!;
        room.Sync(state, data, loc);

        // An event with a stale non-empty id gives no actor, even when an actor has that name.
        Check(GameRoot.FindEventActor(state, loc, player.Id, "") == player, "an event actor id finds its actor");
        Check(GameRoot.FindEventActor(state, loc, "stale_id", loc.T(player.NameKey)) == null,
            "a stale event actor id gives no actor instead of a same-name actor");
        Check(GameRoot.FindEventActor(state, loc, "", loc.T(player.NameKey)) == player,
            "an empty event actor id falls back to the unique name");

        // An event.act with a stale non-empty id gives no enemy id, even when one living enemy has that name.
        var actEnemy = state.Actors.First(a => a.Kind == ActorKinds.Enemy);
        var actState = SaveSerializer.Clone(state);
        string actName = loc.T(actEnemy.NameKey);
        foreach (var other in actState.Actors.Where(a => a.Kind == ActorKinds.Enemy && loc.T(a.NameKey) == actName && a.Id != actEnemy.Id))
            other.Alive = false;
        Check(GameRoot.EnemyIdForAct(new GameEvent("event.act", actName, actEnemy.Id), actState, loc) == actEnemy.Id,
            "an act event id finds its enemy");
        Check(GameRoot.EnemyIdForAct(new GameEvent("event.act", actName, "stale_id"), actState, loc) == "",
            "a stale act event id gives no enemy id instead of a same-name enemy");
        Check(GameRoot.EnemyIdForAct(new GameEvent("event.act", actName, ""), actState, loc) == actEnemy.Id,
            "an empty act event id falls back to the unique living enemy name");

        // Direct projection with the real Camera3D at the camera centre for a player column.
        bool Projected(int playerX, int x, int y)
        {
            rig.Position = new Vector3(level.Layout.CameraCenterX(playerX), 0f, 0f);
            var point = room.CellPosition(x, y);
            point.Y = LevelCamera.CellCentreHeight;
            if (camera.IsPositionBehind(point)) return false;
            Vector2 screen = camera.UnprojectPosition(point);
            return viewport.GetVisibleRect().HasPoint(screen);
        }

        int viewMismatches = 0;
        int coreMismatches = 0;
        int sampled = 0;
        foreach (int playerX in new[] { 0, 10, 40, 87 })
        {
            for (int row = 0; row < level.Layout.BandHeight; row++)
            {
                for (int x = 0; x < level.Layout.Width; x++)
                {
                    bool expected = Projected(playerX, x, row);
                    if (room.IsCellOnScreen(x, row, playerX) != expected) viewMismatches++;
                    if (level.Layout.IsOnScreen(x, row, playerX) != expected) viewMismatches++;
                    if (LevelCamera.IsCellOnScreen(LevelCamera.CentreX(playerX, level.Layout.Width), x, row, level.Layout.BandHeight) != expected) coreMismatches++;
                    sampled++;
                }
            }
        }
        Check(viewMismatches == 0, $"RoomView.IsCellOnScreen matches the real camera projection on {sampled} cells");
        Check(coreMismatches == 0, $"the core projection matches the real camera projection on {sampled} cells");

        // The play row shows about 18 columns, the player is left of centre, and the camera snaps to the player.
        player.X = 10;
        room.Sync(state, data, loc);
        Check(Mathf.IsEqualApprox(rig.Position.X, level.Layout.CameraCenterX(10)),
            "RoomView camera snaps to the player column as soon as the player moves");
        int visible = 0, left = -1, right = -1;
        for (int x = 0; x < level.Layout.Width; x++)
        {
            if (!room.IsCellOnScreen(x, 2, 10)) continue;
            if (visible == 0) left = x;
            right = x;
            visible++;
        }
        Check(visible == LevelRules.DefaultViewColumns, $"the play row shows 18 columns (got {visible})");
        Check(left == 9 && right == 26, $"the view at player column 10 covers columns 9..26 (got {left}..{right})");
        Check(10 - left < (right - left) / 2f, "the player sits left of the centre of the view");
        Check(!room.IsCellOnScreen(8, 2, 10), "column 8 behind the player is hidden at the play row");
        Check(!room.IsCellOnScreen(27, 2, 10), "column 27 ahead is hidden at the play row");
        Check(room.IsCellOnScreen(27, 0, 10), "a far row shows column 27 while the play row hides it");
        Check(!room.IsCellOnScreen(9, 5, 10), "a near row hides column 9 while the play row shows it");

        // The view clamps at both level ends: still 18 play-row columns and no background past the room slab.
        const float slabOverhang = 0.175f; // RoomView slab is 0.35 wider than the cell span.
        float slabLeft = -0.5f - slabOverhang;
        float slabRight = level.Layout.Width - 0.5f + slabOverhang;
        float halfWidth = LevelCamera.PlayRowHalfWidth();
        foreach (int edgeX in new[] { 0, level.Layout.Width - 1 })
        {
            player.X = edgeX;
            room.Sync(state, data, loc);
            float rigX = rig.Position.X;
            Check(rigX - halfWidth >= slabLeft - 0.001f && rigX + halfWidth <= slabRight + 0.001f,
                $"the camera view at player column {edgeX} stays inside the room slab");
            int edgeVisible = 0, edgeLeft = -1, edgeRight = -1;
            for (int x = 0; x < level.Layout.Width; x++)
            {
                if (!room.IsCellOnScreen(x, 2, edgeX)) continue;
                if (edgeVisible == 0) edgeLeft = x;
                edgeRight = x;
                edgeVisible++;
            }
            Check(edgeVisible == LevelRules.DefaultViewColumns, $"the play row shows 18 columns at player column {edgeX} (got {edgeVisible})");
            Check(edgeX == 0 ? edgeLeft == 0 && edgeRight == 17 : edgeRight == level.Layout.Width - 1 && edgeLeft == level.Layout.Width - 18,
                $"the view at player column {edgeX} shows the level columns {edgeLeft}..{edgeRight}");
        }

        // A player step pans the camera with the token, and a Sync during the pan cannot snap the rig.
        player.X = 10;
        room.Sync(state, data, loc);
        float panFrom = rig.Position.X;
        float panTo = level.Layout.CameraCenterX(11);
        player.X = 11;
        Task pan = room.MoveActorAsync(player.Id, 11, 2, 0.3);
        bool sawPanMid = false;
        bool syncSnapped = false;
        while (!pan.IsCompleted)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            float rigX = rig.Position.X;
            if (rigX > panFrom + 0.01f && rigX < panTo - 0.01f) sawPanMid = true;
            room.Sync(state, data, loc, false);
            if (!Mathf.IsEqualApprox(rig.Position.X, rigX)) syncSnapped = true;
        }
        await pan;
        Check(sawPanMid, "the camera rig moves smoothly during a player step");
        Check(!syncSnapped, "a Sync during the camera pan does not snap the rig");
        Check(Mathf.IsEqualApprox(rig.Position.X, panTo), "the camera rig ends on the player's new column");

        // RoomView.IsCellOnScreen also works when the rig is still at another player column (mid-turn queries).
        player.X = 10;
        room.Sync(state, data, loc);
        var queried = new List<(int playerX, int row, int x, bool onScreen)>();
        foreach (int playerX in new[] { 0, 40, 87 })
        {
            for (int row = 0; row < level.Layout.BandHeight; row++)
            for (int x = 0; x < level.Layout.Width; x++)
                queried.Add((playerX, row, x, room.IsCellOnScreen(x, row, playerX)));
        }
        bool rigStayed = Mathf.IsEqualApprox(rig.Position.X, level.Layout.CameraCenterX(10));
        int shifted = 0;
        foreach (var q in queried)
            if (q.onScreen != Projected(q.playerX, q.x, q.row)) shifted++;
        Check(rigStayed, "RoomView.IsCellOnScreen does not move the camera rig");
        Check(shifted == 0, $"RoomView.IsCellOnScreen projects for the queried player column while the rig stands elsewhere ({shifted} mismatches)");

        CheckHealthBars(room);
        await CheckEnemyMoveAnimation(room, level, data, loc);

        RemoveChild(container);
        container.Free();
    }

    private static string Arg(GameEvent ev, int index) => index >= 0 && index < ev.Args.Count ? ev.Args[index] : "";

    /// <summary>
    /// Runs one real turn end and plays every enemy move in the room. Same-name enemies must resolve to
    /// their own actor id, and each visual must step between its old and new gameplay cells without jumping.
    /// </summary>
    private async Task CheckEnemyMoveAnimation(RoomView room, LoadedLevel level, GameData data, Loc loc)
    {
        var engine = new GameEngine(data, loc);
        var state = engine.NewLevelGame(level.Layout, 77);
        var frames = new List<(GameEvent Event, GameState After)>();
        engine.EventObserver = (ev, st) => frames.Add((ev, SaveSerializer.Clone(st)));
        engine.EndTurn(state);
        engine.EventObserver = null;

        int enemyPhase = frames.FindIndex(f => f.Event.Key == "event.enemy_phase");
        Check(enemyPhase >= 0, "a turn end reaches the enemy phase");
        if (enemyPhase < 0) return;
        var enemyPhaseStart = frames[enemyPhase].After;

        var blocks = new List<List<(GameEvent Event, GameState After)>>();
        List<(GameEvent Event, GameState After)>? current = null;
        foreach (var frame in frames.Skip(enemyPhase + 1))
        {
            if (frame.Event.Key == "event.win" || frame.Event.Key == "event.lost") break;
            if (frame.Event.Key == "event.act")
            {
                current = new List<(GameEvent Event, GameState After)>();
                blocks.Add(current);
            }
            current?.Add(frame);
        }
        Check(blocks.Count >= 2, $"the enemy phase has several enemy tracks ({blocks.Count})");
        var ids = blocks.Select(b => GameRoot.EnemyIdForAct(b[0].Event, enemyPhaseStart, loc)).ToList();
        Check(ids.All(id => !string.IsNullOrEmpty(id)), "every enemy track resolves to an enemy id");
        Check(ids.Distinct().Count() == ids.Count, "same-name enemies resolve to different actor ids");
        Check(ids.All(id => enemyPhaseStart.Actors.Any(a => a.Id == id && a.Kind == ActorKinds.Enemy)),
            "every resolved id is an enemy actor");

        room.Sync(enemyPhaseStart, data, loc, true);
        var dynamic = room.GetNode<Node3D>("Dynamic");
        var display = SaveSerializer.Clone(enemyPhaseStart);
        int moves = 0, jumps = 0, offLine = 0, noStep = 0, wrongTarget = 0, wrongMover = 0;

        for (int b = 0; b < blocks.Count; b++)
        {
            string id = ids[b];
            var dispActor = display.Actors.FirstOrDefault(a => a.Id == id);
            if (dispActor == null) continue;
            foreach (var frame in blocks[b])
            {
                if (frame.Event.Key != "event.move") continue;
                if (Arg(frame.Event, 3) != id) wrongMover++;
                if (!int.TryParse(Arg(frame.Event, 1), out int mx) || !int.TryParse(Arg(frame.Event, 2), out int my)) continue;
                var afterActor = frame.After.Actors.FirstOrDefault(a => a.Id == id);
                if (afterActor == null || afterActor.X != mx || afterActor.Y != my) { wrongTarget++; continue; }
                if (dynamic.GetNodeOrNull<Node3D>(id) is not Node3D node) { wrongTarget++; continue; }
                if (node.Position.DistanceTo(room.CellPosition(dispActor.X, dispActor.Y)) > 0.01f) wrongTarget++;

                var from = node.Position;
                var to = room.CellPosition(mx, my);
                Task move = room.MoveActorAsync(id, mx, my, 0.2);
                var samples = new List<Vector3> { from };
                while (!move.IsCompleted)
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    samples.Add(node.Position);
                    room.Sync(display, data, loc, true);
                }
                await move;

                bool stepped = false;
                float minX = Mathf.Min(from.X, to.X) - 0.02f, maxX = Mathf.Max(from.X, to.X) + 0.02f;
                float minZ = Mathf.Min(from.Z, to.Z) - 0.02f, maxZ = Mathf.Max(from.Z, to.Z) + 0.02f;
                foreach (var sample in samples)
                {
                    if (sample.DistanceTo(from) > 0.05f && sample.DistanceTo(to) > 0.05f) stepped = true;
                    if (sample.X < minX || sample.X > maxX || sample.Z < minZ || sample.Z > maxZ) offLine++;
                }
                for (int i = 1; i < samples.Count; i++)
                    if (samples[i].DistanceTo(samples[i - 1]) > 0.9f) jumps++;
                if (!stepped) noStep++;

                dispActor.X = mx;
                dispActor.Y = my;
                room.Sync(display, data, loc, true);
                if (node.Position.DistanceTo(to) > 0.01f) wrongTarget++;
                moves++;
            }
        }

        Check(moves >= 2, $"enemies move during the turn end ({moves} moves)");
        Check(jumps == 0, $"no enemy visual jumps a whole cell in one frame ({jumps} jumps)");
        Check(offLine == 0, $"enemy visuals stay on the step between the old and new cell ({offLine} off-line samples)");
        Check(noStep == 0, $"every enemy move shows an intermediate step ({noStep} without)");
        Check(wrongTarget == 0, $"every enemy move starts on the old gameplay cell and ends on the new one ({wrongTarget} wrong)");
        Check(wrongMover == 0, $"every enemy move event names the track enemy id ({wrongMover} wrong)");

        int finalMismatch = 0;
        foreach (string id in ids)
        {
            var dispActor = display.Actors.FirstOrDefault(a => a.Id == id);
            var finalActor = state.Actors.FirstOrDefault(a => a.Id == id);
            if (dispActor == null || finalActor == null || dispActor.X != finalActor.X || dispActor.Y != finalActor.Y) finalMismatch++;
        }
        Check(finalMismatch == 0, $"enemy visuals track the gameplay cells at the end of the turn ({finalMismatch} mismatches)");
    }

    private void CheckHealthBars(RoomView room)
    {
        var dynamic = room.GetNode<Node3D>("Dynamic");
        var bars = new List<(MeshInstance3D Node, StandardMaterial3D Material, QuadMesh Quad)>();
        foreach (var node in dynamic.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            if (node.Mesh is not QuadMesh quad) continue;
            if (node.MaterialOverride is not StandardMaterial3D material) continue;
            if (material.BillboardMode != BaseMaterial3D.BillboardModeEnum.Enabled) continue;
            if (material.RenderPriority == 0) continue;
            bars.Add((node, material, quad));
        }
        var backs = bars.Where(b => b.Material.RenderPriority == 1).ToList();
        var fills = bars.Where(b => b.Material.RenderPriority == 2).ToList();
        Check(backs.Count >= 2 && fills.Count >= 2, $"health bars draw a background and a fill for actors and corpses (back {backs.Count}, fill {fills.Count})");
        Check(bars.All(b => b.Material.NoDepthTest && b.Material.Transparency == BaseMaterial3D.TransparencyEnum.Alpha),
            "health bar backgrounds and fills are billboards with no depth test in the transparent pass");
        Check(fills.All(f => f.Node.Visible && f.Quad.Size.X > 0.5f && f.Quad.Size.Y > 0.04f),
            "health bar fills are visible with a positive size");
        Check(backs.All(b => b.Quad.Size.X > 0.9f), "health bar backgrounds are wider than the fills");
        Check(fills.Any(f => IsColor(f.Material.AlbedoColor, new Color("#4cc38a"))), "the player health fill is green");
        Check(fills.Any(f => IsColor(f.Material.AlbedoColor, new Color("#e5534b"))), "the enemy health fill is red");
        Check(fills.All(f => IsColor(f.Material.AlbedoColor, new Color("#070a10")) == false), "no health fill uses the dark background colour");
    }

    private static bool IsColor(Color a, Color b) =>
        Mathf.Abs(a.R - b.R) < 0.01f && Mathf.Abs(a.G - b.G) < 0.01f && Mathf.Abs(a.B - b.B) < 0.01f;
}
