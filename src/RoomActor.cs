using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>Woodcut actor figure on a board cell: Knevelaar with a lantern, a ghoul, or a corpse.</summary>
public partial class RoomActor : Control
{
    public const float Width = 220f;
    public const float Height = 190f;
    public const float AnchorX = 110f;
    public const float AnchorY = 158f;

    // Feet sit at local (AnchorX, AnchorY).
    public bool IsPlayer { get; private set; }
    public bool IsCorpse { get; private set; }
    public string ArtName { get; private set; } = "enemy";
    public string NameText { get; private set; } = "";
    public int Hp { get; set; } = 1;
    public int MaxHp { get; set; } = 1;
    public float PlateLift { get; set; }

    private float _flash;
    private Color _flashColor = Nachtrit.SealRed;
    public float FlashAmount
    {
        get => _flash;
        set { _flash = value; QueueRedraw(); }
    }
    public Color FlashColor
    {
        get => _flashColor;
        set { _flashColor = value; QueueRedraw(); }
    }

    public RoomActor()
    {
        CustomMinimumSize = new Vector2(Width, Height);
        Size = new Vector2(Width, Height);
        MouseFilter = MouseFilterEnum.Ignore;
        PivotOffset = new Vector2(AnchorX, AnchorY);
    }

    public void Configure(ActorState actor, string nameText)
    {
        IsPlayer = actor.Kind == ActorKinds.Player;
        IsCorpse = false;
        ArtName = actor.NameKey.Contains("carrion") ? "carrion_ghoul" : actor.Art;
        NameText = nameText;
        Hp = actor.Hp;
        MaxHp = actor.MaxHp;
        QueueRedraw();
    }

    public void ConfigureCorpse(CorpseState corpse, string nameText)
    {
        IsPlayer = false;
        IsCorpse = true;
        ArtName = "corpse";
        NameText = nameText;
        Hp = corpse.Hp;
        MaxHp = corpse.MaxHp;
        QueueRedraw();
    }

    public void UpdateHp(int hp, int maxHp)
    {
        Hp = hp;
        MaxHp = maxHp;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (IsCorpse)
        {
            DrawCorpse();
            DrawPlate();
            return;
        }
        if (IsPlayer) DrawKnevelaar();
        else if (ArtName == "carrion_ghoul") DrawCarrionGhoul();
        else DrawGhoul();
        DrawPlate();

        if (_flash > 0.01f)
        {
            // A woodcut block of vermilion over the figure for hit / heal flashes.
            var rect = new Rect2(AnchorX - 46f, AnchorY - 108f, 92f, 112f);
            DrawColoredPolygon(Nachtrit.RoughRect(rect, 5, 4f, 18f), Nachtrit.WithAlpha(_flashColor, _flash * 0.45f));
        }
    }

    // ------------------------------------------------------------------ figures

