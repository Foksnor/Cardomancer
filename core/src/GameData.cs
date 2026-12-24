using System.Globalization;
using System.Text;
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
    public List<string> Pattern { get; set; } = new();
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
    public List<string> StartingSlots { get; set; } = new();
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
        if (cardsFile.StartingSlots.Count > balance.Slots)
            throw new InvalidDataException("Starting slots exceed the slot count.");
        foreach (var id in cardsFile.StartingSlots)
        {
            if (!map.ContainsKey(id)) throw new InvalidDataException($"Starting slot card '{id}' does not exist.");
            int inDeck = cardsFile.StartingDeck.Count(d => d == id);
            int inSlots = cardsFile.StartingSlots.Count(d => d == id);
            if (inSlots > inDeck)
                throw new InvalidDataException($"Starting slot card '{id}' is not in the starting deck enough times.");
        }
        foreach (var id in cardsFile.RewardPool)
            if (!map.ContainsKey(id)) throw new InvalidDataException($"Reward pool card '{id}' does not exist.");
        foreach (var (name, template) in cardsFile.EnemyTemplates)
        {
            foreach (var id in template.Deck.Concat(template.Pattern))
                if (!map.ContainsKey(id)) throw new InvalidDataException($"Enemy '{name}' card '{id}' does not exist.");
            if (template.Deck.Count == 0 && template.Pattern.Count == 0)
                throw new InvalidDataException($"Enemy '{name}' has no deck or pattern.");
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
            string expanded = FillPlurals(fmt, args);
            return string.Format(CultureInfo.InvariantCulture, expanded, args);
        }
        catch (FormatException)
        {
            return fmt;
        }
    }

    /// <summary>
    /// Expands plural placeholders in a translated string. Write "{0:step|steps}" to print argument 0
    /// and its noun: "1 step" when the value is 1, and "0 steps", "2 steps", "10 steps" for any
    /// other value. Give the singular form first and the plural form second, separated by "|".
    /// The number is part of the output, so tooltip badges still wrap it. Loc.T applies this
    /// automatically to every translated string, including strings with other placeholders.
    /// </summary>
    public static string FillPlurals(string template, params object?[] args)
    {
        if (string.IsNullOrEmpty(template) || args.Length == 0) return template;
        var sb = new StringBuilder(template.Length + 16);
        int i = 0;
        while (i < template.Length)
        {
            char ch = template[i];
            if (ch == '{' && i + 1 < template.Length && template[i + 1] == '{')
            {
                sb.Append("{{");
                i += 2;
                continue;
            }
            if (ch == '{')
            {
                int digitsEnd = i + 1;
                while (digitsEnd < template.Length && char.IsDigit(template[digitsEnd])) digitsEnd++;
                if (digitsEnd > i + 1 && digitsEnd < template.Length && template[digitsEnd] == ':')
                {
                    int close = template.IndexOf('}', digitsEnd + 1);
                    if (close > digitsEnd)
                    {
                        string spec = template[(digitsEnd + 1)..close];
                        int bar = spec.IndexOf('|');
                        if (bar >= 0 && int.TryParse(template[(i + 1)..digitsEnd], out int index) && index >= 0 && index < args.Length)
                        {
                            object? value = args[index];
                            bool singular = TryGetWholeNumber(value, out long number) && number == 1;
                            string noun = singular ? spec[..bar] : spec[(bar + 1)..];
                            sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
                            if (noun.Length > 0) sb.Append(' ').Append(noun);
                            i = close + 1;
                            continue;
                        }
                    }
                }
            }
            sb.Append(ch);
            i++;
        }
        return sb.ToString();
    }

    private static bool TryGetWholeNumber(object? value, out long number)
    {
        switch (value)
        {
            case int i: number = i; return true;
            case long l: number = l; return true;
            case short s: number = s; return true;
            case uint ui: number = ui; return true;
            case ulong ul when ul <= long.MaxValue: number = (long)ul; return true;
            case string str:
                return long.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
            default:
                if (value != null)
                {
                    try
                    {
                        number = Convert.ToInt64(value, CultureInfo.InvariantCulture);
                        return true;
                    }
                    catch
                    {
                        // Not a number; fall through to the plural form.
                    }
                }
                number = 0;
                return false;
        }
    }
}
