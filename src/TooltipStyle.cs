using System;
using System.Collections.Generic;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>All colors, fonts, and sizes for the card tooltip. Painted parchment bookplates in the Heide &amp; Nevel look.</summary>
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
    public const float ReminderDividerThickness = 1.4f;
    public static readonly Color ReminderDividerColor = new(0.42f, 0.35f, 0.29f, 0.55f);
    public const float PanelMarginX = 22f;
    public const float PanelMarginTop = 18f;
    public const float PanelMarginBottom = 34f;
    public const float CornerRadius = 15f;
    public const float BorderWidth = 3f;
    public const float GlowWidth = 6f;
    public const float GlowAlpha = 0.22f;
    public static readonly Color PanelBackground = new(0.965f, 0.933f, 0.863f, 0.985f);
    public static readonly Color CommonOutline = new("#4f6a47");
    public static readonly Color UncommonOutline = new("#7a5f97");
    public static readonly Color RareOutline = new("#c8922f");

    // Title.
    public const int TitleFontSize = 23;
    public static readonly Color TitleColor = new("#3f3054");

    // Banner.
    public const int BannerFontSize = 15;
    public const float BannerIconTileSize = 22f;
    public const float BannerIconGlyphInset = 4f;
    public const float BannerCornerRadius = 9f;
    public const float BannerPadLeft = 8f;
    public const float BannerPadRight = 12f;
    public const float BannerPadTop = 6f;
    public const float BannerPadBottom = 6f;
    public const float BannerIconGap = 8f;
    public const float BannerTextWidth = ContentWidth - BannerPadLeft - BannerIconTileSize - BannerIconGap - BannerPadRight;
    public static readonly Color BannerTextColor = new("#f6efdf");
    public static readonly Color BannerGlyphColor = new("#f6efdf");
    public static readonly Color ReminderTextColor = new("#2c2529");

    // Banner colors by effect type: deep painted ribbons with a bright pictogram bead.
    public static readonly Color BannerDamage = new("#6e3a34");
    public static readonly Color BannerMove = new("#37525c");
    public static readonly Color BannerHeal = new("#3f5a45");
    public static readonly Color BannerDraw = new("#35575a");
    public static readonly Color BannerDiscard = new("#4c3a63");
    public static readonly Color BannerCorpse = new("#4a3e36");
    public static readonly Color BannerFire = new("#6b4423");
    public static readonly Color BannerShock = new("#5e5327");
    public static readonly Color BannerRetrigger = new("#4a3a78");
    public static readonly Color BannerFallback = new("#3a302b");

    public static readonly Color TileDamage = new("#b95845");
    public static readonly Color TileMove = new("#6c93a0");
    public static readonly Color TileHeal = new("#7fa36f");
    public static readonly Color TileDraw = new("#6fa3a0");
    public static readonly Color TileDiscard = new("#b95866");
    public static readonly Color TileCorpse = new("#9b8b7a");
    public static readonly Color TileFire = new("#e08a45");
    public static readonly Color TileShock = new("#e8c65a");
    public static readonly Color TileRetrigger = new("#ae93dc");
    public static readonly Color TileFallback = new("#a89a8a");

    // Number badges and body text.
    public static readonly Color BadgeFill = new("#d3a045");
    public static readonly Color BadgeEdge = new("#8a6222");
    public static readonly Color BadgeDigit = new("#241f26");
    public static readonly Color SecondaryTextColor = new("#5a4a3e");
    public const int SecondaryFontSize = 13;

    // Footer pill: a rarity wax seal.
    public const int FooterFontSize = 13;
    public const float FooterHeight = 22f;
    public const float FooterPadX = 16f;
    public const float FooterMinWidth = 74f;
    public const float FooterBottomGap = 4f;
    public static readonly Color FooterCommon = new("#5f7a55");
    public static readonly Color FooterUncommon = new("#7a5f97");
    public static readonly Color FooterRare = new("#b07c2b");
    public static readonly Color FooterTextColor = new("#f6efdf");

    /// <summary>Panel outline color for a card rarity: moss for common, heather for uncommon, ochre for rare.</summary>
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

    /// <summary>Tile color for a reminder entry icon. Uses the same tile colors as the effect banners.</summary>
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
        return HeideStyle.TitleBold;
    }

    /// <summary>Bold weight for keywords and number digits, shipped Alegreya Sans Bold.</summary>
    public static Font CreateBoldFont(Font baseFont)
    {
        return HeideStyle.BodyBold;
    }
}

