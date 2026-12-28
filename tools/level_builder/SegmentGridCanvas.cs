using Cardomancer.Core;
using Godot;

namespace Cardomancer.Tools;

/// <summary>Editable top-down drawing of one segment. It only draws and reports clicked cells.</summary>
public partial class SegmentGridCanvas : Control
{
    private const int CellSize = 54;
    private const int LeftMargin = 36;
    private const int TopMargin = 42;
    private const int RightPad = 10;
    private const int BottomPad = 10;

    private static readonly Color GridBackground = new("#0b1018");
    private static readonly Color EmptyFill = new("#101722");
    private static readonly Color EmptyBorder = new("#1d2838");
    private static readonly Color FloorFill = new("#35536b");
    private static readonly Color WallFill = new("#6b778b");
    private static readonly Color CellBorder = new("#0a0e15");
    private static readonly Color TextColor = new("#e6edf5");
    private static readonly Color MutedColor = new("#9aa7b8");
    private static readonly Color EntryColor = new("#5fd38d");
    private static readonly Color ExitColor = new("#f0a23b");
    private static readonly Color EnemyMarker = new("#d9534f");
    private static readonly Color ChestMarker = new("#e0b341");

    public Tile[][] Tiles { get; private set; } = System.Array.Empty<Tile[]>();
    public int BandHeight { get; private set; } = 6;
    public System.Collections.Generic.List<MarkerDef> Markers { get; private set; } = new();
    public int[] EntryRows { get; private set; } = System.Array.Empty<int>();
    public int[] ExitRows { get; private set; } = System.Array.Empty<int>();
    public string ShiftInfo { get; private set; } = "";
    public bool RowMode { get; set; }

    public Action<int, int, int>? CellPainted;

    private bool _painting;
    private int _button = 1;
    private (int x, int y) _lastCell = (-1, -1);

