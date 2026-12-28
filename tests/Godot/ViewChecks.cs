using System.Collections.Generic;
using System.Linq;
using Cardomancer.Core;
using Cardomancer.Game;
using Godot;

namespace Cardomancer.Tests;

/// <summary>Godot-side checks for the room camera and LevelCatalog.Load. Run with the ViewChecks scene headless.</summary>
public partial class ViewChecks : Node
{
    private int _passed;
    private int _failed;

    public override void _Ready()
    {
        var data = GameData.Load(
            Godot.FileAccess.GetFileAsString("res://data/balance.json"),
            Godot.FileAccess.GetFileAsString("res://data/cards.json"));
        var loc = Loc.FromJson(Godot.FileAccess.GetFileAsString("res://translations/en.json"));

        CheckCatalog(data);
        CheckCamera(data, loc);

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

    private void CheckCamera(GameData data, Loc loc)
    {
        var level = LevelCatalog.Load(LevelCatalog.TestLevelPath, data, out string error);
        Check(level != null, "real test level loads through LevelCatalog.Load: " + error);
        if (level == null) return;

        var room = new RoomView();
        AddChild(room);
        room.SetLevel(level.Layout, level.Scenes);

        var camera = room.FindChildren("*", "Camera3D", true, false).OfType<Camera3D>().Single();
        Check(camera.Projection == Camera3D.ProjectionType.Orthogonal, "RoomView camera is orthographic");
        Check(camera.KeepAspect == Camera3D.KeepAspectEnum.Width, "RoomView camera keeps the width aspect");
        Check(Mathf.IsEqualApprox(camera.Size, level.Layout.ViewWidth), "RoomView camera size equals the view width");
        Check(Mathf.IsEqualApprox(camera.Size, LevelRules.DefaultViewColumns), "RoomView camera shows the 18-column window");

        var rig = room.GetNode<Node3D>("CameraRig");
        Check(Mathf.IsEqualApprox(rig.Position.X, level.Layout.CameraCenterX(level.Layout.StartX)),
            "RoomView camera starts on the window centre at the level start");

        var engine = new GameEngine(data, loc);
        var state = engine.NewLevelGame(level.Layout, 77);
        room.Sync(state, data, loc);
        var player = engine.Player(state)!;
        player.X = 10;
        room.Sync(state, data, loc);
        Check(Mathf.IsEqualApprox(rig.Position.X, level.Layout.CameraCenterX(10)),
            "RoomView camera snaps to the new window as soon as the player moves");
        Check(Mathf.IsEqualApprox(rig.Position.X, 9 + (level.Layout.ViewWidth - 1) / 2f),
            "RoomView camera at player column 10 centres the 9..26 window");

        RemoveChild(room);
        room.Free();
    }
}