/// <summary>Stitched horizontal divider between two reminder entries in the side tooltip.</summary>
public partial class TooltipDivider : Control
{
    public TooltipDivider()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        float y = Mathf.Floor(Size.Y * 0.5f);
        float mid = Size.X * 0.5f;
        Color color = TooltipStyle.ReminderDividerColor;
        float w = TooltipStyle.ReminderDividerThickness;
        HeideStyle.Stitches(this, new Vector2(0f, y), new Vector2(mid - 8f, y), color, 5f, 4f, w);
        HeideStyle.Stitches(this, new Vector2(mid + 8f, y), new Vector2(Size.X, y), color, 5f, 4f, w);
        HeideStyle.Diamond(this, new Vector2(mid, y), 3f, color);
    }
}

/// <summary>One painted effect ribbon: rounded deep bar, bright pictogram bead on the left, wrapped effect text.</summary>
public partial class EffectBanner : PanelContainer
{
    public void Configure(EffectStep step, TargetRule targetRule, string text, Font bodyFont, Font boldFont)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CustomMinimumSize = new Vector2(TooltipStyle.ContentWidth, 0);

        int radius = (int)TooltipStyle.BannerCornerRadius;
        Color bg = TooltipStyle.BannerColor(step.Type, step.Enhancement);
        var style = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = new Color(0.98f, 0.94f, 0.86f, 0.16f),
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            BorderWidthBottom = 2,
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

/// <summary>A bright rounded icon bead with a bone pictogram, like thread on painted cloth.</summary>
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
        var rect = new Rect2((Size.X - s) * 0.5f, (Size.Y - s) * 0.5f, s, s);
        float radius = Mathf.Min(6f, s * 0.32f);
        HeideStyle.FillRound(this, rect, radius, _tileColor);
        HeideStyle.StrokeRound(this, rect.Grow(-0.8f), radius, new Color(0f, 0f, 0f, 0.18f), 1.2f);
        if (_icon != null)
            DrawTextureRect(_icon, rect.Grow(-_glyphInset), false, TooltipStyle.BannerGlyphColor);
    }
}

/// <summary>
/// Wrapped tooltip text. Keywords are drawn in bold and every number is drawn in a small ochre
/// seal with a dark digit. Lines wrap inside the given width and the control reports its full height.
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
    private const float BadgeInnerPadX = 4f;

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
    private Color _boldColor = Colors.White;
    private StyleBoxFlat? _badgeStyle;

    public void Configure(string text, float wrapWidth, int fontSize, Color color, bool boldKeywords, Font bodyFont, Font boldFont)
    {
        _wrapWidth = wrapWidth;
        _fontSize = fontSize;
        _color = color;
        float luminance = 0.2126f * color.R + 0.7152f * color.G + 0.0722f * color.B;
        _boldColor = luminance < 0.5f ? HeideStyle.HeatherDeep : HeideStyle.OchreLight;
        _boldKeywords = boldKeywords;
        _font = bodyFont;
        _boldFont = boldFont;
        _badgeDiameter = Mathf.Ceil(fontSize * 1.20f);
        int badgeRadius = (int)Mathf.Round(_badgeDiameter * 0.5f);
        _badgeStyle = new StyleBoxFlat
        {
            BgColor = TooltipStyle.BadgeFill,
            BorderColor = TooltipStyle.BadgeEdge,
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
        _lineHeight = Mathf.Ceil(Mathf.Max(fontSize * 1.42f, _badgeDiameter + 3f));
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
                        Color color = run.Style == RunStyle.Bold ? _boldColor : _color;
                        DrawString(font, new Vector2(x, baseline), run.Text, HorizontalAlignment.Left, -1, _fontSize, color);
                    }
                    x += run.Width;
                }
            }
        }
    }
}

