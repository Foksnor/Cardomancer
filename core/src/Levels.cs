using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cardomancer.Core;

public static class LevelThemes
{
    public const string Inside = "Inside";
    public const string Outside = "Outside";
    public const string Transition = "Transition";

    public static readonly string[] All = { Inside, Outside, Transition };
}

public static class RoomTypes
{
    public const string CombatInside = "combat_inside";
    public const string CombatOutside = "combat_outside";
    public const string Treasure = "treasure";
    public const string TransitionInOut = "transition_in_out";
    public const string TransitionOutIn = "transition_out_in";
    public const string Boss = "boss";

    public static readonly string[] All =
    {
        CombatInside, CombatOutside, Treasure, TransitionInOut, TransitionOutIn, Boss
    };

    public static bool IsKnown(string roomType) => Array.IndexOf(All, roomType) >= 0;

    public static string ThemeFor(string roomType) => roomType switch
    {
        CombatOutside => LevelThemes.Outside,
        TransitionInOut or TransitionOutIn => LevelThemes.Transition,
        _ => LevelThemes.Inside
    };

    /// <summary>True when the transition starts inside on its left half. False for outside to inside.</summary>
    public static bool InsideOnLeft(string roomType) => roomType != TransitionOutIn;
}

public static class MarkerKinds
{
    public const string Chest = "chest";
}

public enum TileKind
{
    Empty,
    Floor,
    Wall
}

public readonly record struct Tile(TileKind Kind, int Height)
{
    public static readonly Tile Empty = new(TileKind.Empty, 0);
    public bool IsEmpty => Kind == TileKind.Empty;
    public bool IsFloor => Kind == TileKind.Floor;
    public bool IsWall => Kind == TileKind.Wall;
}

public sealed class MarkerDef
{
    public string Kind { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }

    public override string ToString() => $"{Kind}@{X},{Y}";
}

/// <summary>Parsing and formatting for the hand-editable tokens in a segment scene.</summary>
public static class SegmentGrid
{
    /// <summary>Highest tile height a token may ask for. One box is drawn per height step.</summary>
    public const int MaxTileHeight = 20;

    public static bool TryParseTile(string token, out Tile tile)
    {
        tile = Tile.Empty;
        if (string.IsNullOrEmpty(token)) return false;
        TileKind kind = token[0] switch
        {
            'E' => TileKind.Empty,
            'F' => TileKind.Floor,
            'W' => TileKind.Wall,
            _ => (TileKind)(-1)
        };
        if ((int)kind < 0) return false;
        string heightText = token[1..];
        if (heightText.Length == 0 || !heightText.All(char.IsAsciiDigit)) return false;
        if (!int.TryParse(heightText, NumberStyles.None, CultureInfo.InvariantCulture, out int height)) return false;
        if (height > MaxTileHeight) return false;
        if (kind == TileKind.Empty && height != 0) return false;
        tile = new Tile(kind, height);
        return true;
    }

    public static string FormatTile(Tile tile)
    {
        char kind = tile.Kind switch
        {
            TileKind.Floor => 'F',
            TileKind.Wall => 'W',
            _ => 'E'
        };
        int height = tile.Kind == TileKind.Empty ? 0 : Math.Max(0, tile.Height);
        return kind + height.ToString(CultureInfo.InvariantCulture);
    }

    public static bool TryParseColumn(string column, int bandHeight, out Tile[] tiles, out string? error)
    {
        tiles = Array.Empty<Tile>();
        error = null;
        string[] tokens = (column ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length != bandHeight)
        {
            error = $"needs {bandHeight} row tokens, found {tokens.Length}";
            return false;
        }
        var parsed = new Tile[bandHeight];
        for (int y = 0; y < bandHeight; y++)
        {
            if (!TryParseTile(tokens[y], out parsed[y]))
            {
                error = $"bad token '{tokens[y]}' at row {y} (use E0, F0, W0 or F2; height is 0..{MaxTileHeight} and E only takes E0)";
                return false;
            }
        }
        tiles = parsed;
        return true;
    }

    public static string FormatColumn(IReadOnlyList<Tile> tiles)
    {
        return string.Join(' ', tiles.Select(FormatTile));
    }

