using System.Text.Json;
using Cardomancer.Core;

namespace Cardomancer.Tests;

internal static class Program
{
    private static int _passed;
    private static int _failed;
    private static string _root = "";
    private static GameData _baseData = null!;
    private static Loc _loc = null!;

    private static int Main()
    {
        _root = FindRepoRoot();
        _loc = Loc.FromJson(File.ReadAllText(Path.Combine(_root, "translations", "en.json")));
        _baseData = GameData.Load(
            File.ReadAllText(Path.Combine(_root, "data", "balance.json")),
            File.ReadAllText(Path.Combine(_root, "data", "cards.json")));

        Run("data and localization", DataAndLocalization);
        Run("plural forms in tooltip text", PluralForms);
        Run("new game setup", NewGameSetup);
        Run("starting slots and draw pile split", StartingSlots);
        Run("directional movement cards", DirectionalMovement);
        Run("movement and sigil tooltip text", MovementAndSigilText);
        Run("reminder entries and keywords", ReminderEntries);
        Run("draw rules and reshuffle", DrawRules);
        Run("draw effects wait for next turn", DrawEffectWaits);
        Run("slot placement and swap", SlotPlacement);
        Run("end turn order and player/enemy phases", EndTurnOrder);
        Run("effect steps run in order and skip invalid targets", EffectSteps);
        Run("discard step", DiscardStep);
        Run("enhancement stacking and replacement", EnhancementStacking);
        Run("fire enhancement", FireEnhancement);
        Run("shock enhancement", ShockEnhancement);
        Run("retrigger enhancement", RetriggerEnhancement);
        Run("enhance sigils through slot resolution", EnhannceSigils);
        Run("target rules: nearest and cleave", TargetRules);
        Run("enemy base rule movement", EnemyBaseRule);
        Run("enemy uses same slot and enhancement rules", EnemySameRules);
        Run("enemy death, corpse and pending action cleanup", EnemyDeath);
        Run("corpse blocks movement and can be destroyed", CorpseRules);
        Run("player and enemy attacks destroy corpses", CorpseDestruction);
        Run("win and card reward", WinAndReward);
        Run("lose at zero health", LoseCondition);
        Run("save and resume round determinism", SaveAndResume);
        Run("save version check and file roundtrip", SaveVersion);
        Run("preview turn uses a copy", PreviewTurn);
        Run("deck requirements", DeckRequirements);
        Run("test level layout and low health", TestLevelLayout);
        Run("enemy pattern cycle and intents", PatternCycleAndIntents);
        Run("archer arrow line, blocking and dodge", ArcherArrow);
        Run("charger lane mark and rush", ChargerRush);
        Run("hooker line mark and pull", HookerPull);
        Run("preview shows intents without changing state", PreviewWarnings);

        Console.WriteLine();
        Console.WriteLine($"Tests passed: {_passed}, failed: {_failed}");
        return _failed == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------ harness

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            _passed++;
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine($"[FAIL] {name}: {ex.Message}");
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void Eq<T>(T actual, T expected, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(actual, expected))
            throw new Exception($"{message} (expected: {expected}, actual: {actual})");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "data", "balance.json")) &&
                File.Exists(Path.Combine(dir.FullName, "translations", "en.json")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new Exception("Repository root with data/ not found.");
    }

    private static GameEngine EngineWith(params CardDef[] extraCards)
    {
        var balance = new BalanceData
        {
            GridWidth = _baseData.Balance.GridWidth,
            GridHeight = _baseData.Balance.GridHeight,
            Slots = _baseData.Balance.Slots,
            BaseDraw = _baseData.Balance.BaseDraw,
            EnemyMoveToward = _baseData.Balance.EnemyMoveToward,
            RewardChoices = _baseData.Balance.RewardChoices,
            MaxEnhanceCharges = _baseData.Balance.MaxEnhanceCharges,
            Enhancements = new EnhancementNumbers
            {
                FireBonusDamage = _baseData.Balance.Enhancements.FireBonusDamage,
                ShockDamage = _baseData.Balance.Enhancements.ShockDamage
            },
            Player = new PlayerSetup
            {
                Id = _baseData.Balance.Player.Id,
                NameKey = _baseData.Balance.Player.NameKey,
                Art = _baseData.Balance.Player.Art,
                Hp = _baseData.Balance.Player.Hp,
                X = _baseData.Balance.Player.X,
                Y = _baseData.Balance.Player.Y
            },
            Enemies = _baseData.Balance.Enemies.Select(e => new EnemySetup { Id = e.Id, Template = e.Template, X = e.X, Y = e.Y }).ToList()
        };
        var file = new CardDataFile
        {
            Cards = _baseData.CardsFile.Cards.Concat(extraCards).ToList(),
            StartingDeck = _baseData.CardsFile.StartingDeck.ToList(),
            StartingSlots = _baseData.CardsFile.StartingSlots.ToList(),
            EnemyTemplates = _baseData.CardsFile.EnemyTemplates.ToDictionary(kv => kv.Key, kv => kv.Value),
            RewardPool = _baseData.CardsFile.RewardPool.ToList()
        };
        return new GameEngine(GameData.FromData(balance, file), _loc);
    }

    private static GameEngine Engine => new(_baseData, _loc);

    private static ActorState PlayerOf(GameState s) => s.Actors.First(a => a.Kind == ActorKinds.Player);
    private static ActorState EnemyOf(GameState s, int index = 0) => s.Actors.Where(a => a.Kind == ActorKinds.Enemy).ElementAt(index);

    /// <summary>All cards in a player's run: hand, draw pile, discard pile, and filled slots.</summary>
    private static List<CardInstance> PlayerCards(ActorState player)
    {
        var list = player.Hand.Concat(player.DrawPile).Concat(player.Discard).ToList();
        foreach (var slot in player.Slots)
            if (slot.Card != null) list.Add(slot.Card);
        return list;
    }

    private static void ClearCards(ActorState a)
    {
        a.Hand.Clear();
        a.DrawPile.Clear();
        a.Discard.Clear();
        foreach (var slot in a.Slots)
        {
            slot.Card = null;
            slot.Enhancement = null;
            slot.Charges = 0;
        }
        a.PendingDraw = 0;
    }

    private static CardInstance NewCard(GameState s, string defId) => new() { Uid = s.NextUid++, DefId = defId };

    private static CardInstance PutInSlot(GameState s, ActorState actor, int slot, string defId)
    {
        var card = NewCard(s, defId);
        actor.Slots[slot].Card = card;
        return card;
    }

    private static CardDef CardDef(string id, TargetRule rule, int range, params EffectStep[] steps) => new()
    {
        Id = id,
        NameKey = "card." + id + ".name",
        Rarity = "Common",
        Art = "damage",
        TargetRule = rule,
        Range = range,
        Steps = steps.ToList()
    };

    private static EffectStep Step(StepType type, int amount, EnhancementType? enhancement = null) => new()
    {
        Type = type,
        Amount = amount,
        Enhancement = enhancement
    };

    private static GameState SinglePlayerState(GameEngine engine, ulong seed = 12345)
    {
        var s = engine.NewGame(seed);
        // Keep only player and the first enemy for focused tests.
        var firstEnemy = s.Actors.First(a => a.Kind == ActorKinds.Enemy);
        s.Actors.RemoveAll(a => a.Kind == ActorKinds.Enemy && !ReferenceEquals(a, firstEnemy));
        s.Corpses.Clear();
        return s;
    }

    // ------------------------------------------------------------------ tests

    private static void DataAndLocalization()
    {
        foreach (var card in _baseData.CardsFile.Cards)
        {
            Assert(_loc.Has(card.NameKey), $"Missing name key {card.NameKey}");
            Assert(card.Steps.Count > 0, $"Card {card.Id} has no steps");
            var text = new CardText(_baseData, _loc);
            Assert(!text.TargetLine(card).StartsWith("target."), $"Missing target text for {card.Id}");
            foreach (var line in text.StepLines(card))
                Assert(!line.StartsWith("step."), $"Missing step text for {card.Id}: {line}");
            foreach (var line in text.GlossaryLines(card))
                Assert(!line.StartsWith("glossary."), $"Missing glossary text for {card.Id}: {line}");
            Assert(!text.Rarity(card).StartsWith("rarity."), $"Missing rarity text for {card.Id}");
        }
        foreach (var key in new[] { "ui.end_turn", "ui.preview_turn", "ui.draw_pile", "ui.discard_pile", "ui.reward_title", "glossary.burn", "glossary.discard" })
            Assert(_loc.Has(key), $"Missing UI key {key}");
        Assert(_loc.T("glossary.burn").Contains("run deck"), "Burn glossary must say it removes a card from the run deck");
        Assert(_loc.T("glossary.discard").Contains("discard pile"), "Discard glossary must mention the discard pile");
        // All event keys used by the engine must exist.
        foreach (var key in new[] { "event.turn_start", "event.draw", "event.reshuffle", "event.discard_hand", "event.play_card", "event.damage", "event.heal", "event.move", "event.pending_draw", "event.discard_card", "event.enhance", "event.corpse_xp", "event.corpse_destroyed", "event.fire_bonus", "event.shock", "event.retrigger", "event.act", "event.place", "event.death", "event.player_down", "event.enemy_phase", "event.win", "event.lost", "event.aim", "event.pull", "event.miss" })
            Assert(_loc.Has(key), $"Missing event key {key}");
    }

    private static void PluralForms()
    {
        var loc = Loc.FromJson("{\"test.steps\":\"Move {0:step|steps}.\",\"test.charges\":\"Add {1:charge|charges} of {0} to this slot.\"}");
        Eq(loc.T("test.steps", 1), "Move 1 step.", "singular for 1");
        Eq(loc.T("test.steps", 0), "Move 0 steps.", "plural for 0");
        Eq(loc.T("test.steps", 2), "Move 2 steps.", "plural for 2");
        Eq(loc.T("test.steps", 10), "Move 10 steps.", "plural for 10");
        Eq(loc.T("test.steps", "1"), "Move 1 step.", "singular for string 1");
        Eq(loc.T("test.steps", "12"), "Move 12 steps.", "plural for string 12");
        Eq(loc.T("test.charges", "Fire", 1), "Add 1 charge of Fire to this slot.", "other placeholder kept with singular");
        Eq(loc.T("test.charges", "Fire", 3), "Add 3 charges of Fire to this slot.", "other placeholder kept with plural");
        Eq(Loc.FillPlurals("{0:tile|tiles}", 1), "1 tile", "helper singular");
        Eq(Loc.FillPlurals("{0:tile|tiles}", 10), "10 tiles", "helper plural");
        var text = new CardText(_baseData, _loc);
        Eq(text.StepText(Step(StepType.Move, 1)), "Move 1 cell toward the target.", "real move 1");
        Eq(text.StepText(Step(StepType.Move, 2)), "Move 2 cells toward the target.", "real move 2");
        Eq(text.StepText(new EffectStep { Type = StepType.Move, Amount = 1, Direction = MoveDirection.Forward }), "Move 1 cell forward.", "directional singular");
        Eq(text.StepText(new EffectStep { Type = StepType.Move, Amount = 2, Direction = MoveDirection.Left }), "Move 2 cells left.", "directional plural");
        Eq(text.StepText(new EffectStep { Type = StepType.Move, Amount = 10, Direction = MoveDirection.Right }), "Move 10 cells right.", "directional plural 10");
        Eq(text.StepText(Step(StepType.EnhanceSlot, 1, EnhancementType.Fire)), "Add 1 charge of Fire to this slot.", "real enhance 1");
        foreach (var (key, value) in _loc.Texts)
            if (key.StartsWith("step.") || key.StartsWith("target.") || key.StartsWith("glossary."))
                Assert(!value.Contains("(s)"), $"Tooltip string {key} still uses (s)");
    }

    private static void NewGameSetup()
    {
        var engine = Engine;
        var s = engine.NewGame(42);
        Eq(s.Turn, 1, "turn");
        Eq(s.Phase, Phases.Player, "phase");
        Eq(s.SaveVersion, SaveSerializer.CurrentVersion, "save version");
        var p = PlayerOf(s);
        Eq(p.Hand.Count, 7, "player starts with 7 cards");
        Eq(p.MaxHp, 18, "Knevelaar low health");
        Eq(p.Slots.Count, 4, "4 active slots");
        Eq(s.Actors.Count(a => a.Kind == ActorKinds.Enemy), 4, "four enemies in the test level");
        foreach (var e in s.Actors.Where(a => a.Kind == ActorKinds.Enemy))
        {
            var tpl = _baseData.CardsFile.EnemyTemplates[e.Template];
            if (tpl.Deck.Count > 0) Eq(e.Hand.Count, 7, "deck enemy draws 7");
            else
            {
                Eq(e.Hand.Count, 0, "pattern enemy has no hand");
                Assert(tpl.Pattern.Count > 0, "pattern enemy has a repeating pattern");
            }
            Assert(e.MaxHp < p.MaxHp, "enemy weaker than Knevelaar");
        }
        var uids = PlayerCards(p).Select(c => c.Uid).ToList();
        foreach (var a in s.Actors.Where(a => a.Kind == ActorKinds.Enemy))
            uids.AddRange(a.Hand.Concat(a.DrawPile).Select(c => c.Uid));
        Eq(uids.Distinct().Count(), uids.Count, "card uids are unique");
        Eq(PlayerCards(p).Count, _baseData.CardsFile.StartingDeck.Count, "full starting deck");
        Eq(p.Hand.Count + p.DrawPile.Count, _baseData.CardsFile.StartingDeck.Count - 3, "slotted cards are not in hand or draw pile");
        // Same seed -> same shuffle.
        var s2 = engine.NewGame(42);
        var p2 = PlayerOf(s2);
        Eq(string.Join(",", p.Hand.Select(c => c.DefId)), string.Join(",", p2.Hand.Select(c => c.DefId)), "deterministic seed");
    }

    private static void StartingSlots()
    {
        var engine = Engine;
        var s = engine.NewGame(43);
        var p = PlayerOf(s);
        Eq(p.Slots.Count, 4, "4 active slots");
        Eq(p.Slots[0].Card?.DefId, "move_forward", "slot 1 starts with Move Forward");
        Eq(p.Slots[1].Card?.DefId, "move_left", "slot 2 starts with Move Left");
        Eq(p.Slots[2].Card?.DefId, "move_right", "slot 3 starts with Move Right");
        Assert(p.Slots[3].Card == null, "slot 4 starts empty");
        Eq(p.Hand.Count, 7, "hand draws 7 from the rest of the deck");
        Eq(p.DrawPile.Count, _baseData.CardsFile.StartingDeck.Count - 3 - 7, "draw pile holds the remaining cards");
        Eq(p.Discard.Count, 0, "discard starts empty");

        var cards = PlayerCards(p);
        Eq(cards.Count, _baseData.CardsFile.StartingDeck.Count, "all starting deck cards are in the run");
        Eq(cards.Select(c => c.Uid).Distinct().Count(), cards.Count, "no card is duplicated");
        foreach (var group in _baseData.CardsFile.StartingDeck.GroupBy(id => id))
            Eq(cards.Count(c => c.DefId == group.Key), group.Count(), $"correct count of {group.Key}");
        Assert(cards.All(c => c.DefId != "advance"), "advance is not in the player run");
        Eq(cards.Count(c => c.DefId == "move_forward"), 2, "2 Move Forward copies");
        Eq(cards.Count(c => c.DefId == "move_left"), 2, "2 Move Left copies");
        Eq(cards.Count(c => c.DefId == "move_right"), 2, "2 Move Right copies");

        // The slotted movement cards can be swapped like any other slotted card.
        var handCard = p.Hand[0];
        Assert(engine.SwapSlotWithHand(s, 0, 0), "swap slotted movement card with a hand card");
        Eq(p.Slots[0].Card!.Uid, handCard.Uid, "hand card goes into the slot");
        Eq(p.Hand[0].DefId, "move_forward", "slotted card goes to the hand");
        Assert(engine.SendSlotCardToHand(s, 1), "send slotted movement card to hand");
        Assert(p.Slots[1].Card == null, "slot is empty after sending its card to hand");
    }

    private static void DirectionalMovement()
    {
        var engine = Engine;

        GameState Setup(ulong seed, int px, int py, int ex, int ey)
        {
            var state = SinglePlayerState(engine, seed);
            var pl = PlayerOf(state);
            var en = EnemyOf(state);
            ClearCards(pl);
            ClearCards(en);
            pl.X = px;
            pl.Y = py;
            en.X = ex;
            en.Y = ey;
            en.Hp = 99;
            en.MaxHp = 99;
            return state;
        }

        // Move Forward: 1 cell right on screen (+x), toward the enemy side.
        var s1 = Setup(501, 1, 2, 5, 5);
        var p1 = PlayerOf(s1);
        PutInSlot(s1, p1, 0, "move_forward");
        var ev1 = new List<GameEvent>();
        engine.EndTurn(s1, ev1);
        Eq(p1.X, 2, "forward x");
        Eq(p1.Y, 2, "forward y");
        Assert(ev1.Any(ev => ev.Key == "event.move" && ev.Args[0] == "Knevelaar" && ev.Args[1] == "2" && ev.Args[2] == "2"), "forward move event");

        // Move Left: 1 cell up on screen (-y).
        var s2 = Setup(502, 2, 2, 5, 5);
        var p2 = PlayerOf(s2);
        PutInSlot(s2, p2, 0, "move_left");
        engine.EndTurn(s2);
        Eq(p2.X, 2, "left x");
        Eq(p2.Y, 1, "left y");

        // Move Right: 1 cell down on screen (+y).
        var s3 = Setup(503, 2, 2, 5, 5);
        var p3 = PlayerOf(s3);
        PutInSlot(s3, p3, 0, "move_right");
        engine.EndTurn(s3);
        Eq(p3.X, 2, "right x");
        Eq(p3.Y, 3, "right y");

        // Blocked by the board edge.
        var s4 = Setup(504, 5, 2, 0, 5);
        var p4 = PlayerOf(s4);
        PutInSlot(s4, p4, 0, "move_forward");
        var ev4 = new List<GameEvent>();
        engine.EndTurn(s4, ev4);
        Eq(p4.X, 5, "edge blocks forward x");
        Eq(p4.Y, 2, "edge blocks forward y");
        Assert(!ev4.Any(ev => ev.Key == "event.move" && ev.Args[0] == "Knevelaar"), "blocked move emits no move event");

        var s5 = Setup(505, 2, 0, 5, 5);
        var p5 = PlayerOf(s5);
        PutInSlot(s5, p5, 0, "move_left");
        engine.EndTurn(s5);
        Eq(p5.X, 2, "top edge blocks left x");
        Eq(p5.Y, 0, "top edge blocks left y");

        // Blocked by another actor.
        var s6 = Setup(506, 1, 2, 2, 2);
        var p6 = PlayerOf(s6);
        PutInSlot(s6, p6, 0, "move_forward");
        engine.EndTurn(s6);
        Eq(p6.X, 1, "actor blocks forward x");
        Eq(p6.Y, 2, "actor blocks forward y");

        // Blocked by a corpse.
        var s7 = Setup(507, 2, 2, 5, 5);
        var p7 = PlayerOf(s7);
        s7.Corpses.Add(new CorpseState { Id = s7.NextCorpseId++, X = 2, Y = 3, Hp = 1, MaxHp = 1 });
        PutInSlot(s7, p7, 0, "move_right");
        engine.EndTurn(s7);
        Eq(p7.X, 2, "corpse blocks right x");
        Eq(p7.Y, 2, "corpse blocks right y");
    }

    private static void MovementAndSigilText()
    {
        var text = new CardText(_baseData, _loc);
        foreach (var (id, dir, line) in new[]
        {
            ("move_forward", MoveDirection.Forward, "Move 1 cell forward."),
            ("move_left", MoveDirection.Left, "Move 1 cell left."),
            ("move_right", MoveDirection.Right, "Move 1 cell right.")
        })
        {
            var def = _baseData.Card(id);
            Eq(def.TargetRule, TargetRule.None, $"{id} has no target rule");
            Eq(def.Steps[0].Direction, dir, $"{id} direction");
            Eq(text.StepText(def.Steps[0]), line, $"{id} tooltip line");
            Eq(text.TargetLine(def), "", $"{id} has no target line");
            Eq(text.GlossaryLines(def).Count, 0, $"{id} has no glossary lines");
        }
        Eq(_loc.T("card.move_forward.name"), "Move Forward", "forward name");
        Eq(_loc.T("card.move_left.name"), "Move Left", "left name");
        Eq(_loc.T("card.move_right.name"), "Move Right", "right name");

        // Quick Step still auto-targets.
        var quick = _baseData.Card("quick_step");
        Eq(quick.TargetRule, TargetRule.NearestEnemy, "quick_step target rule");
        Eq(quick.Range, 10, "quick_step range");
        Eq(quick.Steps[0].Direction, MoveDirection.None, "quick_step is not directional");
        Eq(text.StepText(quick.Steps[0]), "Move 2 cells toward the target.", "quick_step step text");
        Eq(text.TargetLine(quick), "Nearest enemy in range 10.", "quick_step target line");
        Assert(text.GlossaryLines(quick).Any(l => l.StartsWith("Move:")), "quick_step keeps the Move glossary line");

        // Sigils: no slot glossary line in the card tooltip, and the extra tooltip text exists.
        Assert(_loc.Has("ui.tooltip_sigil_slot"), "extra sigil tooltip text exists");
        foreach (var id in new[] { "flame_sigil", "shock_sigil", "echo_sigil" })
        {
            var def = _baseData.Card(id);
            Assert(CardText.IsSigil(def), $"{id} is a sigil");
            Assert(!text.GlossaryLines(def).Any(l => l.StartsWith("Slot:")), $"{id} card tooltip has no slot explanation");
            Assert(text.GlossaryLines(def).Count > 0, $"{id} keeps its enhancement glossary line");
        }
        Assert(!CardText.IsSigil(_baseData.Card("firebrand")), "firebrand is not a sigil");
    }

    private static void ReminderEntries()
    {
        var text = new CardText(_baseData, _loc);

        // XP never shows as a reminder entry; its translation string stays.
        Assert(!text.GlossaryTerms(_baseData.Card("grave_knowledge")).Contains("xp"), "xp is dropped from reminder terms");
        Assert(!text.ReminderLines(_baseData.Card("grave_knowledge")).Any(l => l == _loc.T("glossary.xp") || l.StartsWith("XP:")), "no XP reminder entry");
        Assert(_loc.Has("glossary.xp"), "glossary.xp stays in translations");

        // Damage is never a reminder entry; Strike, Heavy Strike and Claw get no side panel.
        foreach (var id in new[] { "strike", "heavy_strike", "claw" })
        {
            Assert(!text.GlossaryTerms(_baseData.Card(id)).Contains("damage"), $"{id} has no damage reminder term");
            Eq(text.ReminderLines(_baseData.Card(id)).Count, 0, $"{id} has no reminder entries");
        }

        // Heal is never a reminder entry; Healing Potion and Greater Heal get the short note in the main tooltip instead.
        foreach (var id in new[] { "healing_potion", "greater_heal" })
        {
            Assert(!text.GlossaryTerms(_baseData.Card(id)).Contains("heal"), $"{id} has no heal reminder term");
            Eq(text.ReminderLines(_baseData.Card(id)).Count, 0, $"{id} has no reminder entries");
            Eq(text.MainNote(_baseData.Card(id)), "Restores health.", $"{id} main tooltip heal note");
        }
        Eq(text.MainNote(_baseData.Card("strike")), "", "strike has no main note");
        foreach (var card in _baseData.CardsFile.Cards)
        {
            var terms = text.GlossaryTerms(card);
            Assert(!terms.Contains("damage"), $"{card.Id} reminder terms do not include damage");
            Assert(!terms.Contains("heal"), $"{card.Id} reminder terms do not include heal");
        }

        // Sigils: sigil text first, then the enhancement reminder, and no Slot entry.
        foreach (var (id, term) in new[] { ("flame_sigil", "fire"), ("shock_sigil", "shock"), ("echo_sigil", "retrigger") })
        {
            var lines = text.ReminderLines(_baseData.Card(id));
            Eq(lines.Count, 2, $"{id} reminder count");
            Eq(lines[0], _loc.T("ui.tooltip_sigil_slot"), $"{id} starts with sigil text");
            Eq(lines[1], _loc.T("glossary." + term), $"{id} enhancement reminder");
            Assert(!lines.Any(l => l.StartsWith("Slot:")), $"{id} has no Slot reminder");
        }

        // Firebrand is not a sigil: Slot and Fire reminders, no Damage entry, no sigil text.
        var firebrandTerms = text.GlossaryTerms(_baseData.Card("firebrand"));
        Assert(firebrandTerms.Contains("slot") && firebrandTerms.Contains("fire") && !firebrandTerms.Contains("damage"), "firebrand reminders");
        Assert(!text.ReminderLines(_baseData.Card("firebrand")).Any(l => l.StartsWith("Sigil:")), "firebrand has no sigil text");

        // Cleave and corpse cards get those reminders, without Damage.
        var cleaveTerms = text.GlossaryTerms(_baseData.Card("cleave"));
        Assert(cleaveTerms.Contains("cleave") && !cleaveTerms.Contains("damage"), "cleave card reminders");
        Assert(text.ReminderLines(_baseData.Card("wide_cleave")).Any(l => l.StartsWith("Cleave:")), "wide cleave reminder");
        var corpseTerms = text.GlossaryTerms(_baseData.Card("corpse_shatter"));
        Assert(corpseTerms.Contains("corpse") && corpseTerms.Contains("draw") && !corpseTerms.Contains("damage"), "corpse shatter reminders");
        Assert(text.ReminderLines(_baseData.Card("grave_knowledge")).Any(l => l.StartsWith("Corpse:")), "grave knowledge corpse reminder");

        // Cards with no reminder text get no side panel.
        foreach (var id in new[] { "move_forward", "move_left", "move_right" })
            Eq(text.ReminderLines(_baseData.Card(id)).Count, 0, $"{id} has no reminder entries");

        // Shortened glossary and sigil strings.
        Eq(_loc.T("glossary.heal"), "Heal: restores health.", "short heal glossary");
        Eq(_loc.T("ui.tooltip_heal_note"), "Restores health.", "heal main tooltip note");
        Eq(_loc.T("glossary.move"), "Move: walks toward the target. Other actors and corpses block the way.", "short move glossary");
        Eq(_loc.T("glossary.draw"), "Draw: adds extra cards next turn.", "short draw glossary");
        Eq(_loc.T("glossary.discard"), "Discard: puts a card in the discard pile. When the draw pile is empty, shuffle the discard pile into it.", "short discard glossary");
        Eq(_loc.T("glossary.burn"), "Burn: removes a card from the run deck permanently.", "short burn glossary");
        Eq(_loc.T("glossary.slot"), "Slot: one of the 4 active slots. Its card stays in play and resolves left to right each turn.", "short slot glossary");
        Eq(_loc.T("glossary.fire"), "Fire: adds bonus damage to the card's damage steps. Spends 1 charge when it triggers.", "short fire glossary");
        Eq(_loc.T("glossary.shock"), "Shock: deals extra damage to the card's target before it resolves. Spends 1 charge when it triggers.", "short shock glossary");
        Eq(_loc.T("glossary.retrigger"), "Retrigger: plays the whole card again. Spends 1 charge per extra play.", "short retrigger glossary");
        Eq(_loc.T("glossary.cleave"), "Cleave: also hits every enemy next to the main target.", "short cleave glossary");
        Eq(_loc.T("glossary.corpse"), "Corpse: a defeated enemy leaves a 1 HP corpse on its cell. Corpses block movement and can be destroyed.", "short corpse glossary");
        Eq(_loc.T("ui.tooltip_sigil_slot"), "Sigil: adds charges to its own slot. Slots hold one card and resolve left to right each turn.", "short sigil tooltip text");

        // Reminder entries map to keyword icons; entries without an icon stay text only.
        Eq(CardText.ReminderIcon("damage"), "damage", "damage icon");
        Eq(CardText.ReminderIcon("heal"), "heal", "heal icon");
        Eq(CardText.ReminderIcon("move"), "move", "move icon");
        Eq(CardText.ReminderIcon("draw"), "draw", "draw icon");
        Eq(CardText.ReminderIcon("discard"), "discard", "discard icon");
        Eq(CardText.ReminderIcon("corpse"), "corpse", "corpse icon");
        Eq(CardText.ReminderIcon("fire"), "fire", "fire icon");
        Eq(CardText.ReminderIcon("shock"), "shock", "shock icon");
        Eq(CardText.ReminderIcon("retrigger"), "retrigger", "retrigger icon");
        Eq(CardText.ReminderIcon("cleave"), "cleave", "cleave icon");
        Eq(CardText.ReminderIcon("sigil"), "enhance", "sigil icon");
        Assert(CardText.ReminderIcon("slot") == null, "slot stays text only");
        Assert(CardText.ReminderIcon("burn") == null, "burn stays text only");
        Eq(text.ReminderEntries(_baseData.Card("strike")).Count, 0, "strike has no reminder entries");
        foreach (var (id, term, icon) in new[] { ("flame_sigil", "fire", "fire"), ("shock_sigil", "shock", "shock"), ("echo_sigil", "retrigger", "retrigger") })
        {
            var entries = text.ReminderEntries(_baseData.Card(id));
            Eq(entries[0].Term, "sigil", $"{id} first entry term");
            Eq(CardText.ReminderIcon(entries[0].Term), "enhance", $"{id} sigil icon");
            Eq(entries[1].Term, term, $"{id} second entry term");
            Eq(CardText.ReminderIcon(entries[1].Term), icon, $"{id} enhancement icon");
        }
        var firebrandEntries = text.ReminderEntries(_baseData.Card("firebrand"));
        Eq(firebrandEntries.Count, 2, "firebrand entry count");
        Assert(firebrandEntries.Any(e => e.Term == "slot" && CardText.ReminderIcon(e.Term) == null), "firebrand slot entry is text only");
        Assert(!firebrandEntries.Any(e => e.Term == "damage"), "firebrand has no damage entry");
        Assert(firebrandEntries.Any(e => e.Term == "fire" && CardText.ReminderIcon(e.Term) == "fire"), "firebrand fire icon");
        var corpseEntries = text.ReminderEntries(_baseData.Card("corpse_shatter"));
        Assert(corpseEntries.Any(e => e.Term == "corpse" && CardText.ReminderIcon(e.Term) == "corpse"), "corpse shatter corpse icon");
        Assert(corpseEntries.Any(e => e.Term == "draw" && CardText.ReminderIcon(e.Term) == "draw"), "corpse shatter draw icon");
        Assert(!corpseEntries.Any(e => e.Term == "damage"), "corpse shatter has no damage entry");
        foreach (var card in _baseData.CardsFile.Cards)
            foreach (var entry in text.ReminderEntries(card))
            {
                string? iconName = CardText.ReminderIcon(entry.Term);
                if (iconName == null) continue;
                Assert(File.Exists(Path.Combine(_root, "assets", "icons", iconName + ".svg")), $"Icon file missing for reminder '{entry.Term}': {iconName}.svg");
            }

        // TooltipStyle.Keywords contains every reminder keyword.
        var reminderKeywords = new[] { "sigil", "damage", "heal", "move", "draw", "discard", "burn", "slot", "fire", "shock", "retrigger", "cleave", "corpse" };
        var keywords = ReadTooltipKeywords();
        foreach (var keyword in reminderKeywords)
            Assert(keywords.Contains(keyword), $"TooltipStyle.Keywords is missing '{keyword}'");

        // Every glossary entry (except hidden XP) starts with a keyword.
        foreach (var (key, value) in _loc.Texts)
        {
            if (!key.StartsWith("glossary.") || key == "glossary.xp") continue;
            string lead = value.Split(':')[0].Trim();
            Assert(keywords.Contains(lead), $"TooltipStyle.Keywords is missing glossary lead '{lead}'");
        }

        // Every reminder line starts with a keyword at the start of the entry.
        foreach (var card in _baseData.CardsFile.Cards)
            foreach (var line in text.ReminderLines(card))
            {
                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                string lead = line[..colon].Trim();
                Assert(keywords.Contains(lead), $"Reminder lead '{lead}' for {card.Id} is not in TooltipStyle.Keywords");
            }
    }

    private static HashSet<string> ReadTooltipKeywords()
    {
        string src = File.ReadAllText(Path.Combine(_root, "src", "TooltipStyle.cs"));
        int idx = src.IndexOf("Keywords =", StringComparison.Ordinal);
        if (idx < 0) throw new Exception("TooltipStyle.Keywords not found");
        int start = src.IndexOf('{', idx);
        int end = start < 0 ? -1 : src.IndexOf("};", start, StringComparison.Ordinal);
        if (start < 0 || end < 0) throw new Exception("TooltipStyle.Keywords block not found");
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(src[start..end], "\"([^\"]+)\""))
            set.Add(m.Groups[1].Value);
        return set;
    }

    private static void DrawRules()
    {
        var engine = Engine;
        var s = engine.NewGame(7);
        var p = PlayerOf(s);
        ClearCards(p);
        // 9 cards: 4 in draw pile, 5 in discard, empty hand.
        for (int i = 0; i < 4; i++) p.DrawPile.Add(NewCard(s, "strike"));
        for (int i = 0; i < 5; i++) p.Discard.Add(NewCard(s, "strike"));

        var events = new List<GameEvent>();
        engine.StartNextTurn(s, events);
        Eq(p.Hand.Count, 7, "draws 7 (4 from draw pile, 3 after shuffle)");
        Eq(p.DrawPile.Count, 2, "draw pile after shuffle");
        Eq(p.Discard.Count, 0, "discard shuffled into draw pile");
        Assert(events.Any(e => e.Key == "event.reshuffle"), "reshuffle event");
        Eq(s.Turn, 2, "turn advanced");

        // Draw pile empty and discard also empty: draw what exists.
        ClearCards(p);
        p.Hand.Add(NewCard(s, "strike"));
        p.Hand.Add(NewCard(s, "strike"));
        p.Discard.Add(NewCard(s, "strike"));
        engine.StartNextTurn(s);
        Eq(p.Hand.Count, 3, "draws all available cards");
        Eq(p.DrawPile.Count, 0, "empty draw pile");
        Eq(p.Discard.Count, 0, "empty discard");
    }

    private static void DrawEffectWaits()
    {
        var drawCard = CardDef("test_draw2", TargetRule.Self, 0, Step(StepType.Draw, 2));
        var engine = EngineWith(drawCard);
        var s = SinglePlayerState(engine, 5);
        var p = PlayerOf(s);
        ClearCards(p);
        for (int i = 0; i < 10; i++) p.DrawPile.Add(NewCard(s, "strike"));
        PutInSlot(s, p, 0, "test_draw2");

        var events = new List<GameEvent>();
        Assert(engine.EndTurn(s, events), "EndTurn accepted");
        Eq(s.Phase, Phases.RoundComplete, "round complete");
        Eq(p.PendingDraw, 2, "pending draw waits");
        Eq(p.Hand.Count, 0, "no card drawn during EndTurn");

        engine.StartNextTurn(s, events);
        Eq(s.Turn, 2, "turn 2");
        Eq(p.Hand.Count, 9, "base draw 7 + 2 pending");
        Eq(p.PendingDraw, 0, "pending draw reset");
    }

    private static void SlotPlacement()
    {
        var engine = Engine;
        var s = engine.NewGame(11);
        var p = PlayerOf(s);
        ClearCards(p);
        for (int i = 0; i < 3; i++) p.Hand.Add(NewCard(s, "strike"));
        var firstId = p.Hand[0].Uid;
        var secondId = p.Hand[1].Uid;

        Assert(!engine.PlaceCardFromHand(s, 5, 0), "invalid hand index rejected");
        Assert(!engine.PlaceCardFromHand(s, 0, 9), "invalid slot index rejected");
        Assert(engine.PlaceCardFromHand(s, 0, 1), "place first card");
        Eq(p.Hand.Count, 2, "hand after place");
        Eq(p.Slots[1].Card!.Uid, firstId, "slot holds placed card");

        // Dropping onto an occupied slot swaps: the old card returns to hand.
        Assert(engine.PlaceCardFromHand(s, 0, 1), "swap into occupied slot");
        Eq(p.Slots[1].Card!.Uid, secondId, "new card in slot");
        Eq(p.Hand.Count, 2, "hand count unchanged by swap");
        Assert(p.Hand.Any(c => c.Uid == firstId), "old card returned to hand");

        // Enhancements stay on the slot through swaps and stay visible on empty slots.
        p.Slots[1].Enhancement = EnhancementType.Fire;
        p.Slots[1].Charges = 2;
        Assert(engine.PlaceCardFromHand(s, 0, 1), "second swap");
        Eq(p.Slots[1].Enhancement, EnhancementType.Fire, "enhancement stays on slot after swap");
        Eq(p.Slots[1].Charges, 2, "charges stay on slot after swap");
        p.Slots[1].Card = null;
        Eq(p.Slots[1].Enhancement, EnhancementType.Fire, "enhancement stays on empty slot");
        Eq(p.Slots[1].Charges, 2, "charges stay on empty slot");

        // Sending a slotted card to the hand empties the slot and keeps the enhancement.
        var outCard = NewCard(s, "strike");
        p.Slots[2].Card = outCard;
        p.Slots[2].Enhancement = EnhancementType.Shock;
        p.Slots[2].Charges = 1;
        int handBefore = p.Hand.Count;
        Assert(engine.SendSlotCardToHand(s, 2), "send slot card to hand");
        Assert(p.Slots[2].Card == null, "slot is empty after sending to hand");
        Eq(p.Hand[^1].Uid, outCard.Uid, "slot card added to the end of the hand");
        Eq(p.Hand.Count, handBefore + 1, "hand grows by one");
        Eq(p.Slots[2].Enhancement, EnhancementType.Shock, "enhancement stays on slot after sending card to hand");
        Assert(!engine.SendSlotCardToHand(s, 2), "cannot send from an empty slot");

        // Swapping two occupied slots swaps their cards and keeps enhancements on the slots.
        var cardA = NewCard(s, "strike");
        var cardB = NewCard(s, "strike");
        p.Slots[0].Card = cardA;
        p.Slots[0].Enhancement = EnhancementType.Fire;
        p.Slots[0].Charges = 2;
        p.Slots[1].Card = cardB;
        p.Slots[1].Enhancement = null;
        p.Slots[1].Charges = 0;
        p.Slots[2].Card = null;
        int handCountBeforeSwap = p.Hand.Count;
        Assert(engine.SwapSlots(s, 0, 1), "swap cards in two occupied slots");
        Eq(p.Slots[0].Card!.Uid, cardB.Uid, "second card moved to first slot");
        Eq(p.Slots[1].Card!.Uid, cardA.Uid, "first card moved to second slot");
        Eq(p.Slots[0].Enhancement, EnhancementType.Fire, "enhancement stays on slot after slot swap");
        Eq(p.Slots[0].Charges, 2, "charges stay on slot after slot swap");
        Eq(p.Slots[1].Enhancement, null, "other slot keeps its own enhancement");
        Eq(p.Hand.Count, handCountBeforeSwap, "hand unchanged by slot swap");
        Assert(!engine.SwapSlots(s, 0, 0), "cannot swap a slot with itself");
        Assert(!engine.SwapSlots(s, 0, 2), "cannot swap with an empty slot");
        Assert(!engine.SwapSlots(s, 0, 9), "cannot swap with an invalid slot");

        s.Phase = Phases.RoundComplete;
        Assert(!engine.SendSlotCardToHand(s, 0), "cannot send to hand outside player phase");
        Assert(!engine.PlaceCardFromHand(s, 0, 0), "cannot place outside player phase");
        Assert(!engine.SwapSlots(s, 0, 1), "cannot swap slots outside player phase");
    }

    private static void EndTurnOrder()
    {
        var engine = Engine;
        var s = SinglePlayerState(engine, 9);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        e.X = 5;
        e.Y = 5;
        p.X = 0;
        p.Y = 0;
        for (int i = 0; i < 3; i++) p.Hand.Add(NewCard(s, "healing_potion"));
        PutInSlot(s, e, 0, "claw");
        e.Slots[0].Card = null;
        e.Hand.Add(NewCard(s, "claw"));
        p.Hp = 20;
        PutInSlot(s, p, 3, "healing_potion");
        PutInSlot(s, p, 0, "strike"); // heals first? strike has no target at (0,0)

        var events = new List<GameEvent>();
        Assert(engine.EndTurn(s, events), "EndTurn ok");
        Eq(p.Hand.Count, 0, "unplayed hand discarded before resolution");
        Eq(p.Discard.Count, 3, "hand cards in discard");
        var playEvents = events.Where(ev => ev.Key == "event.play_card").ToList();
        Assert(playEvents.Count >= 2, "player plays slot cards");
        Eq(playEvents[0].Args[1], "Strike", "slot 0 resolves first");
        Eq(playEvents[1].Args[1], "Healing Potion", "slot 3 resolves after slot 0");
        int enemyPhaseIdx = events.FindIndex(ev => ev.Key == "event.enemy_phase");
        int actIdx = events.FindIndex(ev => ev.Key == "event.act");
        Assert(enemyPhaseIdx > 0 && actIdx > enemyPhaseIdx, "enemy phase after player slots");
        Assert(events.Any(ev => ev.Key == "event.place"), "enemy places a card from hand");
        var enemyPlay = events.Skip(enemyPhaseIdx).First(ev => ev.Key == "event.play_card");
        Assert(enemyPlay.Args[0] == "Ghoul", "enemy plays after player");
        Eq(s.Phase, Phases.RoundComplete, "round complete after enemy phase");
        Eq(e.Hand.Count, 0, "enemy hand discarded after activation");
    }

    private static void EffectSteps()
    {
        var twin = CardDef("test_twin", TargetRule.NearestEnemy, 1,
            Step(StepType.Damage, 3), Step(StepType.Damage, 3));
        var missDraw = CardDef("test_miss_draw", TargetRule.NearestEnemy, 1,
            Step(StepType.Damage, 5), Step(StepType.Draw, 1));
        var drain = CardDef("test_drain", TargetRule.NearestEnemy, 1,
            Step(StepType.Damage, 5), Step(StepType.Heal, 3));
        var engine = EngineWith(twin, missDraw, drain);
        var s = SinglePlayerState(engine, 21);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 1;
        p.Y = 1;
        e.X = 2;
        e.Y = 1;
        e.Hp = 50;
        e.MaxHp = 50;
        p.Hp = 10;
        // Enemy deck is empty so it only places its one card? Keep its hand and slots empty.
        PutInSlot(s, p, 0, "test_twin");
        PutInSlot(s, p, 1, "test_drain");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        // twin hits twice (6), drain hits 5 then heals 3 -> enemy loses 11, player heals 3.
        Eq(e.Hp, 39, "repeated steps and ordered steps resolved");
        Eq(p.Hp, 13, "heal step heals");
        int lastTwinDamage = events.FindLastIndex(ev => ev.Key == "event.damage" && ev.Args[2] == "Ghoul" && ev.Args[1] == "3");
        Assert(lastTwinDamage >= 0, "two 3-damage steps");
        int drainHeal = events.FindIndex(ev => ev.Key == "event.heal");
        int drainDamage = events.FindLastIndex(ev => ev.Key == "event.damage" && ev.Args[1] == "5");
        Assert(drainDamage >= 0 && drainHeal > drainDamage, "heal step runs after damage step");

        // Step without a valid target is skipped, later steps still run.
        var s2 = SinglePlayerState(engine, 22);
        var p2 = PlayerOf(s2);
        var e2 = EnemyOf(s2);
        ClearCards(p2);
        ClearCards(e2);
        p2.X = 0;
        p2.Y = 0;
        e2.X = 5;
        e2.Y = 5;
        PutInSlot(s2, p2, 0, "test_miss_draw");
        engine.EndTurn(s2);
        Eq(e2.Hp, 9, "no target: damage skipped");
        Eq(p2.PendingDraw, 1, "next step still runs");
    }

    private static void DiscardStep()
    {
        var filter = CardDef("test_filter", TargetRule.Self, 0, Step(StepType.Discard, 2));
        filter.NameKey = "card.tactician.name"; // reuse existing translation key
        var engine = EngineWith(filter);
        var s = SinglePlayerState(engine, 31);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        e.X = 5;
        e.Y = 5;
        e.Hp = 50;
        e.MaxHp = 50;
        // Enemy fills all 4 slots so 3 cards stay in hand during resolution.
        PutInSlot(s, e, 0, "test_filter");
        PutInSlot(s, e, 1, "shamble");
        PutInSlot(s, e, 2, "shamble");
        PutInSlot(s, e, 3, "shamble");
        for (int i = 0; i < 3; i++) e.Hand.Add(NewCard(s, "shamble"));
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        int discardEvents = events.Count(ev => ev.Key == "event.discard_card");
        Eq(discardEvents, 2, "discard step discards 2 random cards");
        Eq(e.Discard.Count, 3, "2 discarded by step + 1 remaining hand card");
        Eq(e.Hand.Count, 0, "hand empty after enemy activation");
    }

    private static void EnhancementStacking()
    {
        var slot = new SlotState { Enhancement = EnhancementType.Fire, Charges = 2 };
        GameEngine.ApplyEnhancement(slot, EnhancementType.Fire, 1, 9);
        Eq(slot.Enhancement, EnhancementType.Fire, "same type keeps type");
        Eq(slot.Charges, 3, "same type adds charges");
        GameEngine.ApplyEnhancement(slot, EnhancementType.Shock, 1, 9);
        Eq(slot.Enhancement, EnhancementType.Shock, "different type replaces");
        Eq(slot.Charges, 1, "different type starts at 1 charge");
        GameEngine.ApplyEnhancement(slot, EnhancementType.Shock, 5, 9);
        Eq(slot.Charges, 6, "charges add");
        GameEngine.ApplyEnhancement(slot, EnhancementType.Shock, 9, 9);
        Eq(slot.Charges, 9, "charges capped by editable max");
    }

    private static void FireEnhancement()
    {
        var engine = Engine;
        var s = SinglePlayerState(engine, 41);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 1;
        p.Y = 1;
        e.X = 2;
        e.Y = 1;
        e.Hp = 60;
        e.MaxHp = 60;
        p.Slots[0].Enhancement = EnhancementType.Fire;
        p.Slots[0].Charges = 2;
        PutInSlot(s, p, 0, "strike");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        // Strike 6 + Fire 2 = 8; one charge spent.
        Assert(events.Any(ev => ev.Key == "event.fire_bonus"), "fire triggers");
        Eq(p.Slots[0].Charges, 1, "fire spent one charge");
        Eq(e.Hp, 52, "strike 6 + fire bonus 2");
    }

    private static void ShockEnhancement()
    {
        var engine = Engine;
        var s = SinglePlayerState(engine, 42);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 1;
        p.Y = 1;
        e.X = 2;
        e.Y = 1;
        e.Hp = 60;
        e.MaxHp = 60;
        p.Slots[0].Enhancement = EnhancementType.Shock;
        p.Slots[0].Charges = 1;
        PutInSlot(s, p, 0, "strike");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        Eq(e.Hp, 60 - 3 - 6, "shock 3 then strike 6");
        Eq(p.Slots[0].Charges, 0, "shock spent one charge");
        int shockIdx = events.FindIndex(ev => ev.Key == "event.shock");
        int strikeDmgIdx = events.FindIndex(ev => ev.Key == "event.damage" && ev.Args[1] == "6");
        Assert(shockIdx >= 0 && strikeDmgIdx > shockIdx, "shock resolves before card steps");

        // Fire is not spent on a card without damage steps.
        engine.StartNextTurn(s);
        p.Slots[0].Enhancement = EnhancementType.Fire;
        p.Slots[0].Charges = 1;
        p.Slots[0].Card = null;
        PutInSlot(s, p, 0, "healing_potion");
        engine.EndTurn(s);
        Eq(p.Slots[0].Charges, 1, "fire not spent on non-damage card");

        // Shock is not spent when there is no valid target.
        var s2 = SinglePlayerState(engine, 43);
        var p2 = PlayerOf(s2);
        var e2 = EnemyOf(s2);
        ClearCards(p2);
        ClearCards(e2);
        p2.X = 0;
        p2.Y = 0;
        e2.X = 5;
        e2.Y = 5;
        p2.Slots[0].Enhancement = EnhancementType.Shock;
        p2.Slots[0].Charges = 2;
        PutInSlot(s2, p2, 0, "strike");
        engine.EndTurn(s2);
        Eq(p2.Slots[0].Charges, 2, "shock not spent without a target");
    }

    private static void RetriggerEnhancement()
    {
        var engine = Engine;
        var s = SinglePlayerState(engine, 51);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 1;
        p.Y = 1;
        e.X = 2;
        e.Y = 1;
        e.Hp = 100;
        e.MaxHp = 100;
        p.Slots[0].Enhancement = EnhancementType.Retrigger;
        p.Slots[0].Charges = 2;
        PutInSlot(s, p, 0, "strike");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        Eq(e.Hp, 100 - 18, "retrigger 2 plays whole card 3 times");
        Eq(p.Slots[0].Charges, 0, "retrigger charges spent");
        Assert(events.Any(ev => ev.Key == "event.retrigger"), "retrigger event");
    }

    private static void EnhannceSigils()
    {
        var engine = Engine;
        var s = SinglePlayerState(engine, 61);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        e.X = 5;
        e.Y = 5;
        e.Hp = 100;
        e.MaxHp = 100;
        // Flame sigil adds Fire 1 to its own slot.
        PutInSlot(s, p, 0, "flame_sigil");
        engine.EndTurn(s);
        Eq(p.Slots[0].Enhancement, EnhancementType.Fire, "sigil enhances own slot");
        Eq(p.Slots[0].Charges, 1, "charge count");
        // Same type adds charges (keep the sigil in the slot for another turn).
        engine.StartNextTurn(s);
        engine.EndTurn(s);
        Eq(p.Slots[0].Enhancement, EnhancementType.Fire, "still fire");
        Eq(p.Slots[0].Charges, 2, "same type adds charges");
        // Different type replaces with 1 charge, even on an originally empty slot.
        engine.StartNextTurn(s);
        p.Slots[0].Card = null;
        PutInSlot(s, p, 0, "shock_sigil");
        engine.EndTurn(s);
        Eq(p.Slots[0].Enhancement, EnhancementType.Shock, "different type replaces");
        Eq(p.Slots[0].Charges, 1, "replacement charge");
        // Swap a Strike into the Shock slot for next turn.
        engine.StartNextTurn(s);
        var strike = NewCard(s, "strike");
        p.Hand.Add(strike);
        Assert(engine.PlaceCardFromHand(s, p.Hand.Count - 1, 0), "swap sigil for strike");
        p.X = 4;
        p.Y = 4;
        e.X = 5;
        e.Y = 4;
        engine.EndTurn(s);
        Eq(p.Slots[0].Charges, 0, "shock charge spent on strike");
        Eq(e.Hp, 100 - 3 - 6, "shock + strike damage");
    }

    private static void TargetRules()
    {
        var engine = Engine;
        var s = engine.NewGame(71);
        var p = PlayerOf(s);
        var e1 = s.Actors.First(a => a.Id == "enemy_1");
        var e2 = s.Actors.First(a => a.Id == "enemy_2");
        ClearCards(p);
        ClearCards(e1);
        ClearCards(e2);
        p.X = 1;
        p.Y = 1;
        e1.X = 4;
        e1.Y = 1;
        e2.X = 2;
        e2.Y = 2;
        e1.Hp = 20;
        e1.MaxHp = 20;
        e2.Hp = 20;
        e2.MaxHp = 20;
        // Cleave at range 1: nearest is e2? distance to e2 = 2, e1 = 3 -> none in range 1.
        PutInSlot(s, p, 0, "cleave");
        engine.EndTurn(s);
        Eq(e1.Hp, 20, "enemy out of cleave range");
        Eq(e2.Hp, 20, "nearest enemy out of range");

        // Move e2 next to player; put e1 next to e2 (adjacent) so cleave hits both.
        engine.StartNextTurn(s);
        p.Slots[0].Card = null;
        p.X = 1;
        p.Y = 1;
        e2.X = 2;
        e2.Y = 1;
        e1.X = 3;
        e1.Y = 1;
        PutInSlot(s, p, 0, "cleave");
        engine.EndTurn(s);
        Eq(e2.Hp, 20 - 4, "primary target takes cleave damage");
        Eq(e1.Hp, 20 - 4, "adjacent enemy also takes cleave damage");

        // Nearest target with tie-break on id when distances are equal.
        var s2 = SinglePlayerState(engine, 72);
        var p2 = PlayerOf(s2);
        var en = EnemyOf(s2);
        ClearCards(p2);
        ClearCards(en);
        p2.X = 0;
        p2.Y = 0;
        en.X = 1;
        en.Y = 0;
        en.Hp = 20;
        en.MaxHp = 20;
        PutInSlot(s2, p2, 0, "strike");
        engine.EndTurn(s2);
        Eq(en.Hp, 14, "nearest in-range enemy takes strike");
    }

    private static void EnemyBaseRule()
    {
        var engine = Engine;
        // Case 1: moves up to 2 cells and stops where attack can hit (range 1).
        var s = SinglePlayerState(engine, 81);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 1;
        p.Y = 0;
        e.X = 4;
        e.Y = 0;
        p.Hp = 40;
        e.Hand.Add(NewCard(s, "claw"));
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        Eq(e.X, 2, "enemy moved 2 cells and stopped in attack range");
        Eq(e.Y, 0, "same row");
        Eq(p.Hp, 36, "enemy claw hits for 4");
        Assert(events.Count(ev => ev.Key == "event.move" && ev.Args[0] == "Ghoul") == 2, "two move steps");

        // Case 2: stops after 1 cell if attack can already hit there.
        var s2 = SinglePlayerState(engine, 82);
        var p2 = PlayerOf(s2);
        var e2 = EnemyOf(s2);
        ClearCards(p2);
        ClearCards(e2);
        p2.X = 1;
        p2.Y = 0;
        e2.X = 3;
        e2.Y = 0;
        e2.Hand.Add(NewCard(s2, "claw"));
        engine.EndTurn(s2);
        Eq(e2.X, 2, "enemy stops on first cell where attack hits");
        Eq(p2.Hp, 14, "attack hits");

        // Case 3: already in range: no move.
        var s3 = SinglePlayerState(engine, 83);
        var p3 = PlayerOf(s3);
        var e3 = EnemyOf(s3);
        ClearCards(p3);
        ClearCards(e3);
        p3.X = 1;
        p3.Y = 0;
        e3.X = 2;
        e3.Y = 0;
        e3.Hand.Add(NewCard(s3, "claw"));
        engine.EndTurn(s3);
        Eq(e3.X, 2, "no move when already in range");
        Eq(p3.Hp, 14, "attack hits without moving");

        // Case 4: corpse blocks the direct path, enemy goes around.
        var s4 = SinglePlayerState(engine, 84);
        var p4 = PlayerOf(s4);
        var e4 = EnemyOf(s4);
        ClearCards(p4);
        ClearCards(e4);
        p4.X = 1;
        p4.Y = 0;
        e4.X = 4;
        e4.Y = 0;
        s4.Corpses.Add(new CorpseState { Id = s4.NextCorpseId++, X = 3, Y = 0 });
        e4.Hand.Add(NewCard(s4, "claw"));
        engine.EndTurn(s4);
        Assert(!(e4.X == 3 && e4.Y == 0), "enemy never stands on the corpse");
        Eq(e4.X, 3, "enemy moves around via row 1");
        Eq(e4.Y, 1, "enemy detours");
        Eq(p4.Hp, 18, "no attack this turn after detour");
    }

    private static void EnemySameRules()
    {
        var engine = Engine;
        var s = SinglePlayerState(engine, 91);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 1;
        p.Y = 0;
        e.X = 2;
        e.Y = 0;
        e.Slots[0].Enhancement = EnhancementType.Shock;
        e.Slots[0].Charges = 1;
        e.Slots[0].Card = NewCard(s, "claw");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        // Shock 3 + Claw 4 = 7.
        Eq(p.Hp, 18 - 7, "enemy slot enhancement triggers");
        Eq(e.Slots[0].Charges, 0, "enemy shock charge spent");
        Assert(events.Any(ev => ev.Key == "event.shock" && ev.Args[0] == "Ghoul"), "enemy shock event");

        // Enemy slot card stays in play next turn.
        engine.StartNextTurn(s);
        Eq(e.Slots[0].Card!.DefId, "claw", "enemy slot card persists");
    }

    private static void EnemyDeath()
    {
        var engine = Engine;
        var s = engine.NewGame(101);
        var p = PlayerOf(s);
        var e1 = s.Actors.First(a => a.Id == "enemy_1");
        var e2 = s.Actors.First(a => a.Id == "enemy_2");
        foreach (var a in new[] { p, e1, e2 }) ClearCards(a);
        p.X = 1;
        p.Y = 1;
        e1.X = 2;
        e1.Y = 1;
        e2.X = 5;
        e2.Y = 5;
        e1.Hp = 5;
        e2.Hp = 50;
        e2.MaxHp = 50;
        e1.Hand.Add(NewCard(s, "claw"));
        e1.DrawPile.Add(NewCard(s, "claw"));
        e1.Discard.Add(NewCard(s, "claw"));
        e1.Slots[1].Card = NewCard(s, "claw");
        e1.Slots[1].Enhancement = EnhancementType.Fire;
        e1.Slots[1].Charges = 2;
        e1.PendingDraw = 3;
        PutInSlot(s, p, 0, "strike");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);

        Assert(!e1.Alive, "enemy dead");
        Eq(e1.Hand.Count, 0, "enemy hand removed");
        Eq(e1.DrawPile.Count, 0, "enemy deck removed");
        Eq(e1.Discard.Count, 0, "enemy discard removed");
        Assert(e1.Slots.All(sl => sl.Card == null && sl.Enhancement == null && sl.Charges == 0), "enemy slots cleared");
        Eq(e1.PendingDraw, 0, "pending draw cancelled");
        Eq(s.Corpses.Count, 1, "one corpse left");
        Eq(s.Corpses[0].X, 2, "corpse x");
        Eq(s.Corpses[0].Y, 1, "corpse y");
        Eq(s.Corpses[0].Hp, 1, "corpse has 1 HP");
        Assert(!events.Any(ev => ev.Key == "event.act" && ev.Args[0] == "Ghoul"), "dead enemy skipped in turn order");
        Assert(events.Any(ev => ev.Key == "event.act" && ev.Args[0] == "Archer"), "other enemy still acts");
        Eq(s.Phase, Phases.RoundComplete, "round complete while another enemy lives");
    }

    private static void CorpseRules()
    {
        var engine = Engine;
        var s = SinglePlayerState(engine, 111);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 1;
        p.Y = 1;
        e.X = 5;
        e.Y = 5;
        e.Hp = 50;
        e.MaxHp = 50;
        s.Corpses.Add(new CorpseState { Id = s.NextCorpseId++, X = 1, Y = 2, Hp = 1, MaxHp = 1 });
        PutInSlot(s, p, 0, "grave_knowledge");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        Eq(p.Xp, 4, "corpse used to gain XP");
        Eq(s.Corpses.Count, 0, "corpse consumed");
        Assert(events.Any(ev => ev.Key == "event.corpse_xp"), "corpse xp event");
        Eq(p.Hand.Count, 0, "player hand discarded");

        // No nearby corpse: step skipped, nothing gained.
        engine.StartNextTurn(s);
        var xpBefore = p.Xp;
        p.Slots[0].Card = null;
        p.X = 1;
        p.Y = 1;
        PutInSlot(s, p, 0, "grave_knowledge");
        engine.EndTurn(s);
        Eq(p.Xp, xpBefore, "no XP without a nearby corpse");

        // Corpse Shatter card can also destroy a corpse by damage and draws next turn.
        engine.StartNextTurn(s);
        p.Slots[0].Card = null;
        s.Corpses.Add(new CorpseState { Id = s.NextCorpseId++, X = 2, Y = 2, Hp = 1, MaxHp = 1 });
        PutInSlot(s, p, 0, "corpse_shatter");
        var events2 = new List<GameEvent>();
        engine.EndTurn(s, events2);
        Eq(s.Corpses.Count, 0, "corpse destroyed by damage");
        Assert(events2.Any(ev => ev.Key == "event.corpse_destroyed"), "corpse destroyed event");
        Eq(p.PendingDraw, 1, "next step runs after corpse destroyed");
    }

    private static void CorpseDestruction()
    {
        var engine = Engine;

        // Player strike hits an adjacent corpse and destroys it.
        var s = SinglePlayerState(engine, 620);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 1;
        p.Y = 1;
        e.X = 5;
        e.Y = 5;
        e.Hp = 50;
        e.MaxHp = 50;
        s.Corpses.Add(new CorpseState { Id = s.NextCorpseId++, X = 1, Y = 2, Hp = 1, MaxHp = 1 });
        PutInSlot(s, p, 0, "strike");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        Eq(s.Corpses.Count, 0, "player strike destroys the adjacent corpse");
        Assert(events.Any(ev => ev.Key == "event.damage" && ev.Args[2] == "Corpse"), "player strike damages the corpse");
        Assert(events.Any(ev => ev.Key == "event.corpse_destroyed"), "corpse destroyed event from player attack");

        // Enemy arrow destroys a corpse on its line and stops there.
        var s2 = PatternState(engine, 621, "archer", 5, 2, 0, 2);
        var p2 = PlayerOf(s2);
        var e2 = EnemyOf(s2);
        s2.Corpses.Add(new CorpseState { Id = s2.NextCorpseId++, X = 3, Y = 2, Hp = 1, MaxHp = 1 });
        e2.PatternIndex = 2;
        e2.LineDx = -1;
        var events2 = new List<GameEvent>();
        engine.EndTurn(s2, events2);
        Eq(s2.Corpses.Count, 0, "enemy arrow destroys the corpse on its line");
        Assert(events2.Any(ev => ev.Key == "event.corpse_destroyed"), "corpse destroyed event from enemy attack");
        Assert(events2.Any(ev => ev.Key == "event.shot" && ev.Args[0] == "Archer" && ev.Args[3] == "2"), "shot event stops at the corpse cell");
        Assert(!events2.Any(ev => ev.Key == "event.miss"), "arrow hitting a corpse is not a miss");
        Eq(p2.Hp, 18, "player behind the corpse is not hit");

        // Charger rush destroys a corpse in its lane and stops before it.
        var s3 = PatternState(engine, 622, "charger", 3, 2, 0, 3);
        var p3 = PlayerOf(s3);
        var e3 = EnemyOf(s3);
        s3.Corpses.Add(new CorpseState { Id = s3.NextCorpseId++, X = 2, Y = 2, Hp = 1, MaxHp = 1 });
        e3.PatternIndex = 2;
        e3.LineDx = -1;
        engine.EndTurn(s3);
        Eq(s3.Corpses.Count, 0, "charger rush destroys the corpse in its lane");
        Eq(e3.X, 3, "charger stops before the corpse cell");
        Eq(p3.Hp, 18, "player behind the corpse is not hit");

        // Hooker pull snags and destroys a corpse on its line without moving the player.
        var s4 = PatternState(engine, 623, "hooker", 5, 2, 0, 2);
        var p4 = PlayerOf(s4);
        var e4 = EnemyOf(s4);
        s4.Corpses.Add(new CorpseState { Id = s4.NextCorpseId++, X = 3, Y = 2, Hp = 1, MaxHp = 1 });
        e4.PatternIndex = 2;
        e4.LineDx = -1;
        e4.LineDy = 0;
        engine.EndTurn(s4);
        Eq(s4.Corpses.Count, 0, "hooker pull destroys the corpse on its line");
        Eq(p4.X, 0, "player behind the corpse is not pulled x");
        Eq(p4.Y, 2, "player behind the corpse is not pulled y");

        // Cleave hits the primary target and an adjacent corpse.
        var s5 = SinglePlayerState(engine, 624);
        var p5 = PlayerOf(s5);
        var e5 = EnemyOf(s5);
        ClearCards(p5);
        ClearCards(e5);
        p5.X = 1;
        p5.Y = 1;
        e5.X = 2;
        e5.Y = 1;
        e5.Hp = 50;
        e5.MaxHp = 50;
        s5.Corpses.Add(new CorpseState { Id = s5.NextCorpseId++, X = 2, Y = 0, Hp = 1, MaxHp = 1 });
        PutInSlot(s5, p5, 0, "cleave");
        engine.EndTurn(s5);
        Eq(e5.Hp, 46, "cleave hits the enemy");
        Eq(s5.Corpses.Count, 0, "cleave also destroys an adjacent corpse");
    }

    private static void WinAndReward()
    {
        var engine = Engine;
        var s = engine.NewGame(121);
        var p = PlayerOf(s);
        var e1 = s.Actors.First(a => a.Id == "enemy_1");
        var e2 = s.Actors.First(a => a.Id == "enemy_2");
        s.Actors.RemoveAll(a => a.Kind == ActorKinds.Enemy && !ReferenceEquals(a, e1) && !ReferenceEquals(a, e2));
        foreach (var a in new[] { p, e1, e2 }) ClearCards(a);
        p.X = 1;
        p.Y = 1;
        e1.X = 2;
        e1.Y = 1;
        e2.X = 3;
        e2.Y = 1;
        e1.Hp = 4;
        e2.Hp = 4;
        PutInSlot(s, p, 0, "strike");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        Assert(e1.Alive == false, "first enemy dead");
        Assert(e2.Alive, "second enemy alive");
        Eq(s.Phase, Phases.RoundComplete, "round complete");
        engine.StartNextTurn(s);

        // Next turn: only e2 remains. Move next to it and strike.
        p.X = 2;
        p.Y = 1;
        e2.X = 3;
        e2.Y = 1;
        p.Slots[0].Card = null;
        PutInSlot(s, p, 0, "strike");
        // Remove the first corpse so the test is simple.
        s.Corpses.Clear();
        events.Clear();
        engine.EndTurn(s, events);
        Eq(s.Phase, Phases.Won, "room won");
        Assert(!events.Any(ev => ev.Key == "event.enemy_phase"), "no enemy phase after last enemy dies");
        Eq(s.RewardChoices.Count, 3, "3 reward choices");
        Eq(s.RewardChoices.Distinct().Count(), 3, "distinct choices");
        Assert(s.RewardChoices.All(id => _baseData.CardsFile.RewardPool.Contains(id)), "choices from reward pool");
        Assert(events.Any(ev => ev.Key == "event.win"), "win event");
        Assert(!engine.EndTurn(s), "EndTurn rejected after win");
        Assert(!engine.ChooseReward(s, -1), "invalid reward index rejected");
        Assert(!engine.ChooseReward(s, 99), "invalid reward index rejected");
        int discardBefore = p.Discard.Count;
        string chosen = s.RewardChoices[1];
        Assert(engine.ChooseReward(s, 1), "reward chosen");
        Assert(s.RewardChosen, "reward marked chosen");
        Eq(p.Discard.Count, discardBefore + 1, "reward added to run deck");
        Eq(p.Discard[^1].DefId, chosen, "chosen card is in the deck");
        Assert(!engine.ChooseReward(s, 0), "second reward rejected");

        // Reward choice persists in save.
        var restored = SaveSerializer.Deserialize(SaveSerializer.Serialize(s));
        Eq(restored.Phase, Phases.Won, "won phase saved");
        Eq(restored.RewardChosen, true, "reward chosen saved");
        Eq(string.Join(",", restored.RewardChoices), string.Join(",", s.RewardChoices), "reward choices saved");
    }

    private static void LoseCondition()
    {
        var engine = Engine;
        var s = SinglePlayerState(engine, 131);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 1;
        p.Y = 1;
        p.Hp = 2;
        e.X = 2;
        e.Y = 1;
        e.Slots[0].Card = NewCard(s, "claw");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        Eq(p.Hp, 0, "health clamped at 0");
        Assert(!p.Alive, "player dead");
        Eq(s.Phase, Phases.Lost, "lost phase");
        Assert(events.Any(ev => ev.Key == "event.lost"), "lost event");
        Assert(!engine.EndTurn(s), "cannot end turn after loss");
        Assert(!engine.PlaceCardFromHand(s, 0, 0), "cannot play cards after loss");
        Eq(engine.PreviewTurn(s).Count, 0, "no preview after loss");
    }

    private static void SaveAndResume()
    {
        var engine = Engine;
        var s = engine.NewGame(2024);
        var p = PlayerOf(s);
        // Place a card, end the round (no enemies in reach, but enemy phase happens).
        Assert(engine.PlaceCardFromHand(s, 0, 0), "place card");
        engine.EndTurn(s);
        Eq(s.Phase, Phases.RoundComplete, "round complete before save");
        Eq(s.Turn, 1, "still turn 1 before next turn draw");
        string saved = SaveSerializer.Serialize(s);
        Assert(saved.Contains("\"saveVersion\": 1"), "versioned JSON");
        Assert(saved.Contains("\"rngState\""), "random state saved");
        Assert(saved.Contains("\"phase\": \"RoundComplete\""), "round boundary saved");

        // Resume: load the last complete round and draw for the next turn.
        var resumed = SaveSerializer.Deserialize(saved);
        Eq(resumed.Phase, Phases.RoundComplete, "resumed phase");
        engine.StartNextTurn(resumed);
        // Uninterrupted continuation from the same saved state.
        engine.StartNextTurn(s);
        Eq(SaveSerializer.Serialize(resumed), SaveSerializer.Serialize(s), "resumed state equals uninterrupted state");

        // A second save/resume cycle in the middle of play: exact same result.
        var s2 = SaveSerializer.Deserialize(SaveSerializer.Serialize(s));
        string mid = SaveSerializer.Serialize(s2);
        engine.EndTurn(s);
        engine.EndTurn(s2);
        Eq(SaveSerializer.Serialize(s), SaveSerializer.Serialize(s2), "same outcome after resume, round 2");
        Assert(mid != SaveSerializer.Serialize(s2), "state changed");

        // Preview does not change the real RNG state.
        engine.StartNextTurn(s);
        ulong before = s.RngState;
        engine.PreviewTurn(s);
        Eq(s.RngState, before, "preview does not change the real RNG state");
    }

    private static void SaveVersion()
    {
        var engine = Engine;
        var s = engine.NewGame(303);
        string path = Path.Combine(Path.GetTempPath(), "cardomancer_test_save_" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            SaveSerializer.SaveToFile(s, path);
            var loaded = SaveSerializer.LoadFromFile(path);
            Eq(SaveSerializer.Serialize(loaded), SaveSerializer.Serialize(s), "file roundtrip");
            Eq(loaded.SaveVersion, 1, "version 1");
            string bad = File.ReadAllText(path).Replace("\"saveVersion\": 1", "\"saveVersion\": 999");
            bool threw = false;
            try { SaveSerializer.Deserialize(bad); }
            catch (InvalidDataException) { threw = true; }
            Assert(threw, "unknown save version must fail");
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static void PreviewTurn()
    {
        var engine = Engine;
        var s = engine.NewGame(404);
        var p = PlayerOf(s);
        // Make the player able to hit an enemy this turn.
        ClearCards(p);
        p.X = 2;
        p.Y = 2;
        var enemy = s.Actors.First(a => a.Kind == ActorKinds.Enemy);
        enemy.X = 3;
        enemy.Y = 2;
        PutInSlot(s, p, 0, "strike");
        PutInSlot(s, p, 1, "strike");

        string before = SaveSerializer.Serialize(s);
        ulong rngBefore = s.RngState;
        var previewEvents = engine.PreviewTurn(s);
        Assert(previewEvents.Count > 0, "preview produces events");
        Eq(SaveSerializer.Serialize(s), before, "preview does not change state");
        Eq(s.RngState, rngBefore, "preview does not change random state");

        // Actual End Turn + next turn draw gives the same events and state as the preview.
        var actualEvents = new List<GameEvent>();
        engine.EndTurn(s, actualEvents);
        if (s.Phase == Phases.RoundComplete) engine.StartNextTurn(s, actualEvents);
        Eq(string.Join("\n", previewEvents.Select(Format)), string.Join("\n", actualEvents.Select(Format)), "preview events match actual events");
        Assert(SaveSerializer.Serialize(s) != before, "state changed after real turn");
    }

    private static string Format(GameEvent ev)
    {
        var loc = _loc;
        return ev.Key + "|" + string.Join("|", ev.Args);
    }

    private static void DeckRequirements()
    {
        var deck = _baseData.CardsFile.StartingDeck;
        bool Has(TargetRule rule, StepType step) =>
            deck.Any(id => _baseData.Card(id).TargetRule == rule && _baseData.Card(id).Steps.Any(st => st.Type == step));
        Assert(Has(TargetRule.None, StepType.Move), "starting directional movement card");
        foreach (var (id, dir) in new[]
        {
            ("move_forward", MoveDirection.Forward),
            ("move_left", MoveDirection.Left),
            ("move_right", MoveDirection.Right)
        })
        {
            Eq(deck.Count(c => c == id), 2, $"2 copies of {id} in the starting deck");
            var def = _baseData.Card(id);
            Eq(def.TargetRule, TargetRule.None, $"{id} has no target rule");
            Eq(def.Steps.Count, 1, $"{id} has one step");
            Eq(def.Steps[0].Type, StepType.Move, $"{id} is a move");
            Eq(def.Steps[0].Amount, 1, $"{id} moves 1 cell");
            Eq(def.Steps[0].Direction, dir, $"{id} direction");
        }
        Assert(!deck.Contains("advance"), "advance is not in the player starting deck");
        foreach (var (id, def) in _baseData.CardsFile.EnemyTemplates)
        {
            if (def.Deck.Count > 0)
                Assert(def.Deck.Any(cardId =>
                {
                    var d = _baseData.Card(cardId);
                    return d.TargetRule == TargetRule.NearestEnemy && d.Range == 10 &&
                           d.Steps.Count == 1 && d.Steps[0].Type == StepType.Move && d.Steps[0].Amount == 1;
                }), $"enemy {id} has a chase move card");
            else
                Assert(def.Pattern.Count >= 3, $"pattern enemy {id} has a repeating pattern");
        }
        var quick = _baseData.Card("quick_step");
        Eq(quick.TargetRule, TargetRule.NearestEnemy, "quick_step stays auto-targeting");
        Eq(quick.Range, 10, "quick_step range");
        Eq(quick.Steps[0].Amount, 2, "quick_step moves 2");
        Assert(_baseData.CardsFile.RewardPool.Contains("quick_step"), "quick_step is in the reward pool");
        Assert(deck.Any(id =>
        {
            var d = _baseData.Card(id);
            return d.TargetRule == TargetRule.NearestEnemy && d.Steps.Count == 1 && d.Steps[0].Type == StepType.Damage;
        }), "starting single-target attack card");
        Assert(deck.Any(id => _baseData.Card(id).TargetRule == TargetRule.Cleave && _baseData.Card(id).Steps.Any(st => st.Type == StepType.Damage)), "starting cleave card");
        Assert(deck.Any(id => _baseData.Card(id).TargetRule == TargetRule.Self && _baseData.Card(id).Steps.Any(st => st.Type == StepType.Heal)), "starting healing potion card");
        Assert(deck.Any(id => _baseData.Card(id).TargetRule == TargetRule.NearestCorpse && _baseData.Card(id).Steps.Any(st => st.Type == StepType.CorpseXp)), "starting corpse XP card");
        Assert(deck.Any(id => _baseData.Card(id).Steps.Any(st => st.Type == StepType.EnhanceSlot && st.Enhancement == EnhancementType.Fire)), "fire sigil");
        Assert(deck.Any(id => _baseData.Card(id).Steps.Any(st => st.Type == StepType.EnhanceSlot && st.Enhancement == EnhancementType.Shock)), "shock sigil");
        Assert(deck.Any(id => _baseData.Card(id).Steps.Any(st => st.Type == StepType.EnhanceSlot && st.Enhancement == EnhancementType.Retrigger)), "retrigger sigil");
    }

    // ------------------------------------------------------------------ prototype enemies

    private static ActorState AddEnemy(GameState s, string id, string template, int x, int y)
    {
        var tpl = _baseData.CardsFile.EnemyTemplates[template];
        var e = new ActorState
        {
            Id = id,
            Kind = ActorKinds.Enemy,
            Template = template,
            NameKey = tpl.NameKey,
            Art = tpl.Art,
            X = x,
            Y = y,
            Hp = tpl.Hp,
            MaxHp = tpl.Hp
        };
        for (int i = 0; i < _baseData.Balance.Slots; i++) e.Slots.Add(new SlotState());
        s.Actors.Add(e);
        return e;
    }

    private static GameState PatternState(GameEngine engine, ulong seed, string template, int ex, int ey, int px, int py)
    {
        var s = engine.NewGame(seed);
        var p = PlayerOf(s);
        s.Actors.RemoveAll(a => a.Kind == ActorKinds.Enemy);
        s.Corpses.Clear();
        ClearCards(p);
        p.X = px;
        p.Y = py;
        AddEnemy(s, "test_enemy", template, ex, ey);
        return s;
    }

    private static void TestLevelLayout()
    {
        var engine = Engine;
        var s = engine.NewGame(42);
        var p = PlayerOf(s);
        Eq(p.Hp, 18, "player max HP");
        Eq(p.X, 0, "player start x");
        Eq(p.Y, 2, "player start y");
        var templates = s.Actors.Where(a => a.Kind == ActorKinds.Enemy).Select(a => a.Template).ToList();
        Assert(templates.Contains("ghoul"), "test level has a ghoul");
        Assert(templates.Contains("archer"), "test level has an archer");
        Assert(templates.Contains("charger"), "test level has a charger");
        Assert(templates.Contains("hooker"), "test level has a hooker");
        Eq(s.Actors.Count(a => a.Kind == ActorKinds.Enemy && a.Template == "ghoul"), 1, "at most one ghoul");
        foreach (var nameKey in new[] { "actor.archer.name", "actor.charger.name", "actor.hooker.name" })
            Assert(_loc.Has(nameKey), $"Missing name key {nameKey}");
        Assert(_baseData.Card("archer_fire").Range == 5, "arrow range");
        Assert(_baseData.Card("archer_fire").Steps[0].Amount == 4, "arrow damage");
        Assert(_baseData.Card("charger_rush").Steps[0].Amount == 6, "rush damage");
        Assert(_baseData.Card("hooker_pull").Steps[0].Amount == 2, "hook pull cells");
        Eq(p.MaxHp / _baseData.Card("charger_rush").Steps[0].Amount, 3, "three rushes kill the player");
    }

    private static void PatternCycleAndIntents()
    {
        var engine = Engine;
        var s = PatternState(engine, 601, "archer", 5, 2, 0, 2);
        var p = PlayerOf(s);
        var e = EnemyOf(s);

        var moveIntent = engine.IntentFor(s, e)!;
        Eq(moveIntent.Label, "Line Up", "move intent label");
        Eq(moveIntent.Icon, "move", "move intent icon");
        Eq(moveIntent.Cells.Count, 0, "move intent has no danger cells");

        var events = new List<GameEvent>();
        Assert(engine.EndTurn(s, events), "move turn ends");
        Eq(e.PatternIndex, 1, "move advances to aim");
        Eq(e.X, 5, "archer holds distance");
        Eq(e.Y, 2, "archer lines up on the row");
        Eq(p.Hp, 18, "no damage on move");

        engine.StartNextTurn(s);
        events.Clear();
        var aimIntent = engine.IntentFor(s, e)!;
        Eq(aimIntent.Label, "Arrow 4", "aim intent previews the arrow and damage");
        Eq(aimIntent.Cells.Count, 5, "aim intent shows the row line");
        Assert(aimIntent.Cells.Contains((0, 2)), "aim line reaches the player cell");
        Assert(engine.EndTurn(s, events), "aim turn ends");
        Eq(e.PatternIndex, 2, "aim advances to fire");
        Eq(p.Hp, 18, "no damage on aim");
        Assert(events.Any(ev => ev.Key == "event.aim"), "aim event");

        engine.StartNextTurn(s);
        events.Clear();
        var fireIntent = engine.IntentFor(s, e)!;
        Eq(fireIntent.Label, "Arrow 4", "fire intent label");
        Eq(fireIntent.Kind, IntentKind.Damage, "fire intent kind");
        Eq(fireIntent.Cells.Count, 5, "fire warning cells");
        Assert(engine.EndTurn(s, events), "fire turn ends");
        Eq(e.PatternIndex, 0, "fire wraps back to move");
        Eq(p.Hp, 14, "arrow hits for 4");
    }

    private static void ArcherArrow()
    {
        var engine = Engine;

        // Clear line: the arrow hits the player at range 5.
        var s = PatternState(engine, 602, "archer", 5, 2, 0, 2);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        e.PatternIndex = 2;
        e.LineDx = -1;
        var hitEvents = new List<GameEvent>();
        engine.EndTurn(s, hitEvents);
        Eq(p.Hp, 14, "arrow hits the player in the row");
        Eq(e.PatternIndex, 0, "fire wraps to move");
        Assert(hitEvents.Any(ev => ev.Key == "event.shot" && ev.Args[0] == "Archer" && ev.Args[1] == "-1" && ev.Args[2] == "0" && ev.Args[3] == "5"), "shot event travels to the player cell");

        // An enemy in front is the first actor and takes the arrow.
        var s2 = PatternState(engine, 603, "archer", 5, 2, 0, 2);
        var p2 = PlayerOf(s2);
        var e2 = EnemyOf(s2);
        var blocker = AddEnemy(s2, "blocker", "ghoul", 3, 2);
        e2.PatternIndex = 2;
        e2.LineDx = -1;
        engine.EndTurn(s2);
        Eq(p2.Hp, 18, "blocker takes the arrow instead of the player");
        Eq(blocker.Hp, 5, "blocker takes 4 damage");

        // A corpse on the line blocks the arrow, takes the hit and is destroyed.
        var s3 = PatternState(engine, 604, "archer", 5, 2, 0, 2);
        var p3 = PlayerOf(s3);
        var e3 = EnemyOf(s3);
        s3.Corpses.Add(new CorpseState { Id = s3.NextCorpseId++, X = 3, Y = 2, Hp = 1, MaxHp = 1 });
        e3.PatternIndex = 2;
        e3.LineDx = -1;
        var events = new List<GameEvent>();
        engine.EndTurn(s3, events);
        Eq(p3.Hp, 18, "corpse blocks the arrow");
        Eq(s3.Corpses.Count, 0, "corpse on the arrow line is destroyed");
        Assert(events.Any(ev => ev.Key == "event.corpse_destroyed"), "blocked arrow destroys the corpse");
        Assert(events.Any(ev => ev.Key == "event.shot" && ev.Args[3] == "2"), "shot event stops at the corpse cell");

        // Stepping out of the row dodges the arrow. The shot event still runs to the far edge.
        var s4 = PatternState(engine, 605, "archer", 5, 2, 0, 1);
        var p4 = PlayerOf(s4);
        var e4 = EnemyOf(s4);
        e4.PatternIndex = 2;
        e4.LineDx = -1;
        var missEvents = new List<GameEvent>();
        engine.EndTurn(s4, missEvents);
        Eq(p4.Hp, 18, "arrow misses when the player leaves the row");
        Eq(p4.Y, 1, "player stayed out of the row");
        Assert(missEvents.Any(ev => ev.Key == "event.miss"), "missed arrow reports a miss");
        Assert(missEvents.Any(ev => ev.Key == "event.shot" && ev.Args[0] == "Archer" && ev.Args[1] == "-1" && ev.Args[2] == "0" && ev.Args[3] == "5"), "missed arrow still travels to the far edge");
    }

    private static void ChargerRush()
    {
        var engine = Engine;

        // Marking the lane sets the warning and locks the direction.
        var s = PatternState(engine, 606, "charger", 5, 4, 0, 2);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        engine.EndTurn(s);
        Eq(e.X, 3, "charger holds the lane start");
        Eq(e.Y, 4, "charger stays on its own row");
        Eq(e.PatternIndex, 1, "move advances to mark");
        engine.StartNextTurn(s);
        var markIntent = engine.IntentFor(s, e)!;
        Eq(markIntent.Kind, IntentKind.Damage, "mark intent is a danger warning");
        Eq(markIntent.Icon, "move_forward", "mark uses rush icon");
        Assert(markIntent.Label.Contains("6"), "mark label shows damage");
        Eq(markIntent.Cells.Count, 3, "lane is 3 cells");
        Assert(markIntent.Cells.Contains((2, 4)) && markIntent.Cells.Contains((0, 4)), "lane cells in the charger row");
        engine.EndTurn(s);
        Eq(e.PatternIndex, 2, "mark advances to rush");
        Eq(e.LineDx, -1, "mark locks lane direction");

        // Player in the lane: rush hits for 6, only the first actor in the lane.
        var s2 = PatternState(engine, 607, "charger", 3, 2, 0, 2);
        var p2 = PlayerOf(s2);
        var e2 = EnemyOf(s2);
        e2.PatternIndex = 2;
        e2.LineDx = -1;
        var rushEvents = new List<GameEvent>();
        engine.EndTurn(s2, rushEvents);
        Eq(p2.Hp, 12, "rush hits the player in the lane");
        Eq(e2.X, 1, "charger stops before the player");
        Eq(rushEvents.Count(ev => ev.Key == "event.move" && ev.Args[0] == "Charger"), 2, "charger runs 2 cells during the rush");

        // Player leaves the row: rush misses and the charger runs to the lane end.
        var s3 = PatternState(engine, 608, "charger", 3, 2, 0, 3);
        var p3 = PlayerOf(s3);
        var e3 = EnemyOf(s3);
        e3.PatternIndex = 2;
        e3.LineDx = -1;
        var events = new List<GameEvent>();
        engine.EndTurn(s3, events);
        Eq(p3.Hp, 18, "rush hits only in its lane");
        Eq(e3.X, 0, "charger rushes to the end of the lane");
        Assert(events.Any(ev => ev.Key == "event.miss"), "missed rush reports a miss");
    }

    private static void HookerPull()
    {
        var engine = Engine;

        // Move to the diagonal spot, then mark and pull.
        var s = PatternState(engine, 609, "hooker", 4, 5, 0, 2);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        engine.EndTurn(s);
        Eq(e.X, 3, "hooker flanks x");
        Eq(e.Y, 5, "hooker flanks y");
        Eq(e.PatternIndex, 1, "move advances to mark");
        engine.StartNextTurn(s);
        var markIntent = engine.IntentFor(s, e)!;
        Eq(markIntent.Kind, IntentKind.Pull, "hook warning is a pull marker");
        Eq(markIntent.Label, "Hook 2", "hook label shows pull cells");
        Eq(markIntent.Cells.Count, 3, "diagonal line has 3 cells");
        Assert(markIntent.Cells.Contains((0, 2)), "hook line reaches the player");
        engine.EndTurn(s);
        Eq(e.PatternIndex, 2, "mark advances to pull");
        Eq(e.LineDx, -1, "hook locks diagonal x");
        Eq(e.LineDy, -1, "hook locks diagonal y");
        engine.StartNextTurn(s);
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        Eq(p.X, 2, "player pulled 2 cells x");
        Eq(p.Y, 4, "player pulled 2 cells y");
        Eq(p.Hp, 18, "hook does no damage");
        Eq(e.PatternIndex, 0, "pull wraps to move");
        Assert(events.Any(ev => ev.Key == "event.pull" && ev.Args[1] == "Knevelaar" && ev.Args[2] == "2"), "pull event with 2 cells");

        // Stepping off the line dodges the pull.
        var s2 = PatternState(engine, 610, "hooker", 3, 5, 1, 2);
        var p2 = PlayerOf(s2);
        var e2 = EnemyOf(s2);
        e2.PatternIndex = 2;
        e2.LineDx = -1;
        e2.LineDy = -1;
        engine.EndTurn(s2);
        Eq(p2.X, 1, "player out of line stays put x");
        Eq(p2.Y, 2, "player out of line stays put y");
        Eq(p2.Hp, 18, "no damage on a missed pull");
    }

    private static void PreviewWarnings()
    {
        var engine = Engine;
        var s = PatternState(engine, 611, "archer", 5, 2, 0, 2);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        e.PatternIndex = 2;
        e.LineDx = -1;
        var intents = engine.Intents(s);
        Assert(intents.ContainsKey(e.Id), "intents cover every living enemy");
        Assert(intents[e.Id].Cells.Contains((0, 2)), "warning shows the cell where the arrow lands");

        // Preview shows the hit, but the real state is unchanged.
        string before = SaveSerializer.Serialize(s);
        var previewEvents = engine.PreviewTurn(s);
        Assert(previewEvents.Any(ev => ev.Key == "event.damage" && ev.Args[2] == "Knevelaar"), "preview shows the arrow hit");
        Eq(SaveSerializer.Serialize(s), before, "preview does not change real state");
        Eq(e.PatternIndex, 2, "preview does not advance the real pattern");
        Eq(p.Hp, 18, "preview does not hurt the real player");

        // Dodge in the preview: a Move Left slot moves the player out of the row, so the arrow misses.
        PutInSlot(s, p, 0, "move_left");
        e.PatternIndex = 2;
        before = SaveSerializer.Serialize(s);
        var dodgeEvents = engine.PreviewTurn(s);
        Assert(dodgeEvents.Any(ev => ev.Key == "event.move" && ev.Args[0] == "Knevelaar" && ev.Args[2] == "1"), "preview shows the dodge move");
        Assert(dodgeEvents.Any(ev => ev.Key == "event.miss"), "preview shows the arrow missing");
        Assert(!dodgeEvents.Any(ev => ev.Key == "event.damage" && ev.Args[2] == "Knevelaar"), "dodged arrow does no damage in preview");
        Eq(SaveSerializer.Serialize(s), before, "dodge preview does not change real state");
        Eq(p.Y, 2, "real player did not move");

        // The warning updates after the player actually moves out of the row.
        engine.EndTurn(s);
        Eq(p.Y, 1, "player moved out of the row");
        if (s.Phase == Phases.RoundComplete) engine.StartNextTurn(s);
        e.LineDx = -1;
        e.PatternIndex = 2;
        var afterMove = engine.IntentFor(s, e)!;
        Assert(!afterMove.Cells.Contains((p.X, p.Y)), "warning no longer covers the player after moving");
    }
}
