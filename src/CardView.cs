using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>Draws a readable card face: name, art, effect icons, and numbers.</summary>
public partial class CardView : Control
{
    public CardDef Def { get; private set; } = null!;
    public bool Compact { get; private set; }
    public bool Selected { get; set; }

    public event System.Action<CardView>? Hovered;
    public event System.Action<CardView>? Unhovered;
    public event System.Action<CardView>? Clicked;

    private CardText _text = null!;
    private Color _rarityColor = Colors.Gray;

    public static readonly Vector2 FullSize = new(108, 164);
    public static readonly Vector2 CompactSize = new(142, 84);

    public CardView()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += () => Hovered?.Invoke(this);
        MouseExited += () => Unhovered?.Invoke(this);
    }

    public void Setup(CardDef def, CardText text, bool compact)
    {
        Def = def;
        _text = text;
        Compact = compact;
        _rarityColor = IconLibrary.RarityColor(def.Rarity);
        CustomMinimumSize = compact ? CompactSize : FullSize;
        Size = compact ? CompactSize : FullSize;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed)
        {
            Clicked?.Invoke(this);
            AcceptEvent();
        }
    }

    public override void _Draw()
    {
        if (Def == null) return;
        var rect = new Rect2(Vector2.Zero, Size);
        float w = Size.X;
        float h = Size.Y;

        // Background and rarity border.
        DrawRect(rect, new Color("#1b2230"));
        DrawRect(new Rect2(0, 0, w, 4), _rarityColor);
        DrawRect(new Rect2(0, 0, w, 1), _rarityColor);
        DrawRect(new Rect2(0, h - 1, w, 1), _rarityColor);
        DrawRect(new Rect2(0, 0, 1, h), _rarityColor);
        DrawRect(new Rect2(w - 1, 0, 1, h), _rarityColor);
        if (Selected) DrawRect(new Rect2(3, 7, w - 6, h - 10), new Color("#e0b341"), false, 2f);

        var font = ThemeDB.FallbackFont;
        string name = _text.Name(Def);

        // Art tile in an accent color derived from the card art.
        Color accent = ArtAccent(Def.Art);

        if (Compact)
        {
            // Compact slot face: art on the left, name and short steps on the right.
            var artRect = new Rect2(7, 9, 22, 22);
            DrawRect(artRect, accent.Darkened(0.45f));
            DrawTextureRect(IconLibrary.Get(Def.Art), artRect.Grow(-3), false, Colors.White);
            DrawFittedName(font, name, 34, 21, w - 40, 12, 10, HorizontalAlignment.Left, new Color("#f2f5f9"));
            float y = 37;
            foreach (var step in Def.Steps)
            {
                if (y > h - 6) break;
                var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement));
                DrawTextureRect(icon, new Rect2(7, y - 10, 13, 13), false, Colors.White);
                DrawString(font, new Vector2(24, y), Fit(_text.ShortStep(step), font, 10, w - 30), HorizontalAlignment.Left, w - 30, 10, new Color("#cfd8e3"));
                y += 15;
            }
            // Target line for utility cards without damage steps is on the tooltip.
            if (Def.Steps.Count == 0)
                DrawString(font, new Vector2(34, 38), _text.TargetLine(Def), HorizontalAlignment.Left, w - 40, 9, new Color("#9aa7b8"));
            return;
        }

        // Full hand / pile / reward face.
        DrawFittedName(font, name, 4, 20, w - 8, 12, 9, HorizontalAlignment.Center, new Color("#f2f5f9"));

        var art = new Rect2(w / 2 - 25, 27, 50, 50);
        DrawRect(art, accent.Darkened(0.5f));
        DrawRect(new Rect2(art.Position.X, art.Position.Y, art.Size.X, 2), accent);
        DrawRect(new Rect2(art.Position.X, art.Position.Y + art.Size.Y - 2, art.Size.X, 2), accent);
        DrawTextureRect(IconLibrary.Get(Def.Art), art.Grow(-8), false, Colors.White);

        float sy = 95;
        foreach (var step in Def.Steps)
        {
            if (sy > h - 8) break;
            var icon = IconLibrary.Get(IconLibrary.ForStep(step.Type, Def.TargetRule, step.Enhancement));
            DrawTextureRect(icon, new Rect2(7, sy - 11, 14, 14), false, Colors.White);
            DrawString(font, new Vector2(24, sy), Fit(_text.ShortStep(step), font, 10, w - 29), HorizontalAlignment.Left, w - 29, 10, new Color("#dbe3ed"));
            sy += 17;
        }
        if (sy > h - 8)
            DrawString(font, new Vector2(5, h - 6), "...", HorizontalAlignment.Right, w - 10, 10, new Color("#9aa7b8"));
    }

    private void DrawFittedName(Font font, string name, float x, float y, float width, int preferred, int minimum, HorizontalAlignment align, Color color)
    {
        int size = preferred;
        while (size > minimum && font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X > width)
            size--;
        DrawString(font, new Vector2(x, y), Fit(name, font, size, width), align, width, size, color);
    }

    private static string Fit(string text, Font font, int size, float width)
    {
        if (width <= 10) return text;
        if (font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X <= width) return text;
        string t = text;
        while (t.Length > 1 && font.GetStringSize(t + "...", HorizontalAlignment.Left, -1, size).X > width)
            t = t[..^1];
        return t + "...";
    }

    private static Color ArtAccent(string art)
    {
        return art switch
        {
            "damage" => new Color("#d9534f"),
            "cleave" => new Color("#e07b39"),
            "move" => new Color("#3f8fd1"),
            "heal" => new Color("#3fae6d"),
            "corpse" => new Color("#8e8a9e"),
            "fire" => new Color("#e0602f"),
            "shock" => new Color("#d6b23a"),
            "retrigger" => new Color("#8c6ad6"),
            "draw" => new Color("#3f8fd1"),
            _ => new Color("#4f6b8f")
        };
    }
}