    public static bool TryParseMarker(string text, out MarkerDef marker, out string? error)
    {
        marker = new MarkerDef();
        error = null;
        string value = (text ?? "").Trim();
        int at = value.LastIndexOf('@');
        if (at <= 0 || at == value.Length - 1)
        {
            error = $"bad marker '{text}' (use name@column,row)";
            return false;
        }
        string kind = value[..at];
        if (!IsValidMarkerKind(kind))
        {
            error = $"bad marker name '{kind}' (use lowercase letters, digits and _)";
            return false;
        }
        string[] parts = value[(at + 1)..].Split(',');
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int x) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int y))
        {
            error = $"bad marker position in '{text}' (use name@column,row)";
            return false;
        }
        marker = new MarkerDef { Kind = kind, X = x, Y = y };
        return true;
    }

    public static string FormatMarker(MarkerDef marker) => marker.ToString();

    public static bool IsValidMarkerKind(string kind) => LevelFiles.IsValidId(kind);
}

public sealed class SegmentDef
{
    public string Id { get; set; } = "";
    public string RoomType { get; set; } = RoomTypes.CombatInside;
    public string Theme { get; set; } = LevelThemes.Inside;
    public int[] EntryRows { get; set; } = Array.Empty<int>();
    public int[] ExitRows { get; set; } = Array.Empty<int>();
    public string[] Columns { get; set; } = Array.Empty<string>();
    public string[] Markers { get; set; } = Array.Empty<string>();

    public int Width => Columns.Length;

    public SegmentDef Clone()
    {
        return new SegmentDef
        {
            Id = Id,
            RoomType = RoomType,
            Theme = Theme,
            EntryRows = (int[])EntryRows.Clone(),
            ExitRows = (int[])ExitRows.Clone(),
            Columns = (string[])Columns.Clone(),
            Markers = (string[])Markers.Clone()
        };
    }

    /// <summary>Makes a ready-to-edit rectangular room: walls on top and bottom, floor inside, seams on row 2.</summary>
    public static SegmentDef CreateRoom(string id, string roomType, int width = 8, int bandHeight = 6)
    {
        if (width < 3) throw new ArgumentOutOfRangeException(nameof(width), "A room needs at least 3 columns.");
        if (bandHeight < 3) throw new ArgumentOutOfRangeException(nameof(bandHeight), "A room needs at least 3 rows.");
        int seamRow = Math.Min(2, bandHeight - 2);
        var columns = new string[width];
        for (int x = 0; x < width; x++)
        {
            var tiles = new Tile[bandHeight];
            bool seamColumn = x == 0 || x == width - 1;
            for (int y = 0; y < bandHeight; y++)
            {
                if (y == 0 || y == bandHeight - 1) tiles[y] = new Tile(TileKind.Wall, 0);
                else if (seamColumn) tiles[y] = y == seamRow ? new Tile(TileKind.Floor, 0) : new Tile(TileKind.Wall, 0);
                else tiles[y] = new Tile(TileKind.Floor, 0);
            }
            columns[x] = SegmentGrid.FormatColumn(tiles);
        }
        return new SegmentDef
        {
            Id = id,
            RoomType = roomType,
            Theme = RoomTypes.ThemeFor(roomType),
            EntryRows = new[] { seamRow },
            ExitRows = new[] { seamRow },
            Columns = columns,
            Markers = Array.Empty<string>()
        };
    }
}

public sealed class LevelSlotDef
{
    public string Type { get; set; } = "";
    public string Segment { get; set; } = "";
    /// <summary>Authoring only: the builder keeps this scene when it rerolls the slot. The game loads Segment.</summary>
    public bool Fixed { get; set; }
    /// <summary>Authoring only: the builder uses it to pick a segment for a random slot. The game loads Segment.</summary>
    public long Seed { get; set; }
    public int Shift { get; set; }
    public int Padding { get; set; } = 2;
}

public sealed class LevelDef
{
    public string Id { get; set; } = "";
    public List<LevelSlotDef> Slots { get; set; } = new();
}

