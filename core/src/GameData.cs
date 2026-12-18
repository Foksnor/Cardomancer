using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cardomancer.Core;

public sealed class EnhancementNumbers
{
    public int FireBonusDamage { get; set; } = 2;
    public int ShockDamage { get; set; } = 3;
}

public sealed class PlayerSetup
{
    public string Id { get; set; } = "player";
    public string NameKey { get; set; } = "actor.knevelaar.name";
    public string Art { get; set; } = "player";
    public int Hp { get; set; } = 40;
    public int X { get; set; }
    public int Y { get; set; }
}

public sealed class EnemySetup
{
    public string Id { get; set; } = "";
    public string Template { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
}

public sealed class EnemyTemplate
{
    public string NameKey { get; set; } = "";
    public string Art { get; set; } = "enemy";
    public int Hp { get; set; } = 8;
    public List<string> Deck { get; set; } = new();
}

public sealed class BalanceData
{
    public int GridWidth { get; set; } = 6;
    public int GridHeight { get; set; } = 6;
    public int Slots { get; set; } = 4;
    public int BaseDraw { get; set; } = 7;
    public int EnemyMoveToward { get; set; } = 2;
    public int RewardChoices { get; set; } = 3;
    public int MaxEnhanceCharges { get; set; } = 9;
    public EnhancementNumbers Enhancements { get; set; } = new();
    public PlayerSetup Player { get; set; } = new();
    public List<EnemySetup> Enemies { get; set; } = new();
}

public sealed class CardDataFile
{
    public List<CardDef> Cards { get; set; } = new();
    public List<string> StartingDeck { get; set; } = new();
    public Dictionary<string, EnemyTemplate> EnemyTemplates { get; set; } = new();
    public List<string> RewardPool { get; set; } = new();
}

public sealed class GameData
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public BalanceData Balance { get; private init; } = new();
    public CardDataFile CardsFile { get; private init; } = new();
    public Dictionary<string, CardDef> Cards { get; private init; } = new();

    public static GameData Load(string balanceJson, string cardsJson)
    {
        var balance = JsonSerializer.Deserialize<BalanceData>(balanceJson, JsonOptions) ?? throw new InvalidDataException("balance.json is empty");
        var cardsFile = JsonSerializer.Deserialize<CardDataFile>(cardsJson, JsonOptions) ?? throw new InvalidDataException("cards.json is empty");
        return FromData(balance, cardsFile);
    }

    public static GameData FromData(BalanceData balance, CardDataFile cardsFile)
    {
        var map = new Dictionary<string, CardDef>(StringComparer.Ordinal);
        foreach (var card in cardsFile.Cards)
        {
            if (string.IsNullOrWhiteSpace(card.Id)) throw new InvalidDataException("A card has no id.");
            if (!map.TryAdd(card.Id, card)) throw new InvalidDataException($"Duplicate card id '{card.Id}'.");
        }
        foreach (var id in cardsFile.StartingDeck)
            if (!map.ContainsKey(id)) throw new InvalidDataException($"Starting deck card '{id}' does not exist.");
        foreach (var id in cardsFile.RewardPool)
            if (!map.ContainsKey(id)) throw new InvalidDataException($"Reward pool card '{id}' does not exist.");
        foreach (var (name, template) in cardsFile.EnemyTemplates)
        {
            foreach (var id in template.Deck)
                if (!map.ContainsKey(id)) throw new InvalidDataException($"Enemy '{name}' deck card '{id}' does not exist.");
        }
        foreach (var enemy in balance.Enemies)
        {
            if (!cardsFile.EnemyTemplates.ContainsKey(enemy.Template))
                throw new InvalidDataException($"Enemy template '{enemy.Template}' does not exist.");
        }
        return new GameData
        {
            Balance = balance,
            CardsFile = cardsFile,
            Cards = map
        };
    }

    public CardDef Card(string id) => Cards.TryGetValue(id, out var def) ? def : throw new KeyNotFoundException($"Unknown card '{id}'.");
    public CardDef Card(CardInstance instance) => Card(instance.DefId);
}

public sealed class Loc
{
    private readonly Dictionary<string, string> _texts = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, string> Texts => _texts;

    public static Loc FromJson(string json)
    {
        var map = JsonSerializer.Deserialize<Dictionary<string, string>>(json, GameData.JsonOptions) ?? new();
        var loc = new Loc();
        foreach (var (k, v) in map) loc._texts[k] = v ?? k;
        return loc;
    }

    public bool Has(string key) => _texts.ContainsKey(key);

    public string T(string key)
    {
        return _texts.TryGetValue(key, out var fmt) ? fmt : key;
    }

    public string T(string key, params object?[] args)
    {
        string fmt = T(key);
        if (args.Length == 0) return fmt;
        try
        {
            return string.Format(CultureInfo.InvariantCulture, fmt, args);
        }
        catch (FormatException)
        {
            return fmt;
        }
    }
}
