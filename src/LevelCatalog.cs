using System.Collections.Generic;
using System.Linq;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

public sealed class LoadedLevel
{
    public LevelDef Def { get; init; } = new();
    public LevelLayout Layout { get; init; } = null!;
    public List<SegmentScene?> Scenes { get; init; } = new();
    public string LevelPath { get; init; } = "";
}

/// <summary>Loads a level file, its segment scenes and the placed layout. All validation lives in the core builder.</summary>
public static class LevelCatalog
{
    public const string TestLevelPath = "res://levels/test_level.json";

    public static string PathForLevel(string levelId) => $"res://levels/{levelId}.json";

    public static LoadedLevel? Load(string levelPath, GameData data, out string error)
    {
        error = "";
        var loadErrors = new List<string>();
        var defs = new Dictionary<string, SegmentDef>(System.StringComparer.Ordinal);
        var scenes = new List<SegmentScene?>();

        if (!Godot.FileAccess.FileExists(levelPath))
        {
            error = $"Level file '{levelPath}' was not found.";
            return null;
        }

        LevelDef level;
        try
        {
            level = LevelFiles.Parse(Godot.FileAccess.GetFileAsString(levelPath));
        }
        catch (System.Exception ex)
        {
            error = $"Level file '{levelPath}' could not be read: {ex.Message}";
            return null;
        }

        for (int i = 0; i < level.Slots.Count; i++)
        {
            string path = level.Slots[i].Segment;
            scenes.Add(null);
            if (string.IsNullOrWhiteSpace(path) || defs.ContainsKey(path)) continue;

            if (!ResourceLoader.Exists(path))
            {
                loadErrors.Add($"Slot {i + 1}: segment scene '{path}' was not found.");
                continue;
            }
            var packed = GD.Load<PackedScene>(path);
            if (packed == null)
            {
                loadErrors.Add($"Slot {i + 1}: segment scene '{path}' could not be loaded.");
                continue;
            }
            Node root;
            try
            {
                root = packed.Instantiate();
            }
            catch (System.Exception ex)
            {
                loadErrors.Add($"Slot {i + 1}: segment scene '{path}' could not be created: {ex.Message}");
                continue;
            }
            if (root is not SegmentScene segment)
            {
                loadErrors.Add($"Slot {i + 1}: root of '{path}' does not use the SegmentScene script.");
                root.Free();
                continue;
            }
            scenes[i] = segment;
            defs[path] = segment.ToDef();
        }

        var layout = LevelLayoutBuilder.Build(
            level,
            defs,
            data.Balance.GridHeight,
            LevelRules.DefaultViewColumns,
            data.CardsFile.EnemyTemplates.Keys);

        var errors = loadErrors.Concat(layout.Errors).ToList();
        if (errors.Count > 0)
        {
            error = string.Join("\n", errors);
            foreach (var scene in scenes)
                if (scene != null && GodotObject.IsInstanceValid(scene)) scene.Free();
            return null;
        }

        // A scene is loaded once per slot so repeated segments have their own visual instance.
        for (int i = 0; i < level.Slots.Count; i++)
        {
            if (scenes[i] != null) continue;
            string path = level.Slots[i].Segment;
            var packed = GD.Load<PackedScene>(path);
            if (packed?.Instantiate() is SegmentScene scene) scenes[i] = scene;
        }

        return new LoadedLevel
        {
            Def = level,
            Layout = layout,
            Scenes = scenes,
            LevelPath = levelPath
        };
    }
}