public static class LevelFiles
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public static LevelDef Parse(string json)
    {
        var level = JsonSerializer.Deserialize<LevelDef>(json, JsonOptions) ?? throw new InvalidDataException("Level file is empty.");
        level.Slots ??= new();
        level.Slots.RemoveAll(s => s == null);
        return level;
    }

    public static string Serialize(LevelDef level) => JsonSerializer.Serialize(level, JsonOptions);

    public static string SegmentPath(string id) => $"res://segments/{id}.tscn";

    /// <summary>True for a non-empty id of lowercase letters, digits and _ (segment ids and marker names).</summary>
    public static bool IsValidId(string? id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        foreach (char c in id)
        {
            if (!(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_')) return false;
        }
        return true;
    }

    public static string SegmentId(string path)
    {
        string file = FileName(path);
        return file.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase) ? file[..^5] : file;
    }

    /// <summary>The file name of a level file without the .json extension. This is the id Resume looks up.</summary>
    public static string LevelIdOf(string path)
    {
        string file = FileName(path);
        return file.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? file[..^5] : file;
    }

    /// <summary>Checks that a level id matches its file name, so Resume can find the file from the saved id. Null means it is valid.</summary>
    public static string? LevelIdError(string? levelId, string levelPath)
    {
        if (string.IsNullOrWhiteSpace(levelId)) return "The level file has no id.";
        string fileId = LevelIdOf(levelPath);
        if (levelId != fileId)
            return $"Level id '{levelId}' does not match the file name '{fileId}'. Rename the file or change the id so Resume can find it.";
        return null;
    }

    private static string FileName(string path)
    {
        string file = path.Replace('\\', '/');
        int slash = file.LastIndexOf('/');
        return slash >= 0 ? file[(slash + 1)..] : file;
    }
}

public static class LevelRules
{
    /// <summary>Columns the room camera aims to show at the play row. The camera centre sits ahead of the player, so the player is on the left side of the view.</summary>
    public const int DefaultViewColumns = 18;

    /// <summary>Picks a segment of the given room type. The same seed and files always give the same pick.</summary>
    public static string? PickSegment(string roomType, long seed, IReadOnlyDictionary<string, SegmentDef> segments)
    {
        var paths = segments
            .Where(kv => kv.Value.RoomType == roomType)
            .Select(kv => kv.Key)
            .OrderBy(k => k, StringComparer.Ordinal)
            .ToList();
        if (paths.Count == 0) return null;
        long index = ((seed % paths.Count) + paths.Count) % paths.Count;
        return paths[(int)index];
    }

}

/// <summary>
/// Perspective room camera and its exact on-screen test. The room view builds its Camera3D from these
/// values, and the headless tests use this same projection when Godot is not running.
/// </summary>
public static class LevelCamera
{
    /// <summary>Vertical field of view in degrees. Narrower than main's 40 so 18 columns fit from main's camera angle.</summary>
    public const float FovDegrees = 32f;

    /// <summary>Width of the room viewport in GameRoot.</summary>
    public const float RoomWidth = 1280f;

    /// <summary>Height of the room viewport in GameRoot.</summary>
    public const int RoomHeight = 412;

    /// <summary>Aspect of the room viewport in GameRoot.</summary>
    public const float RoomAspect = RoomWidth / RoomHeight;

    /// <summary>Camera height above the floor, like main's test room.</summary>
    public const float Height = 7.6f;

    /// <summary>Camera distance behind the look target along z, like main's test room.</summary>
    public const float Back = 5.95f;

    /// <summary>Z of the look target on the band centre line, like main's test room.</summary>
    public const float LookTargetZ = 0.25f;

    /// <summary>Camera centre ahead of the player in columns. Mid-level the play row shows columns playerX-1..playerX+16.</summary>
    public const float CentreAhead = 7.05f;

    /// <summary>Height of the cell centre point that the on-screen test projects.</summary>
    public const float CellCentreHeight = 0.05f;

    /// <summary>World z of the play row (row 2 of a 6-row band).</summary>
    public const float PlayRowZ = -0.5f;

    /// <summary>
    /// World margin the view keeps past the first and last cell edge. It equals the room slab overhang
    /// (the slab is 0.35 wider than the cell span), so no background shows past the room at either end.
    /// </summary>
    public const float EndMargin = 0.175f;

    /// <summary>Half width of the view in world units at the play row.</summary>
    public static float PlayRowHalfWidth()
    {
        float dy = CellCentreHeight - Height;
        float dz = PlayRowZ - (LookTargetZ + Back);
        float fy = -Height;
        float fz = -Back;
        float length = MathF.Sqrt(fy * fy + fz * fz);
        fy /= length;
        fz /= length;
        float forward = dy * fy + dz * fz;
        return forward * MathF.Tan(FovDegrees * MathF.PI / 360f) * RoomAspect;
    }

    /// <summary>
    /// World x of the camera centre when the player stands at playerX. The camera follows the player and
    /// stops at both level ends, keeping both view edges inside the room slab so the exit stays in view.
    /// </summary>
    public static float CentreX(int playerX, int levelWidth)
    {
        float centre = playerX + CentreAhead;
        if (levelWidth <= 0) return centre;
        float halfWidth = PlayRowHalfWidth();
        float minCentre = -0.5f - EndMargin + halfWidth;
        float maxCentre = levelWidth - 0.5f + EndMargin - halfWidth;
        if (maxCentre < minCentre) return (minCentre + maxCentre) * 0.5f;
        return Math.Clamp(centre, minCentre, maxCentre);
    }

