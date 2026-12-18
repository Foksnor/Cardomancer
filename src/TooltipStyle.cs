using System;
using System.Collections.Generic;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// Tooltip look for Het Register: the tooltip is a pinned parchment slip in iron-gall ink,
/// with ink-stamp effect bands, wax-dab number badges and a stamped rarity footer.
/// </summary>
public static class TooltipStyle
{
    // Panel.
    public const float PanelWidth = 384f;
    public const float ContentWidth = 340f;
    public const float ExtraContentWidth = 200f;
    public const float ReminderIconTileSize = 18f;
    public const float ReminderIconGap = 6f;
    public const float ReminderIconGlyphInset = 3f;
    public const float ReminderTextWidth = ExtraContentWidth - ReminderIconTileSize - ReminderIconGap;
    public const float ReminderDividerHeight = 11f;
    public const float ReminderDividerThickness = 1f;
    public static readonly Color ReminderDividerColor = new(0.42f, 0.33f, 0.22f, 0.45f);

    public const float PanelMarginX = 22f;
    public const float PanelMarginTop = 27f;
    public const float PanelMarginBottom = 38f;
    public const float CornerChamfer = 14f;
    public const float BorderWidth = 3f;
    public const float GlowWidth = 8f;
    public const float GlowAlpha = 0.20f;
    public static readonly Color PanelBackground = new("#f2e5c6");
    public static readonly Color CommonOutline = new("#8a6a3a");
    public static readonly Color UncommonOutline = new("#3e6a85");
    public static readonly Color RareOutline = new("#9a2f24");

    // Title.
    public const int TitleFontSize = 26;
    public static readonly string[] TitleFontNames = { "IM Fell English SC", "Georgia", "Times New Roman", "DejaVu Serif", "serif" };
    public static readonly Color TitleColor = new("#2c1e12");

    // Banner.
    public const int BannerFontSize = 16;
    public const float BannerIconTileSize = 23f;
    public const float BannerIconGlyphInset = 4f;
    public const float BannerCornerRadius = 3f;
    public const float BannerPadLeft = 7f;
    public const float BannerPadRight = 11f;
    public const float BannerPadTop = 6f;
    public const float BannerPadBottom = 6f;
    public const float BannerIconGap = 8f;
    public const float BannerTextWidth = ContentWidth - BannerPadLeft - BannerIconTileSize - BannerIconGap - BannerPadRight;
    public static readonly Color BannerTextColor = new("#fbf3df");

    // Banner ink washes by effect type.
    public static readonly Color BannerDamage = new("#92372b");
    public static readonly Color BannerMove = new("#3e5f77");
    public static readonly Color BannerHeal = new("#48654c");
    public static readonly Color BannerDraw = new("#3b6266");
    public static readonly Color BannerDiscard = new("#702d2f");
    public static readonly Color BannerCorpse = new("#595143");
    public static readonly Color BannerFire = new("#a04b25");
    public static readonly Color BannerShock = new("#7e6624");
    public static readonly Color BannerRetrigger = new("#5d476f");
    public static readonly Color BannerFallback = new("#5a4a3a");

    // Stamp ink for the round effect seals.
    public static readonly Color TileDamage = new("#a33b2c");
    public static readonly Color TileMove = new("#3e6a86");
    public static readonly Color TileHeal = new("#4e7352");
    public static readonly Color TileDraw = new("#3e7076");
    public static readonly Color TileDiscard = new("#8a3a3c");
    public static readonly Color TileCorpse = new("#6d6656");
    public static readonly Color TileFire = new("#b6592a");
    public static readonly Color TileShock = new("#947622");
    public static readonly Color TileRetrigger = new("#6e5586");
    public static readonly Color TileFallback = new("#7a6852");

    // Number badges (sealing-wax dabs with cream digits) and body text.
    public static readonly Color BadgeFill = new("#9a2f24");
    public static readonly Color BadgeDigit = new("#fdf5e2");
    public static readonly Color SecondaryTextColor = new("#5a442d");
    public static readonly Color ReminderTextColor = new("#33241a");
    public const int SecondaryFontSize = 15;

