namespace Cardomancer.Core;

/// <summary>Builds tooltip text (steps, target rule, glossary words, rarity) from card data.</summary>
public sealed class CardText
{
    public GameData Data { get; }
    public Loc Loc { get; }

    public CardText(GameData data, Loc loc)
    {
        Data = data;
        Loc = loc;
    }

    public string Name(CardDef def) => Loc.T(def.NameKey);
    public string Rarity(CardDef def) => Loc.T("rarity." + def.Rarity.ToLowerInvariant());

    /// <summary>Sigil cards add charges to their own slot. Their reminder panel starts with the sigil text.</summary>
    public static bool IsSigil(CardDef def) => def.Steps.Count == 1 && def.Steps[0].Type == StepType.EnhanceSlot;

    public string TargetLine(CardDef def)
    {
        if (def.TargetRule == TargetRule.None) return "";
        string key = def.TargetRule switch
        {
            TargetRule.NearestEnemy => "target.nearest_enemy",
            TargetRule.Cleave => "target.cleave",
            TargetRule.NearestCorpse => "target.nearest_corpse",
            TargetRule.Self => "target.self",
            TargetRule.OwnSlot => "target.own_slot",
            _ => "target.self"
        };
        if (def.TargetRule is TargetRule.Self or TargetRule.OwnSlot)
            return Loc.T(key);
        return Loc.T(key, def.Range.ToString());
    }

    public string StepText(EffectStep step)
    {
        return step.Type switch
        {
            StepType.Damage => Loc.T("step.damage", step.Amount.ToString()),
            StepType.Heal => Loc.T("step.heal", step.Amount.ToString()),
            StepType.Move => step.Direction switch
            {
                MoveDirection.Forward => Loc.T("step.move_forward", step.Amount.ToString()),
                MoveDirection.Left => Loc.T("step.move_left", step.Amount.ToString()),
                MoveDirection.Right => Loc.T("step.move_right", step.Amount.ToString()),
                _ => Loc.T("step.move", step.Amount.ToString())
            },
            StepType.Draw => Loc.T("step.draw", step.Amount.ToString()),
            StepType.Discard => Loc.T("step.discard", step.Amount.ToString()),
            StepType.EnhanceSlot => Loc.T("step.enhance_slot",
                Loc.T("enhancement." + (step.Enhancement?.ToString().ToLowerInvariant() ?? "fire")),
                (step.Amount <= 0 ? 1 : step.Amount).ToString()),
            StepType.CorpseXp => Loc.T("step.corpse_xp", step.Amount.ToString()),
            StepType.Align => Loc.T("step.align", step.Amount.ToString()),
            StepType.HoldLane => Loc.T("step.align", step.Amount.ToString()),
            StepType.Flank => Loc.T("step.align", step.Amount.ToString()),
            StepType.Aim => Loc.T("step.aim"),
            StepType.LineAttack => Loc.T("step.line_attack", step.Amount.ToString()),
            StepType.Rush => Loc.T("step.rush", step.Amount.ToString()),
            StepType.Pull => Loc.T("step.pull", step.Amount.ToString()),
            _ => step.Type.ToString()
        };
    }

    public List<string> StepLines(CardDef def)
    {
        var lines = new List<string>();
        foreach (var step in def.Steps) lines.Add(StepText(step));
        return lines;
    }

