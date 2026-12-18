using Godot;

namespace Cardomancer.Game;

/// <summary>Woodcut title emblem for the start page: a buck skull with antlers under a pale moon, flanked by flying bucks.</summary>
public partial class WoodcutEmblem : Control
{
    public WoodcutEmblem()
    {
        CustomMinimumSize = new Vector2(0f, 132f);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        float cx = Size.X * 0.5f;
        float cy = Size.Y * 0.56f;

        // Pale moon disc behind the skull.
        DrawCircle(new Vector2(cx, cy - 4f), 48f, Nachtrit.WithAlpha(Nachtrit.Moon, 0.16f));
        DrawCircle(new Vector2(cx, cy - 4f), 40f, Nachtrit.WithAlpha(Nachtrit.Moon, 0.32f));
        DrawArc(new Vector2(cx, cy - 4f), 50f, 0f, Mathf.Tau, 40, Nachtrit.WithAlpha(Nachtrit.Ink, 0.75f), 1.6f, true);
        Nachtrit.HatchCircle(this, new Vector2(cx, cy - 4f), 39f, Nachtrit.WithAlpha(Nachtrit.Ink, 0.18f), 6f, 1f);

        // Flying bucks on both sides, leaping toward the skull.
        Nachtrit.DrawFlyingBuck(this, new Vector2(cx - 128f, cy + 4f), 1.25f, Nachtrit.Ink, facingRight: true);
        Nachtrit.DrawFlyingBuck(this, new Vector2(cx + 128f, cy - 6f), 1.1f, Nachtrit.SealRed, facingRight: false);
        Nachtrit.DrawCrow(this, new Vector2(cx - 196f, cy - 26f), 10f, Nachtrit.Ink);
        Nachtrit.DrawCrow(this, new Vector2(cx + 196f, cy + 26f), 9f, Nachtrit.Ink);
        Nachtrit.DrawStar(this, new Vector2(cx - 78f, cy - 38f), 5f, Nachtrit.SealRed);
        Nachtrit.DrawStar(this, new Vector2(cx + 78f, cy + 32f), 4f, Nachtrit.Ink);

        // The buck skull itself, inked dark with a vermilion seal circle behind it.
        Nachtrit.DrawInkBlot(this, new Vector2(cx, cy), 27f, Nachtrit.SealRed, 5);
        Nachtrit.DrawBuckSkull(this, new Vector2(cx, cy + 2f), 1.34f, Nachtrit.Bone, Nachtrit.Ink);
    }
}
