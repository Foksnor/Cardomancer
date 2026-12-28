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

        string? idError = LevelFiles.LevelIdError(level.Id, levelPath);
        if (idError != null) loadErrors.Add(idError);

        // Each slot gets its own scene instance, so repeated segments draw separately.
        for (int i = 0; i < level.Slots.Count; i++)
        {
            string path = level.Slots[i].Segment;
            scenes.Add(null);
            if (string.IsNullOrWhiteSpace(path)) continue; // The core builder reports the missing segment.
            if (!TryLoadSegment(path, i, out SegmentDef? def, out SegmentScene? scene, out string? problem))
            {
                loadErrors.Add(problem!);
                continue;
            }
            defs[path] = def!;
            scenes[i] = scene;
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

        return new LoadedLevel
        {
            Def = level,
            Layout = layout,
            Scenes = scenes,
            LevelPath = levelPath
        };
    }

    private static bool TryLoadSegment(string path, int slotIndex, out SegmentDef? def, out SegmentScene? scene, out string? problem)
    {
        def = null;
        scene = null;
        problem = null;
        string prefix = $"Slot {slotIndex + 1}";
        if (!ResourceLoader.Exists(path))
        {
            problem = $"{prefix}: segment scene '{path}' was not found.";
            return false;
        }
        var packed = GD.Load<PackedScene>(path);
        if (packed == null)
        {
            problem = $"{prefix}: segment scene '{path}' could not be loaded.";
            return false;
        }
        Node root;
        try
        {
            root = packed.Instantiate();
        }
        catch (System.Exception ex)
        {
            problem = $"{prefix}: segment scene '{path}' could not be created: {ex.Message}";
            return false;
        }
        if (root is not SegmentScene segment)
        {
            problem = $"{prefix}: root of '{path}' does not use the SegmentScene script.";
            root.Free();
            return false;
        }
        def = segment.ToDef();
        scene = segment;
        return true;
    }
}
