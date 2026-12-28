using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// Root node of one segment scene. The exported fields are the segment data and can be edited in the
/// Godot Inspector or by hand in the .tscn file. Child nodes under Visuals and Decorations are free-form.
/// </summary>
[GlobalClass]
public partial class SegmentScene : Node3D
{
    [Export] public string SegmentId { get; set; } = "";
    [Export] public string RoomType { get; set; } = RoomTypes.CombatInside;
    [Export] public string Theme { get; set; } = LevelThemes.Inside;
    [Export] public int[] EntryRows { get; set; } = { 2 };
    [Export] public int[] ExitRows { get; set; } = { 2 };
    [Export] public string[] Columns { get; set; } = System.Array.Empty<string>();
    [Export] public string[] Markers { get; set; } = System.Array.Empty<string>();

    public SegmentDef ToDef()
    {
        return new SegmentDef
        {
            Id = SegmentId,
            RoomType = RoomType,
            Theme = Theme,
            EntryRows = (int[])EntryRows.Clone(),
            ExitRows = (int[])ExitRows.Clone(),
            Columns = (string[])Columns.Clone(),
            Markers = (string[])Markers.Clone()
        };
    }

    public void ApplyDef(SegmentDef def)
    {
        SegmentId = def.Id;
        RoomType = def.RoomType;
        Theme = def.Theme;
        EntryRows = (int[])def.EntryRows.Clone();
        ExitRows = (int[])def.ExitRows.Clone();
        Columns = (string[])def.Columns.Clone();
        Markers = (string[])def.Markers.Clone();
    }
}