    // Footer stamp.
    public const int FooterFontSize = 13;
    public const float FooterHeight = 22f;
    public const float FooterPadX = 16f;
    public const float FooterMinWidth = 78f;
    public const float FooterBottomGap = 5f;
    public static readonly Color FooterCommon = new("#7d5a22");
    public static readonly Color FooterUncommon = new("#3e6178");
    public static readonly Color FooterRare = new("#9a2f24");
    public static readonly Color FooterTextColor = new("#fbf3df");

    /// <summary>Panel outline color for a card rarity: ochre for common, faded blue for uncommon, wax red for rare.</summary>
    public static Color OutlineColor(string rarity)
    {
        return (rarity ?? "").ToLowerInvariant() switch
        {
            "rare" => RareOutline,
            "uncommon" => UncommonOutline,
            _ => CommonOutline
        };
    }

    public static Color FooterColor(string rarity)
    {
        return (rarity ?? "").ToLowerInvariant() switch
        {
            "rare" => FooterRare,
            "uncommon" => FooterUncommon,
            _ => FooterCommon
        };
    }

    public static Color BannerColor(StepType type, EnhancementType? enhancement)
    {
        return type switch
        {
            StepType.Damage => BannerDamage,
            StepType.Move => BannerMove,
            StepType.Heal => BannerHeal,
            StepType.Draw => BannerDraw,
            StepType.Discard => BannerDiscard,
            StepType.CorpseXp => BannerCorpse,
            StepType.EnhanceSlot => enhancement switch
            {
                EnhancementType.Shock => BannerShock,
                EnhancementType.Retrigger => BannerRetrigger,
                _ => BannerFire
            },
            _ => BannerFallback
        };
    }

    public static Color BannerIconTileColor(StepType type, EnhancementType? enhancement)
    {
        return type switch
        {
            StepType.Damage => TileDamage,
            StepType.Move => TileMove,
            StepType.Heal => TileHeal,
            StepType.Draw => TileDraw,
            StepType.Discard => TileDiscard,
            StepType.CorpseXp => TileCorpse,
            StepType.EnhanceSlot => enhancement switch
            {
                EnhancementType.Shock => TileShock,
                EnhancementType.Retrigger => TileRetrigger,
                _ => TileFire
            },
            _ => TileFallback
        };
    }

    /// <summary>Tile color for a reminder entry icon. Uses the same ink as the effect banners.</summary>
    public static Color ReminderIconTileColor(string term)
    {
        return term switch
        {
            "damage" or "cleave" => BannerIconTileColor(StepType.Damage, null),
            "heal" => BannerIconTileColor(StepType.Heal, null),
            "move" => BannerIconTileColor(StepType.Move, null),
            "draw" => BannerIconTileColor(StepType.Draw, null),
            "discard" => BannerIconTileColor(StepType.Discard, null),
            "corpse" => BannerIconTileColor(StepType.CorpseXp, null),
            "fire" => BannerIconTileColor(StepType.EnhanceSlot, EnhancementType.Fire),
            "shock" => BannerIconTileColor(StepType.EnhanceSlot, EnhancementType.Shock),
            "retrigger" => BannerIconTileColor(StepType.EnhanceSlot, EnhancementType.Retrigger),
            _ => TileFallback
        };
    }

    public static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "fire", "shock", "retrigger", "discard", "burn", "draw", "move", "heal", "damage",
        "card-slot", "slot", "corpse", "xp", "hp", "cleave", "charge", "charges", "target", "hand", "sigil"
    };

    public static Font CreateTitleFont()
    {
        return RegisterTheme.TitleFont;
    }

    /// <summary>Bold weight for keywords. Uses an embolden variation on the shipped body font, so no extra asset is needed.</summary>
    public static Font CreateBoldFont(Font baseFont)
    {
        return new FontVariation
        {
            BaseFont = baseFont,
            VariationEmbolden = 0.72f
        };
    }
}