    public List<string> GlossaryTerms(CardDef def)
    {
        var terms = new List<string>();
        void Add(string term)
        {
            if (!terms.Contains(term)) terms.Add(term);
        }

        foreach (var step in def.Steps)
        {
            switch (step.Type)
            {
                case StepType.Move:
                    // Directional moves go one way, not toward a target, so they skip the Move glossary line.
                    if (step.Direction == MoveDirection.None) Add("move");
                    break;
                case StepType.Draw: Add("draw"); break;
                case StepType.Discard: Add("discard"); break;
                case StepType.EnhanceSlot:
                    // Sigils get the sigil reminder text instead of the Slot glossary line.
                    if (!IsSigil(def)) Add("slot");
                    Add(step.Enhancement?.ToString().ToLowerInvariant() ?? "fire");
                    break;
                case StepType.CorpseXp:
                    // XP is self-explanatory, so it gets no reminder entry.
                    Add("corpse");
                    break;
            }
        }
        if (def.TargetRule == TargetRule.Cleave) Add("cleave");
        if (def.TargetRule == TargetRule.NearestCorpse) Add("corpse");
        if (def.Glossary != null)
            foreach (var g in def.Glossary) Add(g.ToLowerInvariant());
        return terms;
    }

    public List<string> GlossaryLines(CardDef def)
    {
        var lines = new List<string>();
        foreach (var term in GlossaryTerms(def))
            lines.Add(Loc.T("glossary." + term));
        return lines;
    }

    /// <summary>Short note shown in the main tooltip below the banners. Heal cards get "Restores health."</summary>
    public string MainNote(CardDef def)
    {
        return def.Steps.Any(s => s.Type == StepType.Heal) ? Loc.T("ui.tooltip_heal_note") : "";
    }

    /// <summary>Reminder entries for the side tooltip. Sigils start with the sigil/slot text, then the glossary lines.</summary>
    public List<(string Term, string Text)> ReminderEntries(CardDef def)
    {
        var entries = new List<(string Term, string Text)>();
        if (IsSigil(def)) entries.Add(("sigil", Loc.T("ui.tooltip_sigil_slot")));
        foreach (var term in GlossaryTerms(def))
            entries.Add((term, Loc.T("glossary." + term)));
        return entries;
    }

    public List<string> ReminderLines(CardDef def)
    {
        var lines = new List<string>();
        foreach (var entry in ReminderEntries(def)) lines.Add(entry.Text);
        return lines;
    }

    /// <summary>Icon name for a reminder term, or null when that reminder entry stays text only. Icons live in assets/icons/.</summary>
    public static string? ReminderIcon(string term)
    {
        return term switch
        {
            "damage" => "damage",
            "heal" => "heal",
            "move" => "move",
            "draw" => "draw",
            "discard" => "discard",
            "corpse" => "corpse",
            "fire" => "fire",
            "shock" => "shock",
            "retrigger" => "retrigger",
            "cleave" => "cleave",
            "sigil" => "enhance",
            _ => null
        };
    }

    /// <summary>Short summary used on card faces, for example "Deal 6 damage".</summary>
    public string ShortStep(EffectStep step)
    {
        return step.Type switch
        {
            StepType.Damage => Loc.T("short.damage", step.Amount.ToString()),
            StepType.Heal => Loc.T("short.heal", step.Amount.ToString()),
            StepType.Move => Loc.T("short.move", step.Amount.ToString()),
            StepType.Draw => Loc.T("short.draw", step.Amount.ToString()),
            StepType.Discard => Loc.T("short.discard", step.Amount.ToString()),
            StepType.EnhanceSlot => Loc.T("short.enhance", Loc.T("enhancement." + (step.Enhancement?.ToString().ToLowerInvariant() ?? "fire"))),
            StepType.CorpseXp => Loc.T("short.corpse_xp", step.Amount.ToString()),
            StepType.Align => Loc.T("short.move", step.Amount.ToString()),
            StepType.HoldLane => Loc.T("short.move", step.Amount.ToString()),
            StepType.Flank => Loc.T("short.move", step.Amount.ToString()),
            StepType.Aim => Loc.T("card.archer_aim.name"),
            StepType.LineAttack => Loc.T("short.damage", step.Amount.ToString()),
            StepType.Rush => Loc.T("short.damage", step.Amount.ToString()),
            StepType.Pull => Loc.T("short.move", step.Amount.ToString()),
            _ => step.Type.ToString()
        };
    }
}
