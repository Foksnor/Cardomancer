using Godot;

namespace Cardomancer.Game;

/// <summary>Hand-printed button: rough borders, ink and vermilion fills, parchment text.</summary>
public partial class NachtritButton : Button
{
    public enum Look { Seal, Parchment, Pile }

    public Look Kind { get; set; } = Look.Parchment;

    public NachtritButton()
    {
        MouseDefaultCursorShape = CursorShape.PointingHand;
        foreach (string state in new[] { "normal", "hover", "pressed", "disabled", "focus" })
            AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        foreach (string color in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_disabled_color", "font_hover_pressed_color" })
            AddThemeColorOverride(color, Colors.Transparent);
        AddThemeFontOverride("font", Nachtrit.BodyBold);
        AddThemeFontSizeOverride("font_size", 15);
        MouseEntered += QueueRedraw;
        MouseExited += QueueRedraw;
        ButtonDown += QueueRedraw;
        ButtonUp += QueueRedraw;
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
    }

    public override void _Draw()
    {
        if (Size.X <= 0f || Size.Y <= 0f) return;
        var rect = new Rect2(Vector2.Zero, Size);
        bool disabled = Disabled;
        bool hover = !disabled && IsHovered();
        bool down = !disabled && ButtonPressed;
        int seed = (int)(GetInstanceId() & 0xFFFF);

        switch (Kind)
        {
            case Look.Seal:
                DrawSealButton(rect, disabled, hover, down, seed);
                break;
            case Look.Pile:
                DrawPileButton(rect, disabled, hover, seed);
                break;
            default:
                DrawParchmentButton(rect, disabled, hover, down, seed);
                break;
        }

        DrawLabel(rect, disabled, hover);
    }

    private void DrawSealButton(Rect2 rect, bool disabled, bool hover, bool down, int seed)
    {
        Rect2 r = down ? rect.Grow(-1.5f) : rect;
        Color fill = disabled ? new Color("#2a2a30") : down ? Nachtrit.SealRedDark : hover ? Nachtrit.SealRedBright : Nachtrit.SealRed;
        Color ink = disabled ? new Color("#4a4438") : Nachtrit.Ink;
        if (hover)
        {
            var glow = new Rect2(rect.Position - new Vector2(3f, 3f), rect.Size + new Vector2(6f, 6f));
            DrawColoredPolygon(Nachtrit.RoughRect(glow, seed + 3, 2f, 22f), Nachtrit.WithAlpha(Nachtrit.Bone, 0.25f));
        }
        Nachtrit.DrawRoughRect(this, r, fill, Nachtrit.Ink, 3f, seed, 1.8f, 20f);
        Nachtrit.DrawRoughRect(this, r.Grow(-5f), Colors.Transparent, Nachtrit.WithAlpha(Nachtrit.Bone, disabled ? 0.2f : 0.55f), 1.2f, seed + 17, 1.2f, 20f);
        // Engraving hatch on the top and bottom edges.
        Nachtrit.HatchRect(this, new Rect2(r.Position.X + 8f, r.Position.Y + 6f, r.Size.X - 16f, 6f), Nachtrit.WithAlpha(ink, 0.28f), 3f, 1f, seed);
        Nachtrit.HatchRect(this, new Rect2(r.Position.X + 8f, r.End.Y - 12f, r.Size.X - 16f, 6f), Nachtrit.WithAlpha(ink, 0.28f), 3f, 1f, seed + 9);
    }

    private void DrawParchmentButton(Rect2 rect, bool disabled, bool hover, bool down, int seed)
    {
        Rect2 r = down ? rect.Grow(-1.5f) : rect;
        Color paper = disabled ? new Color("#3a3a3c") : down ? Nachtrit.ParchmentDark : hover ? Nachtrit.ParchmentLight : Nachtrit.Parchment;
        Color ink = disabled ? new Color("#68604e") : Nachtrit.Ink;
        if (hover)
            DrawColoredPolygon(Nachtrit.RoughRect(rect.Grow(2.5f), seed + 3, 2f, 22f), Nachtrit.WithAlpha(Nachtrit.SealRed, 0.55f));
        Nachtrit.DrawRoughRect(this, r, paper, Nachtrit.Ink, 2.6f, seed, 1.6f, 18f);
        Nachtrit.DrawRoughRect(this, r.Grow(-4f), Colors.Transparent, Nachtrit.WithAlpha(ink, 0.55f), 1f, seed + 31, 1.1f, 18f);
        if (!disabled && hover)
            DrawLine(new Vector2(r.Position.X + 10f, r.End.Y - 7f), new Vector2(r.End.X - 10f, r.End.Y - 7f), Nachtrit.SealRed, 1.6f, true);
    }

    private void DrawPileButton(Rect2 rect, bool disabled, bool hover, int seed)
    {
        Color panel = disabled ? new Color("#10131c") : hover ? new Color("#1b2a44") : Nachtrit.NightPanelLight;
        Color ink = disabled ? new Color("#4c4a44") : Nachtrit.Ink;
        Color edge = disabled ? new Color("#343a48") : hover ? Nachtrit.SealRed : Nachtrit.ParchmentDark;
        Nachtrit.DrawRoughRect(this, rect, panel, edge, hover ? 2.2f : 1.6f, seed, 1.3f, 16f);

        // A little stack of hand-printed card backs with the buck seal.
        Vector2 cardSize = new(18f, rect.Size.Y - 8f);
        Vector2 first = new(rect.Position.X + 6f, rect.Position.Y + 5f);
        Color back = disabled ? new Color("#2b2d33") : Nachtrit.Parchment;
        Color mark = disabled ? new Color("#4a4438") : Nachtrit.SealRed;
        for (int i = 2; i >= 0; i--)
        {
            Rect2 card = new(first + new Vector2(i * 2.4f, -i * 1.2f), cardSize);
            DrawRect(card, i == 0 ? back : Nachtrit.ParchmentDark);
            DrawRect(card, Nachtrit.Ink, false, 1.3f);
            if (i == 0)
            {
                DrawCircle(card.Position + card.Size * new Vector2(0.5f, 0.38f), cardSize.X * 0.28f, mark);
                Nachtrit.DrawBuckSkull(this, card.Position + card.Size * new Vector2(0.5f, 0.42f), 0.14f, back, mark);
            }
        }
        DrawLine(new Vector2(rect.Position.X + 17f, rect.Position.Y + 4f), new Vector2(rect.Position.X + 17f, rect.End.Y - 4f), Nachtrit.WithAlpha(ink, 0.5f), 1f, true);
    }

    private void DrawLabel(Rect2 rect, bool disabled, bool hover)
    {
        if (string.IsNullOrEmpty(Text)) return;
        Font font = GetThemeFont("font");
        int size = GetThemeFontSize("font_size");
        bool seal = Kind == Look.Seal;
        Color color = disabled ? (seal ? new Color("#77706a") : new Color("#6a6354"))
            : seal ? Nachtrit.Bone
            : Kind == Look.Pile ? (hover ? Nachtrit.Bone : Nachtrit.Parchment)
            : Nachtrit.Ink;
        float textX = rect.Position.X;
        float textWidth = rect.Size.X;
        if (Kind == Look.Pile)
        {
            // Leave room for the card stack on the left.
            textX += 24f;
            textWidth -= 30f;
        }
        Vector2 measured = font.GetStringSize(Text, HorizontalAlignment.Left, -1, size);
        float baseline = rect.Position.Y + rect.Size.Y * 0.5f + (font.GetAscent(size) - font.GetDescent(size)) * 0.5f - 1f;
        if (Kind == Look.Seal && !disabled)
        {
            float x = textX + (textWidth - measured.X) * 0.5f;
            DrawString(font, new Vector2(x + 1.5f, baseline + 1.5f), Text, HorizontalAlignment.Left, -1, size, Nachtrit.WithAlpha(Nachtrit.Ink, 0.7f));
            DrawString(font, new Vector2(x, baseline), Text, HorizontalAlignment.Left, -1, size, color);
        }
        else
        {
            DrawString(font, new Vector2(textX, baseline), Text, HorizontalAlignment.Center, textWidth, size, color);
        }
    }
}