    /// <summary>True when the centre of cell (x, y) projects inside the viewport for a camera at cameraX.</summary>
    public static bool IsCellOnScreen(float cameraX, int x, int y, int bandHeight)
    {
        float worldZ = y - (bandHeight - 1) / 2f;
        float dx = x - cameraX;
        float dy = CellCentreHeight - Height;
        float dz = worldZ - (LookTargetZ + Back);

        // The camera looks at (cameraX, 0, LookTargetZ) and has no yaw or roll, so right is +x.
        float fy = -Height;
        float fz = -Back;
        float length = MathF.Sqrt(fy * fy + fz * fz);
        fy /= length;
        fz /= length;

        float forward = dy * fy + dz * fz;
        if (forward <= 0f) return false;
        float up = -dy * fz + dz * fy;
        float halfHeight = forward * MathF.Tan(FovDegrees * MathF.PI / 360f);
        float halfWidth = halfHeight * RoomAspect;
        return MathF.Abs(dx) <= halfWidth && MathF.Abs(up) <= halfHeight;
    }
}

public sealed class PlacedSegment
{
    public int SlotIndex { get; set; }
    public string SegmentPath { get; set; } = "";
    public SegmentDef Def { get; set; } = null!;
    public Tile[][] Columns { get; set; } = Array.Empty<Tile[]>();
    public int StartX { get; set; }
    public int Shift { get; set; }
    public int Width => Columns.Length;
    public int EndX => StartX + Width;

    public Tile TileAt(int localX, int localY) => Columns[localX][localY];
}

public sealed class PlacedFiller
{
    /// <summary>Index of the slot after this filler strip.</summary>
    public int BeforeSlotIndex { get; set; }
    public int StartX { get; set; }
    public int Width { get; set; }
    public int ExitRow { get; set; }
    public int EntryRow { get; set; }
}

public sealed class PlacedMarker
{
    public int SlotIndex { get; set; }
    public string Kind { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
}

public sealed class LevelLayout
{
    public string LevelId { get; set; } = "";
    public int BandHeight { get; set; }
    public int Width { get; set; }
    public int StartX { get; set; }
    public int StartY { get; set; }
    public Tile[,] Tiles { get; set; } = new Tile[0, 0];
    public List<PlacedSegment> Segments { get; set; } = new();
    public List<PlacedFiller> Fillers { get; set; } = new();
    public List<PlacedMarker> Markers { get; set; } = new();
    public List<string> Errors { get; set; } = new();

    public bool IsValid => Errors.Count == 0;

    public Tile TileAt(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= BandHeight) return Tile.Empty;
        return Tiles[x, y];
    }

    public bool IsFloor(int x, int y) => TileAt(x, y).IsFloor;

    /// <summary>The last column of the level, where the final segment ends.</summary>
    public int ExitX => Width - 1;

    public bool AtExit(int x) => Width > 0 && x >= ExitX;

    /// <summary>
    /// On-screen test installed by the view: (x, y, playerX) returns true when the view draws that cell.
    /// Null uses the core perspective projection, which matches the room camera.
    /// </summary>
    public Func<int, int, int, bool>? OnScreenTest { get; set; }

    /// <summary>True when the view draws cell (x, y) while the player stands at playerX.</summary>
    public bool IsOnScreen(int x, int y, int playerX) =>
        OnScreenTest?.Invoke(x, y, playerX) ?? LevelCamera.IsCellOnScreen(LevelCamera.CentreX(playerX, Width), x, y, BandHeight);

    /// <summary>World x of the camera centre while the player stands at playerX.</summary>
    public float CameraCenterX(int playerX) => LevelCamera.CentreX(playerX, Width);
}

/// <summary>Turns a level file and its segment data into one placed grid. This is the single placement rule.</summary>
public static class LevelLayoutBuilder
{
    private sealed class ParsedSlot
    {
        public int SlotIndex;
        public LevelSlotDef Slot = null!;
        public SegmentDef? Def;
        public Tile[][] Columns = Array.Empty<Tile[]>();
        public List<MarkerDef> Markers = new();
        public bool Usable;
    }

