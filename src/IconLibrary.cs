using Godot;

namespace Cardomancer.Game;

/// <summary>Loads and caches the placeholder white SVG icons.</summary>
public static class IconLibrary
{
    private static readonly System.Collections.Generic.Dictionary<string, Texture2D> Cache = new();

    public static Texture2D Get(string name)
    {
        if (Cache.TryGetValue(name, out var tex)) return tex;
        string path = $"res://assets/icons/{name}.svg";
        tex = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null!;
        if (tex == null)
        {
            string fallback = "res://assets/icons/enhance.svg";
            tex = GD.Load<Texture2D>(fallback);
        }
        Cache[name] = tex;
        return tex;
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

    public static Color RarityColor(string rarity)
    {
        return rarity.ToLowerInvariant() switch
        {
            "uncommon" => new Color("#4cc38a"),
            "rare" => new Color("#e0b341"),
            _ => new Color("#8b97a8")
        };
    }
}