/// <summary>Stitched ink line with a small red wax dot between two reminder entries in the side slip.</summary>
public partial class TooltipDivider : Control
{
    public TooltipDivider()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        float y = Mathf.Floor((Size.Y - TooltipStyle.ReminderDividerThickness) * 0.5f);
        RegisterTheme.DrawDashedPolyline(this, new[]
        {
            new Vector2(3f, y), new Vector2(Size.X - 3f, y)
        }, TooltipStyle.ReminderDividerColor, TooltipStyle.ReminderDividerThickness, 4f, 3.5f);
        RegisterTheme.DrawDiamond(this, new Vector2(Size.X * 0.5f, y), 3.2f, new Color(RegisterTheme.WaxRed, 0.85f));
        DrawCircle(new Vector2(3f, y), 1.6f, TooltipStyle.ReminderDividerColor);
        DrawCircle(new Vector2(Size.X - 3f, y), 1.6f, TooltipStyle.ReminderDividerColor);
    }
}

/// <summary>One ink-wash effect band: square stamp bar, round cream seal on the left, wrapped effect text.</summary>
public partial class EffectBanner : PanelContainer
{
    public void Configure(EffectStep step, TargetRule targetRule, string text, Font bodyFont, Font boldFont)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new Vector2(TooltipStyle.ContentWidth, 0);

        int radius = (int)TooltipStyle.BannerCornerRadius;
        var style = new StyleBoxFlat
        {
            BgColor = TooltipStyle.BannerColor(step.Type, step.Enhancement),
            BorderColor = new Color(RegisterTheme.CreamText, 0.20f),
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = radius,
            CornerRadiusTopRight = radius,
            CornerRadiusBottomLeft = radius,
            CornerRadiusBottomRight = radius,
            ContentMarginLeft = TooltipStyle.BannerPadLeft,
            ContentMarginRight = TooltipStyle.BannerPadRight,
            ContentMarginTop = TooltipStyle.BannerPadTop,
            ContentMarginBottom = TooltipStyle.BannerPadBottom
        };
        AddThemeStyleboxOverride("panel", style);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", (int)TooltipStyle.BannerIconGap);
        AddChild(row);

        var icon = new BannerIcon
        {
            CustomMinimumSize = new Vector2(TooltipStyle.BannerIconTileSize, TooltipStyle.BannerIconTileSize),
            SizeFlagsVertical = SizeFlags.ShrinkBegin,
            MouseFilter = MouseFilterEnum.Ignore
        };
        icon.Setup(
            IconLibrary.Get(IconLibrary.ForStep(step.Type, targetRule, step.Enhancement, step.Direction)),
            TooltipStyle.BannerIconTileColor(step.Type, step.Enhancement));
        row.AddChild(icon);

        var label = new TooltipText { MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(label);
        label.Configure(text, TooltipStyle.BannerTextWidth, TooltipStyle.BannerFontSize, TooltipStyle.BannerTextColor, boldKeywords: true, bodyFont, boldFont);
    }
}

/// <summary>A cream round seal ringed in stamp ink with the effect glyph stamped inside.</summary>
public partial class BannerIcon : Control
{
    private Texture2D? _icon;
    private Color _tileColor = Colors.Gray;
    private float _glyphInset = TooltipStyle.BannerIconGlyphInset;

    public void Setup(Texture2D icon, Color tileColor, float glyphInset = TooltipStyle.BannerIconGlyphInset)
    {
        _icon = icon;
        _tileColor = tileColor;
        _glyphInset = glyphInset;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float s = Mathf.Min(Size.X, Size.Y);
        Vector2 center = Size * 0.5f;
        var rect = new Rect2((Size.X - s) * 0.5f, (Size.Y - s) * 0.5f, s, s);
        DrawCircle(center + new Vector2(0.8f, 1.2f), s * 0.5f - 1.2f, new Color(0.07f, 0.05f, 0.03f, 0.28f));
        DrawCircle(center, s * 0.5f - 1.4f, RegisterTheme.ParchmentLight);
        DrawArc(center, s * 0.5f - 2.2f, 0, Mathf.Tau, 28, _tileColor, 1.8f, true);
        if (_icon != null)
            DrawTextureRect(_icon, rect.Grow(-_glyphInset), false, _tileColor.Darkened(0.22f));
    }
}

/// <summary>
/// Wrapped tooltip text. Keywords are drawn bold in iron-gall ink; every number sits in a small
/// sealing-wax circle with a cream digit. Lines wrap inside the given width and the control reports its full height.
/// </summary>
public partial class TooltipText : Control
{
    private enum RunStyle { Plain, Bold, Badge }