    public static LevelLayout Build(
        LevelDef level,
        IReadOnlyDictionary<string, SegmentDef> segments,
        int bandHeight,
        int viewWidth,
        IReadOnlyCollection<string> enemyTemplateNames)
    {
        var layout = new LevelLayout { LevelId = level.Id, BandHeight = bandHeight };
        if (bandHeight <= 0)
        {
            layout.Errors.Add("The visible depth band must have at least one row.");
            return layout;
        }
        if (viewWidth <= 0) layout.Errors.Add("The camera view width must be at least one column.");
        if (level.Slots.Count == 0)
        {
            layout.Errors.Add("Level has no slots. Add at least one slot.");
            return layout;
        }

        var parsed = new List<ParsedSlot>();
        for (int i = 0; i < level.Slots.Count; i++)
            parsed.Add(ParseSlot(level.Slots[i], i, segments, bandHeight, layout.Errors));

        PlaceSlots(parsed, bandHeight, layout);
        FillTiles(parsed, bandHeight, layout);
        CollectMarkers(parsed, bandHeight, enemyTemplateNames, layout);
        SetStartCell(layout);
        return layout;
    }

    private static ParsedSlot ParseSlot(
        LevelSlotDef slot,
        int index,
        IReadOnlyDictionary<string, SegmentDef> segments,
        int bandHeight,
        List<string> errors)
    {
        var parsed = new ParsedSlot { SlotIndex = index, Slot = slot };
        string prefix = $"Slot {index + 1}";
        if (string.IsNullOrWhiteSpace(slot.Segment))
        {
            errors.Add($"{prefix}: no segment is set.");
            return parsed;
        }
        if (!segments.TryGetValue(slot.Segment, out var def))
        {
            errors.Add($"{prefix}: segment '{slot.Segment}' was not found.");
            return parsed;
        }
        parsed.Def = def;
        string label = $"{prefix} ({LevelFiles.SegmentId(slot.Segment)})";

        ValidateRoomAndPadding(slot, def, label, errors);
        if (def.Columns.Length == 0)
        {
            errors.Add($"{label}: segment has no columns.");
            return parsed;
        }

        parsed.Columns = ParseColumns(def, label, bandHeight, errors, out bool tokensOk);
        var entryRows = def.EntryRows.Distinct().OrderBy(r => r).ToList();
        var exitRows = def.ExitRows.Distinct().OrderBy(r => r).ToList();
        ValidateSeamRows(label, bandHeight, parsed.Columns, entryRows, exitRows, errors);
        parsed.Markers = ParseMarkers(def, label, bandHeight, parsed.Columns, errors);
        ValidateShift(slot, def, label, bandHeight, errors);

        if (tokensOk && entryRows.Count > 0 && exitRows.Count > 0 && !HasEntryExitPath(parsed.Columns, bandHeight, entryRows, exitRows))
            errors.Add($"{label}: there is no floor path from an entry row to an exit row.");

        parsed.Usable = tokensOk;
        return parsed;
    }

    private static void ValidateRoomAndPadding(LevelSlotDef slot, SegmentDef def, string label, List<string> errors)
    {
        if (!RoomTypes.IsKnown(def.RoomType))
            errors.Add($"{label}: room type '{def.RoomType}' is unknown.");
        else if (slot.Type != def.RoomType)
            errors.Add($"{label}: slot type '{slot.Type}' does not match segment room type '{def.RoomType}'.");
        string expectedTheme = RoomTypes.ThemeFor(def.RoomType);
        if (def.Theme != expectedTheme)
            errors.Add($"{label}: theme '{def.Theme}' must be '{expectedTheme}' for room type '{def.RoomType}'.");
        if (slot.Padding < 0)
            errors.Add($"{label}: padding must be 0 or higher.");
    }

    private static Tile[][] ParseColumns(SegmentDef def, string label, int bandHeight, List<string> errors, out bool tokensOk)
    {
        var columns = new Tile[def.Columns.Length][];
        tokensOk = true;
        for (int x = 0; x < def.Columns.Length; x++)
        {
            if (!SegmentGrid.TryParseColumn(def.Columns[x], bandHeight, out columns[x], out string? error))
            {
                errors.Add($"{label}: column {x}: {error}.");
                columns[x] = Enumerable.Repeat(Tile.Empty, bandHeight).ToArray();
                tokensOk = false;
            }
        }
        return columns;
    }