    private void DrawKnevelaar()
    {
        float x = AnchorX, y = AnchorY;
        Color ink = Nachtrit.Ink;
        Color coat = Nachtrit.Parchment;
        Color coatShade = Nachtrit.ParchmentDark;

        // Ground shadow.
        DrawEllipse(new Vector2(x + 2f, y + 2f), 34f, 8f, WithA(Nachtrit.Ink, 0.55f));

        // Legs and boots (mid-stride toward the right).
        DrawColoredPolygon(new[] { new Vector2(x - 10f, y - 34f), new Vector2(x + 4f, y - 34f), new Vector2(x + 2f, y - 6f), new Vector2(x - 12f, y - 6f) }, ink);
        DrawColoredPolygon(new[] { new Vector2(x + 4f, y - 34f), new Vector2(x + 16f, y - 34f), new Vector2(x + 24f, y - 8f), new Vector2(x + 10f, y - 8f) }, ink);
        DrawColoredPolygon(new[] { new Vector2(x - 18f, y - 6f), new Vector2(x + 4f, y - 6f), new Vector2(x + 6f, y), new Vector2(x - 20f, y) }, ink);
        DrawColoredPolygon(new[] { new Vector2(x + 8f, y - 8f), new Vector2(x + 26f, y - 8f), new Vector2(x + 34f, y - 2f), new Vector2(x + 10f, y - 1f) }, ink);

        // Long coat, flaring behind to the left.
        var coatPts = new[]
        {
            new Vector2(x - 14f, y - 88f), new Vector2(x + 14f, y - 88f), new Vector2(x + 18f, y - 52f),
            new Vector2(x + 12f, y - 26f), new Vector2(x - 30f, y - 20f), new Vector2(x - 22f, y - 52f)
        };
        DrawColoredPolygon(coatPts, coat);
        DrawOutline(coatPts, ink, 2.6f);
        DrawColoredPolygon(new[] { new Vector2(x - 22f, y - 52f), new Vector2(x - 30f, y - 20f), new Vector2(x - 8f, y - 24f), new Vector2(x - 4f, y - 50f) }, coatShade);
        for (int i = 0; i < 5; i++)
            DrawLine(new Vector2(x - 16f + i * 6f, y - 80f), new Vector2(x - 20f + i * 7f, y - 30f), WithA(ink, 0.5f), 1.2f, true);

        // Vermilion sash and belt.
        DrawColoredPolygon(new[] { new Vector2(x - 12f, y - 58f), new Vector2(x + 14f, y - 60f), new Vector2(x + 16f, y - 52f), new Vector2(x - 14f, y - 50f) }, Nachtrit.SealRed);
        DrawLine(new Vector2(x - 14f, y - 52f), new Vector2(x - 24f, y - 34f), Nachtrit.SealRed, 3f, true);

        // Arm reaching forward with a lantern.
        DrawLine(new Vector2(x + 12f, y - 80f), new Vector2(x + 30f, y - 64f), ink, 6f, true);
        DrawLine(new Vector2(x + 30f, y - 64f), new Vector2(x + 42f, y - 60f), ink, 5f, true);
        DrawLine(new Vector2(x + 42f, y - 60f), new Vector2(x + 42f, y - 52f), ink, 2f, true);
        // Lantern glow and cage.
        DrawCircle(new Vector2(x + 42f, y - 42f), 22f, WithA(Nachtrit.Moon, 0.14f));
        DrawCircle(new Vector2(x + 42f, y - 42f), 13f, WithA(Nachtrit.SealRedBright, 0.35f));
        DrawColoredPolygon(new[] { new Vector2(x + 36f, y - 52f), new Vector2(x + 48f, y - 52f), new Vector2(x + 51f, y - 32f), new Vector2(x + 33f, y - 32f) }, Nachtrit.Bone);
        DrawOutline(new[] { new Vector2(x + 36f, y - 52f), new Vector2(x + 48f, y - 52f), new Vector2(x + 51f, y - 32f), new Vector2(x + 33f, y - 32f) }, ink, 2.2f);
        DrawColoredPolygon(new[] { new Vector2(x + 42f, y - 49f), new Vector2(x + 46f, y - 41f), new Vector2(x + 42f, y - 35f), new Vector2(x + 38f, y - 41f) }, Nachtrit.SealRed);
        DrawLine(new Vector2(x + 42f, y - 52f), new Vector2(x + 42f, y - 57f), ink, 2f, true);

        // Head and wide-brimmed hat.
        DrawCircle(new Vector2(x + 4f, y - 98f), 11f, Nachtrit.Bone);
        DrawArc(new Vector2(x + 4f, y - 98f), 11f, 0f, Mathf.Tau, 20, ink, 2.4f, true);
        DrawLine(new Vector2(x + 11f, y - 98f), new Vector2(x + 16f, y - 95f), ink, 2f, true);
        DrawLine(new Vector2(x + 6f, y - 102f), new Vector2(x + 12f, y - 102f), ink, 2f, true);
        DrawColoredPolygon(new[] { new Vector2(x - 24f, y - 108f), new Vector2(x + 28f, y - 110f), new Vector2(x + 16f, y - 114f), new Vector2(x - 10f, y - 114f) }, ink);
        DrawColoredPolygon(new[] { new Vector2(x - 8f, y - 112f), new Vector2(x + 16f, y - 113f), new Vector2(x + 12f, y - 128f), new Vector2(x - 2f, y - 128f) }, ink);
        DrawLine(new Vector2(x - 7f, y - 113f), new Vector2(x + 15f, y - 114f), Nachtrit.SealRed, 2.4f, true);
        // Long feather.
        DrawLine(new Vector2(x - 4f, y - 118f), new Vector2(x - 22f, y - 134f), Nachtrit.SealRed, 2f, true);
        DrawLine(new Vector2(x - 12f, y - 125f), new Vector2(x - 20f, y - 122f), Nachtrit.SealRed, 1.4f, true);
    }

