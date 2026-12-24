using System.Text.Json.Serialization;

namespace Cardomancer.Core;

[JsonConverter(typeof(JsonStringEnumConverter<TargetRule>))]
public enum TargetRule
{
    NearestEnemy,
    Cleave,
    NearestCorpse,
    Self,
    OwnSlot,
    None
}

[JsonConverter(typeof(JsonStringEnumConverter<MoveDirection>))]
public enum MoveDirection
{
    None,
    Forward,
    Left,
    Right
}

[JsonConverter(typeof(JsonStringEnumConverter<StepType>))]
public enum StepType
{
    Damage,
    Heal,
    Move,
    Draw,
    Discard,
    EnhanceSlot,
    CorpseXp,
    Align,
    HoldLane,
    Flank,
    Aim,
    LineAttack,
    Rush,
    Pull
}

public enum IntentKind
{
    Move,
    Damage,
    Pull
}

public sealed class EnemyIntent
{
    public string Icon { get; init; } = "enemy";
    public string Label { get; init; } = "";
    public IntentKind Kind { get; init; } = IntentKind.Move;
    public List<(int X, int Y)> Cells { get; init; } = new();
}

[JsonConverter(typeof(JsonStringEnumConverter<EnhancementType>))]
public enum EnhancementType
{
    Fire,
    Shock,
    Retrigger
}

public static class Phases
{
    public const string Player = "Player";
    public const string RoundComplete = "RoundComplete";
    public const string Won = "Won";
    public const string Lost = "Lost";
}

public static class ActorKinds
{
    public const string Player = "Player";
    public const string Enemy = "Enemy";
}

public sealed class CardDef
{
    public string Id { get; set; } = "";
    public string NameKey { get; set; } = "";
    public string Rarity { get; set; } = "Common";
    public string Art { get; set; } = "damage";
    public TargetRule TargetRule { get; set; } = TargetRule.NearestEnemy;
    public int Range { get; set; } = 1;
    public List<EffectStep> Steps { get; set; } = new();
    public List<string>? Glossary { get; set; }
}

public sealed class EffectStep
{
    public StepType Type { get; set; }
    public int Amount { get; set; }
    public EnhancementType? Enhancement { get; set; }
    public MoveDirection Direction { get; set; } = MoveDirection.None;
}

public sealed class CardInstance
{
    public int Uid { get; set; }
    public string DefId { get; set; } = "";
}

public sealed class SlotState
{
    public CardInstance? Card { get; set; }
    public EnhancementType? Enhancement { get; set; }
    public int Charges { get; set; }
}

public sealed class ActorState
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = ActorKinds.Enemy;
    public string Template { get; set; } = "";
    public string NameKey { get; set; } = "";
    public string Art { get; set; } = "enemy";
    public int PatternIndex { get; set; }
    public int LineDx { get; set; }
    public int LineDy { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Hp { get; set; }
    public int MaxHp { get; set; }
    public int Xp { get; set; }
    public bool Alive { get; set; } = true;
    public int PendingDraw { get; set; }
    public List<CardInstance> DrawPile { get; set; } = new();
    public List<CardInstance> Hand { get; set; } = new();
    public List<CardInstance> Discard { get; set; } = new();
    public List<SlotState> Slots { get; set; } = new();
}

public sealed class CorpseState
{
    public int Id { get; set; }
    public string NameKey { get; set; } = "actor.corpse.name";
    public int X { get; set; }
    public int Y { get; set; }
    public int Hp { get; set; } = 1;
    public int MaxHp { get; set; } = 1;
}

public sealed class GameState
{
    public int SaveVersion { get; set; } = SaveSerializer.CurrentVersion;
    public int Turn { get; set; }
    public string Phase { get; set; } = Phases.Player;
    public int GridWidth { get; set; }
    public int GridHeight { get; set; }
    public ulong RngState { get; set; }
    public int NextUid { get; set; } = 1;
    public int NextCorpseId { get; set; } = 1;
    public List<ActorState> Actors { get; set; } = new();
    public List<CorpseState> Corpses { get; set; } = new();
    public List<string> RewardChoices { get; set; } = new();
    public bool RewardChosen { get; set; }
    public string? RewardChosenId { get; set; }
}

public sealed class GameEvent
{
    public string Key { get; set; } = "";
    public List<string> Args { get; set; } = new();

    public GameEvent()
    {
    }

    public GameEvent(string key, params string[] args)
    {
        Key = key;
        Args = args.ToList();
    }
}
