using Godot;

namespace Cardomancer.Game;

/// <summary>A torn parchment sheet used as panel for overlays. Children are laid out inside the ink rule.</summary>
public partial class NachtritPanel : PanelContainer
{
    public Color Paper { get; set; } = Nachtrit.Parchment;
    public int Seed { get; set; } = 7;
    public float Inset { get; set; } = 12f;

    public NachtritPanel()
    {
        var empty = new StyleBoxEmpty
        {
            ContentMarginLeft = 30f,
            ContentMarginRight = 30f,
            ContentMarginTop = 26f,
            ContentMarginBottom = 26f
        };
        AddThemeStyleboxOverride("panel", empty);
    }

    public override void _Draw()
    {
        if (Size.X <= 0f || Size.Y <= 0f) return;
        Nachtrit.DrawTornPage(this, new Rect2(Vector2.Zero, Size), Paper, Nachtrit.Ink, Seed, Inset);
        Nachtrit.DrawPin(this, new Vector2(22f, 20f), 5.5f, Seed + 1);
        Nachtrit.DrawPin(this, new Vector2(Size.X - 22f, 20f), 5.5f, Seed + 2);
    }
}
