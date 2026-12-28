using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cardomancer.Core;

public static class SaveSerializer
{
    public const int CurrentVersion = 2;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize(GameState state)
    {
        state.SaveVersion = CurrentVersion;
        return JsonSerializer.Serialize(state, Options);
    }

    public static GameState Deserialize(string json)
    {
        var state = JsonSerializer.Deserialize<GameState>(json, Options)
                    ?? throw new InvalidDataException("Save data is empty.");
        if (state.SaveVersion < CurrentVersion)
            throw new InvalidDataException($"Save version {state.SaveVersion} is no longer supported. Start a new run.");
        if (state.SaveVersion > CurrentVersion)
            throw new InvalidDataException($"Save version {state.SaveVersion} is newer than this game supports. Update the game.");
        state.Actors ??= new();
        state.Corpses ??= new();
        state.RewardChoices ??= new();
        foreach (var actor in state.Actors)
        {
            actor.DrawPile ??= new();
            actor.Hand ??= new();
            actor.Discard ??= new();
            actor.Slots ??= new();
        }
        return state;
    }

    public static GameState Clone(GameState state) => Deserialize(Serialize(state));

    public static void SaveToFile(GameState state, string path)
    {
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, Serialize(state));
        File.Move(tmp, path, overwrite: true);
    }

    public static GameState LoadFromFile(string path) => Deserialize(File.ReadAllText(path));
}
