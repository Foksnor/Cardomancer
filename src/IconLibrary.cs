using System.Text;
using Godot;

namespace Cardomancer.Game;

/// <summary>Loads and caches the white SVG icons directly from the repo as runtime textures.</summary>
public static class IconLibrary
{
    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> Cache = new();

    public static Texture2D Get(string name)
    {
        if (Cache.TryGetValue(name, out var tex)) return tex;
        string path = $"res://assets/icons/{name}.svg";
        tex = Godot.FileAccess.FileExists(path) ? LoadSvg(path) : LoadFallback();
        Cache[name] = tex;
        return tex;
    }

    private static Texture2D LoadFallback()
    {
        const string key = "res://assets/icons/enhance.svg";
        if (Cache.TryGetValue(key, out var cached)) return cached;
        var fallback = LoadSvg(key);
        Cache[key] = fallback;
        return fallback;
    }

    private static Texture2D LoadSvg(string resPath)
    {
        // Rasterize the SVG at 4x so the stamped glyphs stay crisp at every UI size.
        var image = new Image();
        Error err = image.LoadSvgFromBuffer(Encoding.UTF8.GetBytes(Godot.FileAccess.GetFileAsString(resPath)), 4f);
        if (err != Error.Ok)
        {
            GD.PushError($"Could not rasterize icon {resPath}: {err}");
            image = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8);
        }
        return ImageTexture.CreateFromImage(image);
    }

    public static string ForStep(Cardomancer.Core.StepType type, Cardomancer.Core.TargetRule rule, Cardomancer.Core.EnhancementType? enhancement, Cardomancer.Core.MoveDirection direction = Cardomancer.Core.MoveDirection.None)
    {
        return type switch
        {
            Cardomancer.Core.StepType.Damage => rule == Cardomancer.Core.TargetRule.Cleave ? "cleave" : "damage",
            Cardomancer.Core.StepType.Heal => "heal",
            Cardomancer.Core.StepType.Move => direction switch
            {
                Cardomancer.Core.MoveDirection.Forward => "move_forward",
                Cardomancer.Core.MoveDirection.Left => "move_left",
                Cardomancer.Core.MoveDirection.Right => "move_right",
                _ => "move"
            },
            Cardomancer.Core.StepType.Draw => "draw",
            Cardomancer.Core.StepType.Discard => "discard",
            Cardomancer.Core.StepType.EnhanceSlot => EnhancementName(enhancement),
            Cardomancer.Core.StepType.CorpseXp => "corpse",
            _ => "enhance"
        };
    }

    public static string EnhancementName(Cardomancer.Core.EnhancementType? enhancement)
    {
        return enhancement switch
        {
            Cardomancer.Core.EnhancementType.Fire => "fire",
            Cardomancer.Core.EnhancementType.Shock => "shock",
            Cardomancer.Core.EnhancementType.Retrigger => "retrigger",
            _ => "enhance"
        };
    }

    /// <summary>Rarity colors are wax-seal inks: ochre for common, faded blue for uncommon, sealing red for rare.</summary>
    public static Color RarityColor(string rarity)
    {
        return rarity.ToLowerInvariant() switch
        {
            "uncommon" => RegisterTheme.StampBlue,
            "rare" => RegisterTheme.WaxRed,
            _ => RegisterTheme.Ochre
        };
    }
}