    private void DrawGhoul()
    {
        float x = AnchorX, y = AnchorY;
        Color ink = Nachtrit.Ink;
        Color flesh = new("#c9b995");
        Color shade = new("#9c8a68");
        DrawEllipse(new Vector2(x, y + 2f), 34f, 8f, WithA(Nachtrit.Ink, 0.55f));

        // Hunched legs.
        DrawColoredPolygon(new[] { new Vector2(x - 16f, y - 30f), new Vector2(x - 2f, y - 32f), new Vector2(x - 6f, y - 4f), new Vector2(x - 20f, y - 2f) }, ink);
        DrawColoredPolygon(new[] { new Vector2(x + 6f, y - 32f), new Vector2(x + 22f, y - 30f), new Vector2(x + 22f, y - 2f), new Vector2(x + 8f, y - 4f) }, ink);
        DrawColoredPolygon(new[] { new Vector2(x - 26f, y - 3f), new Vector2(x - 4f, y - 4f), new Vector2(x - 2f, y), new Vector2(x - 28f, y) }, ink);
        DrawColoredPolygon(new[] { new Vector2(x + 6f, y - 4f), new Vector2(x + 28f, y - 3f), new Vector2(x + 30f, y), new Vector2(x + 6f, y) }, ink);

        // Spiny hunched back, facing left toward Knevelaar.
        var body = new[]
        {
            new Vector2(x - 18f, y - 82f), new Vector2(x + 6f, y - 92f), new Vector2(x + 28f, y - 76f),
            new Vector2(x + 32f, y - 46f), new Vector2(x + 20f, y - 26f), new Vector2(x - 12f, y - 28f),
            new Vector2(x - 22f, y - 48f), new Vector2(x - 26f, y - 68f)
        };
        DrawColoredPolygon(body, flesh);
        DrawOutline(body, ink, 2.8f);
        DrawColoredPolygon(new[] { new Vector2(x + 12f, y - 86f), new Vector2(x + 28f, y - 76f), new Vector2(x + 32f, y - 46f), new Vector2(x + 14f, y - 52f) }, shade);
        // Spines along the back.
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = new(x + 2f + i * 8f, y - 92f + i * 6f);
            DrawColoredPolygon(new[] { a + new Vector2(-4f, 0f), a + new Vector2(5f, -11f), a + new Vector2(5f, 2f) }, ink);
        }
        // Rib hatch.
        for (int i = 0; i < 4; i++)
            DrawLine(new Vector2(x - 14f + i * 8f, y - 70f), new Vector2(x - 10f + i * 8f, y - 36f), WithA(ink, 0.55f), 1.3f, true);

        // Long clawed arms reaching left.
        DrawPolyline(new[] { new Vector2(x - 14f, y - 74f), new Vector2(x - 34f, y - 62f), new Vector2(x - 46f, y - 48f) }, ink, 6f, true);
        DrawPolyline(new[] { new Vector2(x - 46f, y - 48f), new Vector2(x - 55f, y - 54f) }, ink, 2f, true);
        DrawPolyline(new[] { new Vector2(x - 46f, y - 48f), new Vector2(x - 58f, y - 46f) }, ink, 2f, true);
        DrawPolyline(new[] { new Vector2(x - 46f, y - 48f), new Vector2(x - 54f, y - 38f) }, ink, 2f, true);
        DrawPolyline(new[] { new Vector2(x - 4f, y - 68f), new Vector2(x - 28f, y - 50f), new Vector2(x - 40f, y - 34f) }, ink, 5f, true);

