using Cardomancer.Core;
using Godot;

namespace Cardomancer.Tools;

/// <summary>Read-only scaled drawing of the whole level layout.</summary>
public partial class LevelPreviewCanvas : Control
{
    private static readonly Color Background = new("#0b1018");
    private static readonly Color EmptyColor = new("#0e1620");
    private static readonly Color FloorColor = new("#35536b");
    private static readonly Color WallColor = new("#738095");
    private static readonly Color FillerColor = new("#8a7a3f");
    private static readonly Color EntryColor = new("#5fd38d");
    private static readonly Color ExitColor = new("#f0a23b");
    private static readonly Color ChestColor = new("#e0b341");
    private static readonly Color EnemyColor = new("#d9534f");
    private static readonly Color ErrorColor = new("#ff5c5c");
    private static readonly Color StartColor = new("#5aa9ff");
    private static readonly Color TextColor = new("#e6edf5");
    private static readonly Color MutedColor = new("#7f90a8");

    private LevelLayout? _layout;

    public void SetLayout(LevelLayout? layout)
    {
        _layout = layout;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Font font = GetThemeDefaultFont();
        DrawRect(new Rect2(Vector2.Zero, Size), Background);
        if (_layout == null || _layout.Width <= 0)
        {
            DrawString(font, new Vector2(0, Size.Y / 2), "No level to show yet. Add a slot with a valid segment.", HorizontalAlignment.Center, Size.X, 15, MutedColor);
            return;
        }

        var layout = _layout;
        float cell = Mathf.Min(32f, (Size.X - 24f) / layout.Width);
        cell = Mathf.Min(cell, (Size.Y - 34f) / layout.BandHeight);
        cell = Mathf.Max(cell, 3f);
        float gridWidth = cell * layout.Width;
        float gridHeight = cell * layout.BandHeight;
        float ox = (Size.X - gridWidth) / 2f;
        float oy = (Size.Y - gridHeight) / 2f + 6f;

        for (int x = 0; x < layout.Width; x++)
        {
            for (int y = 0; y < layout.BandHeight; y++)
            {
                var tile = layout.Tiles[x, y];
                Rect2 cellRect = new(ox + x * cell, oy + y * cell, cell, cell);
                DrawRect(cellRect, EmptyColor);
                if (tile.IsEmpty) continue;

                bool filler = IsFillerCell(layout, x);
                Color baseColor = tile.IsFloor ? (filler ? FillerColor : FloorColor) : WallColor;
                DrawRect(cellRect, baseColor);
                int layers = Mathf.Min(tile.Height, 5);
                for (int layer = 1; layer <= layers; layer++)
                {
                    float inset = layer * Mathf.Max(1f, cell * 0.08f);
                    Rect2 block = cellRect.Grow(-inset);
                    if (block.Size.X <= 1f || block.Size.Y <= 1f) break;
                    DrawRect(block, baseColor.Lightened(0.12f * layer));
                }
                if (tile.Height > 0 && cell >= 14f)
                {
                    DrawString(font, new Vector2(cellRect.Position.X, cellRect.Position.Y + Mathf.Min(cell - 2f, 13f)), tile.Height.ToString(), HorizontalAlignment.Center, cell, Mathf.Min(11, (int)cell - 3), TextColor);
                }
            }
        }

        DrawSeamBars(layout, ox, oy, cell);
        DrawSegmentErrors(layout, ox, oy, cell, font);
        DrawMarkers(layout, ox, oy, cell, font);
        DrawStart(layout, ox, oy, cell);

        Rect2 frame = new(ox, oy, gridWidth, gridHeight);
        DrawRect(frame, new Color("#2c3a52"), false, 1f);
    }

    private static bool IsFillerCell(LevelLayout layout, int x)
    {
        foreach (var filler in layout.Fillers)
        {
            if (x >= filler.StartX && x < filler.StartX + filler.Width) return true;
        }
        return false;
    }

    private void DrawSeamBars(LevelLayout layout, float ox, float oy, float cell)
    {
        float barWidth = Mathf.Max(2f, cell * 0.16f);
        foreach (var segment in layout.Segments)
        {
            foreach (int localRow in segment.Def.EntryRows.Distinct())
            {
                int row = localRow + segment.Shift;
                if (row < 0 || row >= layout.BandHeight) continue;
                float x = ox + segment.StartX * cell;
                DrawRect(new Rect2(x, oy + row * cell + 1, barWidth, cell - 2), EntryColor);
            }
            foreach (int localRow in segment.Def.ExitRows.Distinct())
            {
                int row = localRow + segment.Shift;
                if (row < 0 || row >= layout.BandHeight) continue;
                float x = ox + segment.EndX * cell - barWidth;
                DrawRect(new Rect2(x, oy + row * cell + 1, barWidth, cell - 2), ExitColor);
            }
        }
    }

    private void DrawSegmentErrors(LevelLayout layout, float ox, float oy, float cell, Font font)
    {
        foreach (var segment in layout.Segments)
        {
            string slotPrefix = $"Slot {segment.SlotIndex + 1}";
            bool hasError = layout.Errors.Any(e => e.StartsWith(slotPrefix + ":") || e.StartsWith(slotPrefix + " "));
            if (!hasError) continue;
            Rect2 rect = new(ox + segment.StartX * cell, oy + 1, segment.Width * cell, layout.BandHeight * cell - 2);
            DrawRect(rect.Grow(-1), ErrorColor, false, 2f);
            if (cell >= 10f)
            {
                DrawString(font, new Vector2(rect.Position.X + 3, rect.Position.Y + 13), $"Slot {segment.SlotIndex + 1}", HorizontalAlignment.Left, -1, 10, ErrorColor);
            }
        }
    }

    private void DrawMarkers(LevelLayout layout, float ox, float oy, float cell, Font font)
    {
        foreach (var marker in layout.Markers)
        {
            if (marker.X < 0 || marker.X >= layout.Width || marker.Y < 0 || marker.Y >= layout.BandHeight) continue;
            Rect2 rect = new(ox + marker.X * cell, oy + marker.Y * cell, cell, cell);
            Color color = marker.Kind == MarkerKinds.Chest ? ChestColor : EnemyColor;
            DrawRect(rect.Grow(-1), new Color(color.R, color.G, color.B, 0.55f));
            DrawRect(rect.Grow(-1), color, false, 1.5f);
            if (cell >= 8f)
            {
                string letter = marker.Kind.Length > 0 ? marker.Kind[..1].ToUpperInvariant() : "?";
                DrawString(font, new Vector2(rect.Position.X, rect.Position.Y + rect.Size.Y / 2 + Mathf.Min(4f, cell * 0.25f)), letter, HorizontalAlignment.Center, rect.Size.X, Mathf.Clamp((int)cell - 3, 6, 14), TextColor);
            }
        }
    }

    private void DrawStart(LevelLayout layout, float ox, float oy, float cell)
    {
        if (layout.StartX < 0 || layout.StartX >= layout.Width || layout.StartY < 0 || layout.StartY >= layout.BandHeight) return;
        float radius = Mathf.Max(2f, cell * 0.22f);
        Vector2 center = new(ox + (layout.StartX + 0.5f) * cell, oy + (layout.StartY + 0.5f) * cell);
        DrawCircle(center, radius, StartColor);
    }
}