    private sealed class Run
    {
        public string Text = "";
        public RunStyle Style;
        public float Width;
        public float BadgeBodyWidth;
    }

    private sealed class Word
    {
        public readonly List<Run> Runs = new();
        public float Width;
    }

    private sealed class Line
    {
        public readonly List<(Word Word, float X)> Words = new();
    }

    private const float BadgePadX = 2f;
    private const float BadgeInnerPadX = 4.5f;

    private readonly List<Word?> _items = new();
    private readonly List<Line> _lines = new();
    private Font _font = null!;
    private Font _boldFont = null!;
    private int _fontSize;
    private float _wrapWidth;
    private float _lineHeight;
    private float _spaceWidth;
    private float _badgeDiameter;
    private bool _boldKeywords;
    private Color _color = Colors.White;
    private StyleBoxFlat? _badgeStyle;

    public void Configure(string text, float wrapWidth, int fontSize, Color color, bool boldKeywords, Font bodyFont, Font boldFont)
    {
        _wrapWidth = wrapWidth;
        _fontSize = fontSize;
        _color = color;
        _boldKeywords = boldKeywords;
        _font = bodyFont;
        _boldFont = boldFont;
        _badgeDiameter = Mathf.Ceil(fontSize * 1.16f);
        int badgeRadius = (int)Mathf.Round(_badgeDiameter * 0.5f);
        _badgeStyle = new StyleBoxFlat
        {
            BgColor = TooltipStyle.BadgeFill,
            BorderColor = TooltipStyle.BadgeFill.Darkened(0.35f),
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = badgeRadius,
            CornerRadiusTopRight = badgeRadius,
            CornerRadiusBottomLeft = badgeRadius,
            CornerRadiusBottomRight = badgeRadius,
            AntiAliasing = true
        };
        _lineHeight = Mathf.Ceil(Mathf.Max(fontSize * 1.42f, _badgeDiameter + 4f));
        _spaceWidth = Mathf.Max(3f, Mathf.Ceil(_font.GetStringSize(" ", HorizontalAlignment.Left, -1, fontSize).X));
        Parse(text);
        Layout();
        float height = Mathf.Max(_lineHeight, _lines.Count * _lineHeight);
        CustomMinimumSize = new Vector2(wrapWidth, height);
        QueueRedraw();
    }