        // Head with jaw and vermilion eyes.
        Vector2 head = new(x - 22f, y - 94f);
        DrawCircle(head, 15f, flesh);
        DrawArc(head, 15f, 0f, Mathf.Tau, 22, ink, 2.8f, true);
        DrawColoredPolygon(new[] { head + new Vector2(-16f, 2f), head + new Vector2(-2f, 8f), head + new Vector2(-8f, 17f), head + new Vector2(-19f, 9f) }, ink);
        DrawLine(head + new Vector2(-13f, 8f), head + new Vector2(-15f, 13f), Nachtrit.Bone, 1.6f, true);
        DrawLine(head + new Vector2(-9f, 9f), head + new Vector2(-11f, 14f), Nachtrit.Bone, 1.6f, true);
        DrawCircle(head + new Vector2(-9f, -3f), 2.6f, Nachtrit.SealRedBright);
        DrawCircle(head + new Vector2(0f, -5f), 2.2f, Nachtrit.SealRedBright);
        DrawLine(head + new Vector2(8f, -13f), head + new Vector2(16f, -20f), ink, 2.6f, true);
    }

    private void DrawCarrionGhoul()
    {
        float x = AnchorX, y = AnchorY;
        Color ink = Nachtrit.Ink;
        Color flesh = new("#b8ac8e");
        Color shade = new("#8b7d61");
        DrawEllipse(new Vector2(x, y + 2f), 38f, 8f, WithA(Nachtrit.Ink, 0.55f));

        // Ragged wing feathers rising from the back.
        for (int i = 0; i < 5; i++)
        {
            float fx = x + 4f + i * 7f;
            float fy = y - 86f - i * 7f;
            var feather = new[]
            {
                new Vector2(fx, y - 62f), new Vector2(fx + 10f, fy - 16f), new Vector2(fx + 18f - i, fy + 4f), new Vector2(fx + 6f, y - 70f)
            };
            DrawColoredPolygon(feather, i % 2 == 0 ? ink : shade);
            DrawOutline(feather, ink, 1.8f);
        }
        // Legs.
        DrawColoredPolygon(new[] { new Vector2(x - 14f, y - 30f), new Vector2(x, y - 32f), new Vector2(x - 2f, y - 3f), new Vector2(x - 16f, y - 2f) }, ink);
        DrawColoredPolygon(new[] { new Vector2(x + 8f, y - 32f), new Vector2(x + 22f, y - 30f), new Vector2(x + 22f, y - 2f), new Vector2(x + 8f, y - 3f) }, ink);
        // Body.
        var body = new[]
        {
            new Vector2(x - 16f, y - 80f), new Vector2(x + 8f, y - 88f), new Vector2(x + 28f, y - 72f),
            new Vector2(x + 30f, y - 44f), new Vector2(x + 18f, y - 26f), new Vector2(x - 12f, y - 28f),
            new Vector2(x - 24f, y - 50f), new Vector2(x - 26f, y - 68f)
        };
        DrawColoredPolygon(body, flesh);
        DrawOutline(body, ink, 2.8f);
        DrawColoredPolygon(new[] { new Vector2(x + 10f, y - 82f), new Vector2(x + 28f, y - 72f), new Vector2(x + 30f, y - 44f), new Vector2(x + 12f, y - 50f) }, shade);
        for (int i = 0; i < 4; i++)
            DrawLine(new Vector2(x - 14f + i * 8f, y - 68f), new Vector2(x - 10f + i * 8f, y - 34f), WithA(ink, 0.55f), 1.3f, true);
        // Arms.
        DrawPolyline(new[] { new Vector2(x - 12f, y - 72f), new Vector2(x - 32f, y - 60f), new Vector2(x - 42f, y - 44f) }, ink, 5.5f, true);
        DrawPolyline(new[] { new Vector2(x - 42f, y - 44f), new Vector2(x - 52f, y - 50f) }, ink, 2f, true);
        DrawPolyline(new[] { new Vector2(x - 42f, y - 44f), new Vector2(x - 54f, y - 40f) }, ink, 2f, true);
        DrawPolyline(new[] { new Vector2(x - 42f, y - 44f), new Vector2(x - 48f, y - 32f) }, ink, 2f, true);
        // Beaked head.
        Vector2 head = new(x - 22f, y - 92f);
        DrawCircle(head, 14f, flesh);
        DrawArc(head, 14f, 0f, Mathf.Tau, 22, ink, 2.6f, true);
        DrawColoredPolygon(new[] { head + new Vector2(-13f, -2f), head + new Vector2(-30f, 4f), head + new Vector2(-13f, 8f) }, ink);
        DrawCircle(head + new Vector2(-5f, -3f), 2.8f, Nachtrit.SealRedBright);
        DrawLine(head + new Vector2(8f, -12f), head + new Vector2(14f, -20f), ink, 2.4f, true);
    }

    private void DrawCorpse()
    {
        float x = AnchorX, y = AnchorY - 4f;
        Color ink = Nachtrit.Ink;
        Color boneColor = new("#b9ad92");
        DrawEllipse(new Vector2(x, y + 4f), 28f, 6f, WithA(Nachtrit.Ink, 0.5f));
        // Skull.
        DrawCircle(new Vector2(x - 12f, y - 22f), 11f, boneColor);
        DrawArc(new Vector2(x - 12f, y - 22f), 11f, 0f, Mathf.Tau, 18, ink, 2.4f, true);
        DrawCircle(new Vector2(x - 16f, y - 24f), 2.6f, ink);
        DrawCircle(new Vector2(x - 8f, y - 24f), 2.6f, ink);
        DrawLine(new Vector2(x - 14f, y - 16f), new Vector2(x - 14f, y - 12f), ink, 1.6f, true);
        DrawLine(new Vector2(x - 10f, y - 16f), new Vector2(x - 10f, y - 12f), ink, 1.6f, true);
        // Ribs and scattered bones.
        for (int i = 0; i < 4; i++)
            DrawArc(new Vector2(x + 6f, y - 8f), 12f + i * 3f, -2.6f, -0.4f, 10, boneColor, 3f, true);
        DrawLine(new Vector2(x + 4f, y - 30f), new Vector2(x + 34f, y - 14f), boneColor, 3f, true);
        DrawLine(new Vector2(x - 2f, y - 6f), new Vector2(x + 36f, y - 4f), boneColor, 2.6f, true);
        DrawLine(new Vector2(x + 36f, y - 8f), new Vector2(x + 48f, y - 2f), ink, 2f, true);
        DrawLine(new Vector2(x + 8f, y - 18f), new Vector2(x + 30f, y - 26f), ink, 2.2f, true);
    }

    // ------------------------------------------------------------------ health plate and name

    private void DrawPlate()
    {
        bool small = IsCorpse;
        float plateW = small ? 78f : 104f;
        float plateH = small ? 12f : 15f;
        float top = (small ? 54f : 26f) + PlateLift;
        var bar = new Rect2(AnchorX - plateW * 0.5f, top, plateW, plateH);

        // Ink banner with a rough parchment inner and a vermilion / bone health fill.
        Nachtrit.DrawRoughRect(this, bar.Grow(2.5f), Nachtrit.Ink, Nachtrit.Ink, 1.5f, 21, 1.2f, 14f);
        float ratio = MaxHp <= 0 ? 0f : Mathf.Clamp((float)Hp / MaxHp, 0f, 1f);
        Color fillColor = IsPlayer ? Nachtrit.Bone : Nachtrit.SealRed;
        var inner = new Rect2(bar.Position.X + 2f, bar.Position.Y + 2f, (bar.Size.X - 4f) * ratio, bar.Size.Y - 4f);
        if (inner.Size.X > 0.5f) DrawRect(inner, fillColor);
        Nachtrit.HatchRect(this, new Rect2(bar.Position.X + 2f, bar.Position.Y + 2f, bar.Size.X - 4f, 3f), WithA(Nachtrit.Ink, 0.35f), 3f, 1f, 3);
        Nachtrit.DrawRoughRect(this, bar, Colors.Transparent, Nachtrit.ParchmentDark, 1.2f, 33, 0.8f, 16f);

        // Name above the bar in old-style caps.
        Font font = Nachtrit.SmallCapsBold;
        int size = small ? 12 : 15;
        Vector2 measured = font.GetStringSize(NameText, HorizontalAlignment.Left, -1, size);
        Vector2 pos = new(AnchorX - measured.X * 0.5f, top - 7f);
        DrawString(font, pos + new Vector2(1.2f, 1.4f), NameText, HorizontalAlignment.Left, -1, size, WithA(Nachtrit.Ink, 0.9f));
        DrawString(font, pos, NameText, HorizontalAlignment.Left, -1, size, IsPlayer ? Nachtrit.Bone : Nachtrit.ParchmentLight);
    }

    private void DrawEllipse(Vector2 center, float rx, float ry, Color color)
    {
        var pts = new Vector2[20];
        for (int i = 0; i < 20; i++)
        {
            float a = Mathf.Tau * i / 20f;
            pts[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }
        DrawColoredPolygon(pts, color);
    }

    private void DrawOutline(Vector2[] pts, Color color, float width)
    {
        DrawPolyline(Nachtrit.Closed(pts), color, width, true);
    }

    private static Color WithA(Color c, float a) => new(c.R, c.G, c.B, c.A * a);
}