    private static void ValidateSeamRows(string label, int bandHeight, Tile[][] columns, List<int> entryRows, List<int> exitRows, List<string> errors)
    {
        if (entryRows.Count == 0) errors.Add($"{label}: mark at least one entry row.");
        if (exitRows.Count == 0) errors.Add($"{label}: mark at least one exit row.");
        int width = columns.Length;
        foreach (int row in entryRows)
        {
            if (row < 0 || row >= bandHeight) errors.Add($"{label}: entry row {row} is outside rows 0..{bandHeight - 1}.");
            else if (!columns[0][row].IsFloor) errors.Add($"{label}: entry row {row} is not a floor cell in the entry column.");
        }
        foreach (int row in exitRows)
        {
            if (row < 0 || row >= bandHeight) errors.Add($"{label}: exit row {row} is outside rows 0..{bandHeight - 1}.");
            else if (!columns[width - 1][row].IsFloor) errors.Add($"{label}: exit row {row} is not a floor cell in the exit column.");
        }
    }

    private static List<MarkerDef> ParseMarkers(SegmentDef def, string label, int bandHeight, Tile[][] columns, List<string> errors)
    {
        var markers = new List<MarkerDef>();
        int width = columns.Length;
        foreach (string markerText in def.Markers)
        {
            if (!SegmentGrid.TryParseMarker(markerText, out var marker, out string? error))
            {
                errors.Add($"{label}: {error}.");
                continue;
            }
            if (marker.X < 0 || marker.X >= width || marker.Y < 0 || marker.Y >= bandHeight)
            {
                errors.Add($"{label}: marker '{marker}' is outside the segment grid.");
                continue;
            }
            if (!columns[marker.X][marker.Y].IsFloor)
            {
                errors.Add($"{label}: marker '{marker}' is not on a floor cell.");
                continue;
            }
            markers.Add(marker);
        }
        return markers;
    }

    /// <summary>Shifts that keep every non-empty tile and marker inside rows 0..bandHeight-1, and at least one entry row and one exit row inside the band.</summary>
    public static bool TryGetShiftRange(SegmentDef def, int bandHeight, out int min, out int max)
    {
        min = 0;
        max = -1;
        if (bandHeight <= 0 || def.Columns.Length == 0) return false;
        var columns = new Tile[def.Columns.Length][];
        for (int x = 0; x < def.Columns.Length; x++)
        {
            if (!SegmentGrid.TryParseColumn(def.Columns[x], bandHeight, out columns[x], out _)) return false;
        }
        var markers = new List<MarkerDef>();
        foreach (string markerText in def.Markers)
        {
            if (!SegmentGrid.TryParseMarker(markerText, out var marker, out _)) continue;
            if (marker.X < 0 || marker.X >= columns.Length || marker.Y < 0 || marker.Y >= bandHeight) continue;
            if (!columns[marker.X][marker.Y].IsFloor) continue;
            markers.Add(marker);
        }

        int low = int.MinValue;
        int high = int.MaxValue;
        if (!Intersect(TileAndMarkerRange(columns, markers, bandHeight), ref low, ref high)) return false;
        if (!Intersect(RowsRange(def.EntryRows, bandHeight), ref low, ref high)) return false;
        if (!Intersect(RowsRange(def.ExitRows, bandHeight), ref low, ref high)) return false;
        if (low > high) return false;
        min = low;
        max = high;
        return true;
    }

    private static bool Intersect((int min, int max) range, ref int low, ref int high)
    {
        low = Math.Max(low, range.min);
        high = Math.Min(high, range.max);
        return low <= high;
    }

    private static (int min, int max) TileAndMarkerRange(Tile[][] columns, List<MarkerDef> markers, int bandHeight)
    {
        int minY = int.MaxValue;
        int maxY = int.MinValue;
        for (int x = 0; x < columns.Length; x++)
        {
            for (int y = 0; y < columns[x].Length; y++)
            {
                if (columns[x][y].IsEmpty) continue;
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
            }
        }
        foreach (var marker in markers)
        {
            minY = Math.Min(minY, marker.Y);
            maxY = Math.Max(maxY, marker.Y);
        }
        if (minY == int.MaxValue) return (-bandHeight, bandHeight);
        return (-minY, bandHeight - 1 - maxY);
    }

    /// <summary>Shifts that keep at least one of the rows inside the band.</summary>
    private static (int min, int max) RowsRange(int[] rows, int bandHeight)
    {
        var distinct = rows.Distinct().ToList();
        if (distinct.Count == 0) return (int.MaxValue, int.MinValue);
        int low = -distinct.Max();
        int high = bandHeight - 1 - distinct.Min();
        return low <= high ? (low, high) : (int.MaxValue, int.MinValue);
    }

