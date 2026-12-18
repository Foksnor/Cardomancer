using System;
using System.Collections.Generic;
using Cardomancer.Core;
using Godot;

namespace Cardomancer.Game;

/// <summary>
/// All colors, fonts, and sizes for the "Nachtrit" tooltip: a torn chapbook page pinned to the
/// board, with inked effect strips, vermilion number stamps and a wax-sealed rarity ribbon.
/// </summary>
public static class TooltipStyle
{
    // Panel (torn page).
    public const float PanelWidth = 384f;
    public const float ContentWidth = 340f;
    public const float ExtraContentWidth = 200f;
    public const float ReminderIconTileSize = 18f;
    public const float ReminderIconGap = 6f;
    public const float ReminderIconGlyphInset = 3f;
    public const float ReminderTextWidth = ExtraContentWidth - ReminderIconTileSize - ReminderIconGap;
    public const float ReminderDividerHeight = 9f;
    public const float ReminderDividerThickness = 1.4f;
    public static readonly Color ReminderDividerColor = Nachtrit.WithAlpha(Nachtrit.Ink, 0.45f);
    public const float PanelMarginX = 22f;
    public const float PanelMarginTop = 18f;
    public const float PanelMarginBottom = 34f;
    public const float BorderWidth = 2.4f;
    public static readonly Color PanelBackground = Nachtrit.ParchmentLight;
    public static readonly Color PrimaryTextColor = Nachtrit.Ink;
    public static readonly Color CommonOutline = Nachtrit.Ink;
    public static readonly Color UncommonOutline = Nachtrit.SealRed;
    public static readonly Color RareOutline = Nachtrit.SealRedDark;

    // Title.
    public const int TitleFontSize = 25;
    public static readonly Color TitleColor = Nachtrit.Ink;

    // Banner (inked effect strip).
    public const int BannerFontSize = 15;
    public const float BannerIconTileSize = 22f;
    public const float BannerIconGlyphInset = 4f;
    public const float BannerCornerRadius = 2f;
    public const float BannerPadLeft = 8f;
    public const float BannerPadRight = 12f;
    public const float BannerPadTop = 6f;
    public const float BannerPadBottom = 6f;
    public const float BannerIconGap = 8f;
    public const float BannerTextWidth = ContentWidth - BannerPadLeft - BannerIconTileSize - BannerIconGap - BannerPadRight;
    public static readonly Color BannerTextColor = Nachtrit.Bone;
    public static readonly Color BannerGlyphColor = Nachtrit.Bone;

    // Banner colors by effect type.
    public static readonly Color BannerDamage = new("#a52a1b");
    public static readonly Color BannerMove = new("#234a6b");
    public static readonly Color BannerHeal = new("#2f5a3a");
    public static readonly Color BannerDraw = new("#245566");
    public static readonly Color BannerDiscard = new("#5a242b");
    public static readonly Color BannerCorpse = new("#3d4640");
    public static readonly Color BannerFire = new("#b4531c");
    public static readonly Color BannerShock = new("#8a6a12");
    public static readonly Color BannerRetrigger = new("#4a3577");
    public static readonly Color BannerFallback = new("#2b3347");

    public static readonly Color TileDamage = new("#d0452e");
    public static readonly Color TileMove = new("#3a6b96");
    public static readonly Color TileHeal = new("#4a7d55");
    public static readonly Color TileDraw = new("#3a7a8a");
    public static readonly Color TileDiscard = new("#a83a34");
    public static readonly Color TileCorpse = new("#6f6656");
    public static readonly Color TileFire = new("#d8622f");
    public static readonly Color TileShock = new("#b48a25");
    public static readonly Color TileRetrigger = new("#715d9e");
    public static readonly Color TileFallback = new("#5a6272");

    // Number badges and body text.
    public static readonly Color BadgeFill = Nachtrit.SealRed;
    public static readonly Color BadgeDigit = Nachtrit.Bone;
    public static readonly Color SecondaryTextColor = new("#3a2c1f");
    public const int SecondaryFontSize = 14;

    // Footer ribbon.
    public const int FooterFontSize = 13;
    public const float FooterHeight = 22f;
    public const float FooterPadX = 16f;
    public const float FooterMinWidth = 74f;
    public const float FooterBottomGap = 4f;
    public static readonly Color FooterCommon = new("#3b2f24");
    public static readonly Color FooterUncommon = Nachtrit.SealRed;
    public static readonly Color FooterRare = Nachtrit.SealRedDark;
    public static readonly Color FooterTextColor = Nachtrit.Bone;

    /// <summary>Panel outline color for a card rarity: common ink, uncommon one vermilion ring, rare a heavy vermilion frame.</summary>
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
        return Nachtrit.Display;
    }

    /// <summary>Bold weight for keywords and number digits. Uses the old-style serif with an embolden variation.</summary>
    public static Font CreateBoldFont(Font baseFont)
    {
        return new FontVariation
        {
            BaseFont = baseFont,
            VariationEmbolden = 0.9f
        };
    }
}