    private void Parse(string text)
    {
        _items.Clear();
        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.Length == 0)
            {
                _items.Add(null);
                continue;
            }
            foreach (string token in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                _items.Add(BuildWord(token));
            _items.Add(null);
        }
    }

    private Word BuildWord(string token)
    {
        var word = new Word();
        int i = 0;
        while (i < token.Length)
        {
            char ch = token[i];
            if (char.IsDigit(ch))
            {
                int start = i;
                while (i < token.Length && char.IsDigit(token[i])) i++;
                string digits = token[start..i];
                float digitWidth = _boldFont.GetStringSize(digits, HorizontalAlignment.Left, -1, _fontSize).X;
                // One digit stays a circle; two or more digits grow into a pill with the same height.
                float badgeBody = digits.Length <= 1
                    ? _badgeDiameter
                    : Mathf.Max(_badgeDiameter, Mathf.Ceil(digitWidth) + BadgeInnerPadX * 2f);
                word.Runs.Add(new Run
                {
                    Text = digits,
                    Style = RunStyle.Badge,
                    Width = badgeBody + BadgePadX * 2f,
                    BadgeBodyWidth = badgeBody
                });
            }
            else if (char.IsLetter(ch))
            {
                int start = i;
                while (i < token.Length && (char.IsLetter(token[i]) || token[i] == '-')) i++;
                string part = token[start..i];
                bool bold = _boldKeywords && TooltipStyle.Keywords.Contains(part);
                Font font = bold ? _boldFont : _font;
                word.Runs.Add(new Run
                {
                    Text = part,
                    Style = bold ? RunStyle.Bold : RunStyle.Plain,
                    Width = font.GetStringSize(part, HorizontalAlignment.Left, -1, _fontSize).X
                });
            }
            else
            {
                int start = i;
                while (i < token.Length && !char.IsDigit(token[i]) && !char.IsLetter(token[i])) i++;
                string punct = token[start..i];
                word.Runs.Add(new Run
                {
                    Text = punct,
                    Style = RunStyle.Plain,
                    Width = _font.GetStringSize(punct, HorizontalAlignment.Left, -1, _fontSize).X
                });
            }
        }
        foreach (var run in word.Runs) word.Width += run.Width;
        return word;
    }

    private void Layout()
    {
        _lines.Clear();
        var line = new Line();
        float x = 0f;
        foreach (var word in _items)
        {
            if (word == null)
            {
                _lines.Add(line);
                line = new Line();
                x = 0f;
                continue;
            }
            float gap = line.Words.Count > 0 ? _spaceWidth : 0f;
            if (line.Words.Count > 0 && x + gap + word.Width > _wrapWidth + 0.5f)
            {
                _lines.Add(line);
                line = new Line();
                x = 0f;
                gap = 0f;
            }
            line.Words.Add((word, x + gap));
            x += gap + word.Width;
        }
        if (line.Words.Count > 0 || _lines.Count == 0)
            _lines.Add(line);
    }

    public override void _Draw()
    {
        if (_font == null || _boldFont == null) return;
        float ascent = _font.GetAscent(_fontSize);
        float descent = _font.GetDescent(_fontSize);
        float baselineInLine = _lineHeight * 0.5f + (ascent - descent) * 0.5f - 0.5f;
        float boldAscent = _boldFont.GetAscent(_fontSize);
        float boldDescent = _boldFont.GetDescent(_fontSize);

        for (int i = 0; i < _lines.Count; i++)
        {
            float top = i * _lineHeight;
            float baseline = top + baselineInLine;
            float centerY = top + _lineHeight * 0.5f;
            foreach (var (word, startX) in _lines[i].Words)
            {
                float x = startX;
                foreach (var run in word.Runs)
                {
                    if (run.Style == RunStyle.Badge)
                    {
                        float cx = x + run.Width * 0.5f;
                        float pillW = run.BadgeBodyWidth > 0f ? run.BadgeBodyWidth : _badgeDiameter;
                        if (_badgeStyle != null)
                            DrawStyleBox(_badgeStyle, new Rect2(x + BadgePadX, centerY - _badgeDiameter * 0.5f, pillW, _badgeDiameter));
                        float digitWidth = _boldFont.GetStringSize(run.Text, HorizontalAlignment.Left, -1, _fontSize).X;
                        float digitBaseline = centerY + (boldAscent - boldDescent) * 0.5f - 0.5f;
                        DrawString(_boldFont, new Vector2(cx - digitWidth * 0.5f, digitBaseline), run.Text, HorizontalAlignment.Left, -1, _fontSize, TooltipStyle.BadgeDigit);
                    }
                    else
                    {
                        Font font = run.Style == RunStyle.Bold ? _boldFont : _font;
                        DrawString(font, new Vector2(x, baseline), run.Text, HorizontalAlignment.Left, -1, _fontSize, _color);
                    }
                    x += run.Width;
                }
            }
        }
    }
}

/// <summary>Parchment slip pinned with a wax dab, outlined in the rarity ink and stamped with a footer seal.</summary>
public partial class TooltipPanel : PanelContainer
{
    private Color _border = TooltipStyle.CommonOutline;
    private string _footerText = "";
    private Color _footerColor = TooltipStyle.FooterCommon;
    private Font? _footerFont;