    private static void ValidateShift(LevelSlotDef slot, SegmentDef def, string label, int bandHeight, List<string> errors)
    {
        bool allowed = TryGetShiftRange(def, bandHeight, out int minShift, out int maxShift);
        if (allowed && slot.Shift >= minShift && slot.Shift <= maxShift) return;
        string range = allowed ? $"{minShift} to {maxShift}" : "none";
        errors.Add($"{label}: shift {slot.Shift} pushes a tile or seam row out of visible rows 0..{bandHeight - 1}. Allowed shift: {range}.");
    }

    private static bool HasEntryExitPath(Tile[][] columns, int bandHeight, List<int> entryRows, List<int> exitRows)
    {
        int width = columns.Length;
        var targets = exitRows.Where(r => r >= 0 && r < bandHeight).ToHashSet();
        var seen = new bool[width, bandHeight];
        var queue = new Queue<(int x, int y)>();
        foreach (int row in entryRows)
        {
            if (row < 0 || row >= bandHeight || !columns[0][row].IsFloor) continue;
            if (seen[0, row]) continue;
            seen[0, row] = true;
            queue.Enqueue((0, row));
        }
        var dirs = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            if (x == width - 1 && targets.Contains(y)) return true;
            foreach (var (dx, dy) in dirs)
            {
                int nx = x + dx;
                int ny = y + dy;
                if (nx < 0 || nx >= width || ny < 0 || ny >= bandHeight || seen[nx, ny]) continue;
                if (!columns[nx][ny].IsFloor) continue;
                seen[nx, ny] = true;
                queue.Enqueue((nx, ny));
            }
        }
        return false;
    }

    private static List<int> SeamRows(ParsedSlot slot, int localColumn, int[] rows, int bandHeight, bool shifted)
    {
        var result = new List<int>();
        foreach (int localRow in rows.Distinct().OrderBy(r => r))
        {
            int row = shifted ? localRow + slot.Slot.Shift : localRow;
            if (row < 0 || row >= bandHeight) continue;
            if (!slot.Columns[localColumn][localRow].IsFloor) continue;
            result.Add(row);
        }
        return result;
    }

    private static void PlaceSlots(List<ParsedSlot> parsed, int bandHeight, LevelLayout layout)
    {
        PlacedSegment? previous = null;
        for (int i = 0; i < parsed.Count; i++)
        {
            var slot = parsed[i];
            string prefix = $"Slot {i + 1}";
            if (slot.Def == null || !slot.Usable)
            {
                layout.Errors.Add($"{prefix}: the segment is missing or unreadable, so this slot is not placed.");
                continue;
            }

            int startX = 0;
            int padding = Math.Max(0, slot.Slot.Padding);
            if (previous != null)
            {
                int cursorX = previous.EndX;
                int previousSlotNumber = previous.SlotIndex + 1;
                var previousRows = SeamRows(parsed[previous.SlotIndex], previous.Width - 1, previous.Def.ExitRows, bandHeight, shifted: true);
                var nextRows = SeamRows(slot, 0, slot.Def.EntryRows, bandHeight, shifted: true);
                var meeting = previousRows.Intersect(nextRows).ToList();
                if (meeting.Count > 0)
                {
                    startX = cursorX;
                }
                else if (padding > 0 && ChooseFillerRows(previousRows, nextRows, out int exitRow, out int entryRow))
                {
                    startX = cursorX + padding;
                    layout.Fillers.Add(new PlacedFiller
                    {
                        BeforeSlotIndex = i,
                        StartX = cursorX,
                        Width = padding,
                        ExitRow = exitRow,
                        EntryRow = entryRow
                    });
                }
                else
                {
                    startX = cursorX;
                    if (padding == 0)
                        layout.Errors.Add($"{prefix}: no seam row with slot {previousSlotNumber} at shift {slot.Slot.Shift}. Change the shift or set padding above 0.");
                    else
                        layout.Errors.Add($"{prefix}: no seam row with slot {previousSlotNumber} and no usable exit/entry row for filler.");
                }
            }

            var placed = new PlacedSegment
            {
                SlotIndex = i,
                SegmentPath = slot.Slot.Segment,
                Def = slot.Def,
                Columns = slot.Columns,
                StartX = startX,
                Shift = slot.Slot.Shift
            };
            layout.Segments.Add(placed);
            previous = placed;
        }
        layout.Width = layout.Segments.Count == 0 ? 0 : layout.Segments.Max(s => s.EndX);
    }

    private static bool ChooseFillerRows(List<int> exitRows, List<int> entryRows, out int exitRow, out int entryRow)
    {
        exitRow = 0;
        entryRow = 0;
        bool found = false;
        int bestDistance = int.MaxValue;
        foreach (int a in exitRows)
        {
            foreach (int b in entryRows)
            {
                int distance = Math.Abs(a - b);
                if (found && (distance > bestDistance || (distance == bestDistance && (a > exitRow || (a == exitRow && b >= entryRow)))))
                    continue;
                found = true;
                bestDistance = distance;
                exitRow = a;
                entryRow = b;
            }
        }
        return found;
    }

    private static void FillTiles(List<ParsedSlot> parsed, int bandHeight, LevelLayout layout)
    {
        layout.Tiles = new Tile[layout.Width, bandHeight];
        foreach (var placed in layout.Segments)
        {
            for (int x = 0; x < placed.Width; x++)
            {
                for (int y = 0; y < bandHeight; y++)
                {
                    int levelY = y + placed.Shift;
                    if (levelY < 0 || levelY >= bandHeight) continue;
                    var tile = placed.Columns[x][y];
                    if (tile.IsEmpty) continue;
                    layout.Tiles[placed.StartX + x, levelY] = tile;
                }
            }
        }
        foreach (var filler in layout.Fillers)
        {
            for (int c = 0; c < filler.Width; c++)
            {
                if (c == 0)
                {
                    int low = Math.Min(filler.ExitRow, filler.EntryRow);
                    int high = Math.Max(filler.ExitRow, filler.EntryRow);
                    for (int row = low; row <= high; row++)
                    {
                        if (row >= 0 && row < bandHeight) layout.Tiles[filler.StartX + c, row] = new Tile(TileKind.Floor, 0);
                    }
                }
                else if (filler.EntryRow >= 0 && filler.EntryRow < bandHeight)
                {
                    layout.Tiles[filler.StartX + c, filler.EntryRow] = new Tile(TileKind.Floor, 0);
                }
            }
        }
    }

    private static void CollectMarkers(
        List<ParsedSlot> parsed,
        int bandHeight,
        IReadOnlyCollection<string> enemyTemplateNames,
        LevelLayout layout)
    {
        var templates = new HashSet<string>(enemyTemplateNames, StringComparer.Ordinal);
        var usedCells = new HashSet<(int x, int y)>();
        foreach (var placed in layout.Segments)
        {
            var slot = parsed[placed.SlotIndex];
            string label = $"Slot {placed.SlotIndex + 1} ({LevelFiles.SegmentId(placed.SegmentPath)})";
            foreach (var marker in slot.Markers)
            {
                int x = placed.StartX + marker.X;
                int y = marker.Y + placed.Shift;
                if (x < 0 || x >= layout.Width || y < 0 || y >= bandHeight)
                {
                    layout.Errors.Add($"{label}: marker '{marker}' falls outside the visible level grid after shift {placed.Shift}.");
                    continue;
                }
                if (!layout.IsFloor(x, y))
                    layout.Errors.Add($"{label}: marker '{marker}' is not on a floor cell after placement.");
                if (!usedCells.Add((x, y)))
                    layout.Errors.Add($"{label}: more than one marker is on cell ({x}, {y}).");
                if (marker.Kind != MarkerKinds.Chest && !templates.Contains(marker.Kind))
                    layout.Errors.Add($"{label}: marker '{marker.Kind}' at ({x}, {y}) has no enemy template in data/cards.json.");
                layout.Markers.Add(new PlacedMarker
                {
                    SlotIndex = placed.SlotIndex,
                    Kind = marker.Kind,
                    X = x,
                    Y = y
                });
            }
        }
    }

    private static void SetStartCell(LevelLayout layout)
    {
        if (layout.Segments.Count == 0) return;
        var first = layout.Segments[0];
        foreach (int localRow in first.Def.EntryRows.Distinct().OrderBy(r => r))
        {
            int row = localRow + first.Shift;
            if (row < 0 || row >= layout.BandHeight) continue;
            if (!first.Columns[0][localRow].IsFloor) continue;
            layout.StartX = first.StartX;
            layout.StartY = row;
            break;
        }
        if (layout.Markers.Any(m => m.X == layout.StartX && m.Y == layout.StartY))
            layout.Errors.Add("The player start cell has a marker on it.");
    }
}