/// <summary>Hand-inked divider between two reminder entries in the side tooltip.</summary>
public partial class TooltipDivider : Control
{
    public TooltipDivider()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        float y = Mathf.Floor(Size.Y * 0.5f);
        // Broken, hand-ruled ink line with a small red diamond in the middle.
        float dash = 7f;
        for (float x = 0f; x < Size.X; x += dash * 1.8f)
            DrawLine(new Vector2(x, y + Nachtrit.Jitter((int)(x * 3f), 0.6f)), new Vector2(Mathf.Min(Size.X, x + dash), y), TooltipStyle.ReminderDividerColor, TooltipStyle.ReminderDividerThickness, true);
        Vector2 mid = new(Size.X * 0.5f, y);
        DrawColoredPolygon(new[] { mid + new Vector2(-4f, 0f), mid + new Vector2(0f, -3.5f), mid + new Vector2(4f, 0f), mid + new Vector2(0f, 3.5f) }, Nachtrit.SealRed);
    }
}

/// <summary>One inked effect strip: dark colored block, stamped seal icon on the left, wrapped effect text.</summary>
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
            BorderColor = Nachtrit.Ink,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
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

/// <summary>A stamped ink seal tile with a bone glyph, like a small wax stamp in the margin of a chapbook.</summary>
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
        var center = new Vector2(Size.X * 0.5f, Size.Y * 0.5f);
        float radius = s * 0.5f - 0.5f;
        DrawColoredPolygon(Nachtrit.RoughCircle(center, radius, 12, 31, 0.07f), _tileColor);
        DrawPolyline(Nachtrit.Closed(Nachtrit.RoughCircle(center, radius, 12, 31, 0.07f)), Nachtrit.Ink, 1.6f, true);
        if (_icon != null)
        {
            var rect = new Rect2(center.X - s * 0.5f, center.Y - s * 0.5f, s, s).Grow(-_glyphInset);
            DrawTextureRect(_icon, rect, false, TooltipStyle.BannerGlyphColor);
        }
    }
}

/// <summary>
/// Wrapped tooltip text. Keywords are drawn bold, every number is drawn in a vermilion ink stamp
/// with a bone digit. Lines wrap inside the given width and the control reports its full height.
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
    private StyleBoxFlat? _badgeStyle;

    public void Configure(string text, float wrapWidth, int fontSize, Color color, bool boldKeywords, Font bodyFont, Font boldFont)
    {
        _wrapWidth = wrapWidth;
        _fontSize = fontSize;
        _color = color;
        _boldKeywords = boldKeywords;
        _font = bodyFont;
        _boldFont = boldFont;
        _badgeDiameter = Mathf.Ceil(fontSize * 1.22f);
        int badgeRadius = (int)Mathf.Round(_badgeDiameter * 0.5f);
        _badgeStyle = new StyleBoxFlat
        {
            BgColor = TooltipStyle.BadgeFill,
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
                        DrawString(font, new Vector2(x, baseline), run.Text, HorizontalAlignment.Left, -1, _fontSize, _color);
                    }
                    x += run.Width;
                }
            }
        }
    }
}

/// <summary>Torn chapbook page pinned to the board, with a rarity ink frame and a wax-sealed ribbon footer.</summary>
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

        var page = new Rect2(2f, 2f, w - 4f, h - 4f);
        Nachtrit.DrawTornPage(this, page, TooltipStyle.PanelBackground, Nachtrit.Ink, 211, innerInset: 8f, stain: 0.06f);

        // Rarity mark: common cards carry the plain ink frame of the page; higher rarities get a vermilion stamped frame.
        if (_border != Nachtrit.Ink)
        {
            DrawPolyline(Nachtrit.Closed(Nachtrit.RoughRect(page.Grow(-2.8f), 307, 1.4f, 20f)), _border, 2.4f, true);
            if (_border == TooltipStyle.RareOutline)
                DrawPolyline(Nachtrit.Closed(Nachtrit.RoughRect(page.Grow(-6.5f), 313, 1.1f, 22f)), Nachtrit.WithAlpha(Nachtrit.SealRed, 0.7f), 1.2f, true);
        }

        // Two pins at the top corners hold the page to the board.
        Nachtrit.DrawPin(this, new Vector2(19f, 17f), 5f, 401);
        Nachtrit.DrawPin(this, new Vector2(w - 19f, 17f), 5f, 409);

        // Footer ribbon: wax-sealed swallow-tail strip with the rarity name.
        if (!string.IsNullOrEmpty(_footerText) && _footerFont != null)
        {
            Vector2 textSize = _footerFont.GetStringSize(_footerText, HorizontalAlignment.Left, -1, TooltipStyle.FooterFontSize);
            float pillW = Mathf.Max(TooltipStyle.FooterMinWidth, Mathf.Ceil(textSize.X) + TooltipStyle.FooterPadX * 2f);
            float pillH = TooltipStyle.FooterHeight;
            float px = Mathf.Round((w - pillW) * 0.5f);
            float py = h - pillH - TooltipStyle.FooterBottomGap - 2f;
            Nachtrit.DrawRibbon(this, new Rect2(px, py, pillW, pillH), _footerColor, Nachtrit.Ink, 431);
            float tx = px + (pillW - textSize.X) * 0.5f;
            float ty = py + pillH * 0.5f + (_footerFont.GetAscent(TooltipStyle.FooterFontSize) - _footerFont.GetDescent(TooltipStyle.FooterFontSize)) * 0.5f - 0.5f;
            DrawString(_footerFont, new Vector2(tx, ty), _footerText, HorizontalAlignment.Left, -1, TooltipStyle.FooterFontSize, TooltipStyle.FooterTextColor);
        }
    }
}