/// <summary>Parchment bookplate tooltip panel with a bold rarity outline, stitched frame and a centered wax-seal footer.</summary>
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

        var rect = new Rect2(1.5f, 1.5f, w - 3f, h - 3f);
        float radius = TooltipStyle.CornerRadius;

        // Soft shadow, parchment fill, rarity border, then the inner stitched frame.
        HeideStyle.FillRound(this, new Rect2(rect.Position + new Vector2(0f, 5f), rect.Size), radius, new Color(0.06f, 0.05f, 0.08f, 0.38f));
        HeideStyle.FillRound(this, rect, radius, TooltipStyle.PanelBackground);
        HeideStyle.FillRound(this, rect.Grow(-6f), radius - 3f, new Color(0.98f, 0.955f, 0.9f, 0.9f));
        HeideStyle.StrokeRound(this, rect.Grow(1f), radius, new Color(_border, TooltipStyle.GlowAlpha), TooltipStyle.GlowWidth);
        HeideStyle.StrokeRound(this, rect.Grow(-TooltipStyle.BorderWidth * 0.5f), radius - 1f, _border, TooltipStyle.BorderWidth);
        HeideStyle.StitchedFrame(this, rect.Grow(-10f), new Color(_border, 0.5f), 6f, 4f, 1.3f);

        // Folk cross-stitches in the corners.
        float m = 16f;
        Color mark = new(_border, 0.85f);
        HeideStyle.CrossStitch(this, new Vector2(rect.Position.X + m, rect.Position.Y + m), 3f, mark, 1.5f);
        HeideStyle.CrossStitch(this, new Vector2(rect.End.X - m, rect.Position.Y + m), 3f, mark, 1.5f);
        HeideStyle.CrossStitch(this, new Vector2(rect.Position.X + m, rect.End.Y - m), 3f, mark, 1.5f);
        HeideStyle.CrossStitch(this, new Vector2(rect.End.X - m, rect.End.Y - m), 3f, mark, 1.5f);

        // Wax-seal footer pill centered on the bottom edge.
        if (!string.IsNullOrEmpty(_footerText) && _footerFont != null)
        {
            Vector2 textSize = _footerFont.GetStringSize(_footerText, HorizontalAlignment.Left, -1, TooltipStyle.FooterFontSize);
            float pillW = Mathf.Max(TooltipStyle.FooterMinWidth, Mathf.Ceil(textSize.X) + TooltipStyle.FooterPadX * 2f);
            float pillH = TooltipStyle.FooterHeight;
            float px = Mathf.Round((w - pillW) * 0.5f);
            float py = h - pillH - TooltipStyle.FooterBottomGap - 1f;
            int radiusPill = (int)(pillH * 0.5f);
            var pillStyle = new StyleBoxFlat
            {
                BgColor = _footerColor,
                BorderColor = new Color(0.12f, 0.09f, 0.08f, 0.35f),
                BorderWidthLeft = 1,
                BorderWidthRight = 1,
                BorderWidthTop = 1,
                BorderWidthBottom = 2,
                CornerRadiusTopLeft = radiusPill,
                CornerRadiusTopRight = radiusPill,
                CornerRadiusBottomLeft = radiusPill,
                CornerRadiusBottomRight = radiusPill
            };
            DrawStyleBox(pillStyle, new Rect2(px, py, pillW, pillH));
            float tx = px + (pillW - textSize.X) * 0.5f;
            float ty = py + pillH * 0.5f + (_footerFont.GetAscent(TooltipStyle.FooterFontSize) - _footerFont.GetDescent(TooltipStyle.FooterFontSize)) * 0.5f - 0.5f;
            DrawString(_footerFont, new Vector2(tx, ty), _footerText, HorizontalAlignment.Left, -1, TooltipStyle.FooterFontSize, TooltipStyle.FooterTextColor);
        }
    }
}