    public void Refresh(Tile[][] tiles, System.Collections.Generic.List<MarkerDef> markers, int[] entryRows, int[] exitRows, int bandHeight, string shiftInfo)
    {
        Tiles = tiles;
        Markers = markers;
        EntryRows = entryRows;
        ExitRows = exitRows;
        BandHeight = bandHeight;
        ShiftInfo = shiftInfo;
        int width = System.Math.Max(1, tiles.Length);
        CustomMinimumSize = new Vector2(LeftMargin + width * CellSize + RightPad, TopMargin + BandHeight * CellSize + BottomPad);
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseButton)
        {
            if (mouseButton.ButtonIndex is MouseButton.Left or MouseButton.Right)
            {
                if (mouseButton.Pressed)
                {
                    _painting = true;
                    _button = (int)mouseButton.ButtonIndex;
                    _lastCell = (-1, -1);
                    TryPaint(mouseButton.Position);
                }
                else
                {
                    _painting = false;
                    _lastCell = (-1, -1);
                }
                AcceptEvent();
            }
        }
        else if (@event is InputEventMouseMotion motion && _painting)
        {
            if (motion.ButtonMask == 0)
            {
                _painting = false;
                _lastCell = (-1, -1);
            }
            else
            {
                TryPaint(motion.Position);
            }
            AcceptEvent();
        }
    }

    private void TryPaint(Vector2 position)
    {
        var (x, y) = CellAt(position);
        if (x < 0) return;
        if (RowMode && _lastCell.y == y) return;
        if (!RowMode && _lastCell == (x, y)) return;
        _lastCell = (x, y);
        CellPainted?.Invoke(x, y, _button);
    }

    private (int x, int y) CellAt(Vector2 position)
    {
        float gx = position.X - LeftMargin;
        float gy = position.Y - TopMargin;
        if (gx < 0 || gy < 0) return (-1, -1);
        int x = (int)(gx / CellSize);
        int y = (int)(gy / CellSize);
        if (x >= Tiles.Length || y >= BandHeight) return (-1, -1);
        return (x, y);
    }

    public override void _Draw()
    {
        Font font = GetThemeDefaultFont();
        DrawRect(new Rect2(Vector2.Zero, Size), GridBackground);

        DrawString(font, new Vector2(LeftMargin, 18), $"Visible depth rows 0..{BandHeight - 1} (top to bottom)  |  {ShiftInfo}", HorizontalAlignment.Left, -1, 12, MutedColor);
        for (int x = 0; x < Tiles.Length; x++)
        {
            DrawString(font, new Vector2(LeftMargin + x * CellSize, TopMargin - 6), x.ToString(), HorizontalAlignment.Center, CellSize, 10, MutedColor);
        }
        for (int y = 0; y < BandHeight; y++)
        {
            DrawString(font, new Vector2(2, TopMargin + y * CellSize + CellSize / 2 + 4), y.ToString(), HorizontalAlignment.Center, LeftMargin - 6, 12, MutedColor);
        }

        for (int x = 0; x < Tiles.Length; x++)
        {
            for (int y = 0; y < BandHeight; y++)
            {
                DrawCell(font, x, y);
            }
        }

        DrawSeamMarks(font);
        DrawMarkers(font);
    }

    private void DrawCell(Font font, int x, int y)
    {
        Rect2 cell = new(LeftMargin + x * CellSize, TopMargin + y * CellSize, CellSize, CellSize);
        DrawRect(cell, CellBorder);
        Rect2 inner = cell.Grow(-2);
        Tile tile = Tiles[x][y];
        if (tile.IsEmpty)
        {
            DrawRect(inner, EmptyFill);
            DrawRect(inner, EmptyBorder, false, 1f);
            DrawString(font, new Vector2(inner.Position.X, inner.Position.Y + inner.Size.Y / 2 + 4), "empty", HorizontalAlignment.Center, inner.Size.X, 9, new Color("#3a4a60"));
            return;
        }

        Color baseColor = tile.IsFloor ? FloorFill : WallFill;
        DrawRect(inner, baseColor);
        if (tile.IsWall)
        {
            Color brick = new("#596579");
            float midX = inner.Position.X + inner.Size.X / 2;
            float midY = inner.Position.Y + inner.Size.Y / 2;
            DrawLine(new Vector2(inner.Position.X, midY), new Vector2(inner.End.X, midY), brick, 1f);
            DrawLine(new Vector2(midX, inner.Position.Y), new Vector2(midX, midY), brick, 1f);
            DrawLine(new Vector2(inner.Position.X + inner.Size.X / 4, midY), new Vector2(inner.Position.X + inner.Size.X / 4, inner.End.Y), brick, 1f);
            DrawLine(new Vector2(inner.Position.X + inner.Size.X * 3 / 4, midY), new Vector2(inner.Position.X + inner.Size.X * 3 / 4, inner.End.Y), brick, 1f);
        }

        int layers = System.Math.Min(tile.Height, 6);
        for (int layer = 1; layer <= layers; layer++)
        {
            Rect2 block = cell.Grow(-2 - layer * 2);
            if (block.Size.X <= 4 || block.Size.Y <= 4) break;
            Color blockColor = baseColor.Lightened(0.10f * layer + 0.05f);
            DrawRect(block, blockColor);
            DrawRect(block, CellBorder, false, 1f);
        }

        if (tile.Height > 0)
        {
            var badge = new Rect2(cell.End.X - 20, cell.Position.Y + 3, 17, 14);
            DrawRect(badge, new Color(0.03f, 0.05f, 0.08f, 0.85f));
            DrawString(font, new Vector2(badge.Position.X, badge.Position.Y + 11), tile.Height.ToString(), HorizontalAlignment.Center, badge.Size.X, 10, TextColor);
        }
    }

    private void DrawSeamMarks(Font font)
    {
        if (Tiles.Length == 0) return;
        for (int y = 0; y < BandHeight; y++)
        {
            float rowY = TopMargin + y * CellSize;
            if (EntryRows.Contains(y))
            {
                DrawRect(new Rect2(LeftMargin + 3, rowY + 3, 6, CellSize - 6), EntryColor);
                DrawString(font, new Vector2(LeftMargin + 11, rowY + CellSize - 7), "IN", HorizontalAlignment.Left, 26, 9, EntryColor);
            }
            if (ExitRows.Contains(y))
            {
                float right = LeftMargin + Tiles.Length * CellSize;
                DrawRect(new Rect2(right - 9, rowY + 3, 6, CellSize - 6), ExitColor);
                DrawString(font, new Vector2(right - 37, rowY + CellSize - 7), "OUT", HorizontalAlignment.Right, 26, 9, ExitColor);
            }
        }
    }

    private void DrawMarkers(Font font)
    {
        foreach (var marker in Markers)
        {
            if (marker.X < 0 || marker.X >= Tiles.Length || marker.Y < 0 || marker.Y >= BandHeight) continue;
            Rect2 inner = new Rect2(LeftMargin + marker.X * CellSize, TopMargin + marker.Y * CellSize, CellSize, CellSize).Grow(-5);
            Color color = marker.Kind == MarkerKinds.Chest ? ChestMarker : EnemyMarker;
            DrawRect(inner, new Color(color.R, color.G, color.B, 0.30f));
            DrawRect(inner, color, false, 2f);
            var textRect = new Rect2(inner.Position.X + 1, inner.End.Y - 16, inner.Size.X - 2, 14);
            DrawRect(textRect, new Color(0.03f, 0.05f, 0.08f, 0.78f));
            DrawString(font, new Vector2(textRect.Position.X, textRect.Position.Y + 11), marker.Kind, HorizontalAlignment.Center, textRect.Size.X, 9, TextColor);
        }
    }
}