    public void Configure(Color border, string footerText, Color footerColor, Font footerFont)
    {
        _border = border;
        _footerText = footerText;
        _footerColor = footerColor;
        _footerFont = footerFont;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float w = Size.X;
        float h = Size.Y;
        if (w <= 0f || h <= 0f) return;

        const int seed = 4242;
        const float inset = 2.2f;
        var body = new Rect2(inset, inset, w - inset * 2f, h - inset * 2f);

        // Paper shadow and a soft rarity-ink halo.
        RegisterTheme.DrawDeckled(this, new Rect2(3.5f, 4.5f, w - 6.5f, h - 6.5f), new Color(0.06f, 0.04f, 0.02f, 0.34f), seed, 2.2f, 9f);
        RegisterTheme.DrawDeckledOutline(this, body.Grow(2f), new Color(_border, TooltipStyle.GlowAlpha), TooltipStyle.GlowWidth, seed, 1.8f, 10f);
        RegisterTheme.DrawDeckled(this, body, TooltipStyle.PanelBackground, seed, 1.8f, 10f);

        // Old paper aging: edge tint, foxing and a faint fold line.
        DrawRect(new Rect2(6, 5, w - 12, 9), new Color(RegisterTheme.OchreDark, 0.10f));
        DrawRect(new Rect2(6, h - 34, w - 12, 26), new Color(RegisterTheme.OchreDark, 0.055f));
        DrawLine(new Vector2(14, Mathf.Round(h * 0.44f)), new Vector2(w - 14, Mathf.Round(h * 0.44f)), new Color(RegisterTheme.Ink, 0.055f), 1f);
        RegisterTheme.DrawPaperSpecks(this, new Rect2(9, 9, w - 18, h - 18), 733, 46, new Color(RegisterTheme.InkSoft, 0.14f), 1.5f);

        // Inner rule and deckled rarity outline.
        DrawRect(new Rect2(8.5f, 8.5f, w - 17f, h - 17f), new Color(RegisterTheme.Ink, 0.20f), false, 1f);
        RegisterTheme.DrawDeckledOutline(this, body, _border, 2.6f, seed, 1.8f, 10f);

        // Folded corner hint at the lower right.
        DrawColoredPolygon(new[]
        {
            new Vector2(w - 22f, h - 9f), new Vector2(w - 9f, h - 22f), new Vector2(w - 9f, h - 9f)
        }, new Color(RegisterTheme.OchreDark, 0.22f));
        DrawLine(new Vector2(w - 22f, h - 9f), new Vector2(w - 9f, h - 22f), new Color(RegisterTheme.Ink, 0.35f), 1f);

        // Sealing-wax dab pin at the top centre.
        RegisterTheme.DrawWaxSeal(this, new Vector2(w * 0.5f, 8.5f), 6f, RegisterTheme.WaxRed, markCount: 1, seed: 17);

        // Stamped rarity footer.
        if (!string.IsNullOrEmpty(_footerText) && _footerFont != null)
        {
            Vector2 textSize = _footerFont.GetStringSize(_footerText, HorizontalAlignment.Left, -1, TooltipStyle.FooterFontSize);
            float pillW = Mathf.Max(TooltipStyle.FooterMinWidth, Mathf.Ceil(textSize.X) + TooltipStyle.FooterPadX * 2f);
            float pillH = TooltipStyle.FooterHeight;
            float px = Mathf.Round((w - pillW) * 0.5f);
            float py = h - pillH - TooltipStyle.FooterBottomGap - 3f;
            DrawStyleBox(new StyleBoxFlat
            {
                BgColor = new Color(0.06f, 0.04f, 0.02f, 0.30f),
                CornerRadiusTopLeft = 3,
                CornerRadiusTopRight = 3,
                CornerRadiusBottomLeft = 3,
                CornerRadiusBottomRight = 3
            }, new Rect2(px + 1f, py + 1.5f, pillW, pillH));
            DrawStyleBox(new StyleBoxFlat
            {
                BgColor = _footerColor,
                BorderColor = _footerColor.Darkened(0.35f),
                BorderWidthLeft = 1,
                BorderWidthRight = 1,
                BorderWidthTop = 1,
                BorderWidthBottom = 1,
                CornerRadiusTopLeft = 3,
                CornerRadiusTopRight = 3,
                CornerRadiusBottomLeft = 3,
                CornerRadiusBottomRight = 3
            }, new Rect2(px, py, pillW, pillH));
            DrawRect(new Rect2(px + 2.5f, py + 2.5f, pillW - 5f, pillH - 5f), new Color(RegisterTheme.CreamText, 0.28f), false, 1f);
            float tx = px + (pillW - textSize.X) * 0.5f;
            float ty = py + pillH * 0.5f + (_footerFont.GetAscent(TooltipStyle.FooterFontSize) - _footerFont.GetDescent(TooltipStyle.FooterFontSize)) * 0.5f - 0.5f;
            DrawString(_footerFont, new Vector2(tx, ty), _footerText, HorizontalAlignment.Left, -1, TooltipStyle.FooterFontSize, TooltipStyle.FooterTextColor);
        }
    }
}
