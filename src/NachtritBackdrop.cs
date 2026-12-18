using Godot;

namespace Cardomancer.Game;

/// <summary>Midnight board backdrop: the lower hand panel, hatched night wood and the inked divider band.</summary>
public partial class NachtritBackdrop : Control
{
    public NachtritBackdrop()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var full = new Rect2(Vector2.Zero, Size);
        DrawRect(full, Nachtrit.MidnightLow);

        // Lower hand panel: deep night wood with vertical engraving and a faint lantern pool.
        var lower = new Rect2(0f, 414f, Size.X, Size.Y - 414f);
        DrawRect(lower, Nachtrit.NightPanel);
        DrawCircle(new Vector2(320f, 640f), 260f, new Color(0.95f, 0.82f, 0.55f, 0.035f));
        DrawCircle(new Vector2(760f, 640f), 210f, new Color(0.95f, 0.82f, 0.55f, 0.028f));
        Nachtrit.HatchRectVertical(this, lower, Nachtrit.WithAlpha(Nachtrit.MidnightHigh, 0.35f), 22f, 1f);
        for (int i = 0; i < 26; i++)
        {
            float x = Nachtrit.Hash(i * 17 + 3) * Size.X;
            float y = 430f + Nachtrit.Hash(i * 31 + 5) * 270f;
            Nachtrit.DrawStar(this, new Vector2(x, y), 1.2f + Nachtrit.Hash(i) * 1.4f, Nachtrit.WithAlpha(Nachtrit.Starlight, 0.16f));
        }

        // Inked divider beam between the night sky and the hand.
        var beam = new[]
        {
            new Vector2(0f, 408f), new Vector2(Size.X, 407f), new Vector2(Size.X, 418f), new Vector2(0f, 419f)
        };
        DrawColoredPolygon(beam, Nachtrit.Ink);
        DrawLine(new Vector2(0f, 408.5f), new Vector2(Size.X, 407.5f), Nachtrit.ParchmentDark, 1.4f, true);
        DrawLine(new Vector2(6f, 418.5f), new Vector2(Size.X - 6f, 417.5f), Nachtrit.SealRed, 1.6f, true);

        // Engraved corner flourishes on the lower panel.
        DrawCornerFlourish(new Vector2(10f, 428f), 1f);
        DrawCornerFlourish(new Vector2(Size.X - 10f, 428f), -1f);
    }

    private void DrawCornerFlourish(Vector2 origin, float dir)
    {
        Color ink = Nachtrit.WithAlpha(Nachtrit.ParchmentDark, 0.55f);
        DrawPolyline(new[]
        {
            origin, origin + new Vector2(22f * dir, 0f), origin + new Vector2(30f * dir, 6f),
            origin + new Vector2(34f * dir, 0f), origin + new Vector2(40f * dir, 6f)
        }, ink, 1.8f, true);
        DrawCircle(origin + new Vector2(22f * dir, 0f), 2.2f, Nachtrit.SealRed);
    }
}
