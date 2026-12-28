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
        Run("win and card reward", WinAndReward);
        Run("lose at zero health", LoseCondition);
        Run("save and resume round determinism", SaveAndResume);
        Run("save version check and file roundtrip", SaveVersion);
        Run("preview turn uses a copy", PreviewTurn);
        Run("deck requirements", DeckRequirements);
        Run("level segment and file format", LevelSegmentFormat);
        Run("level placement, shift and filler", LevelPlacementRules);
        Run("level markers and validation errors", LevelMarkerRules);
        Run("level game setup and walkability", LevelGameSetupAndWalking);
        Run("level camera and off-screen enemies", LevelCameraAndEnemyGating);
        Run("hidden actors take no part in targeting or blocking", HiddenActorsTakeNoPart);
        Run("level corpses follow the camera window", LevelCorpseWindow);
        Run("level ends at the exit column", LevelEndCondition);
        Run("level test flow placement", LevelTestFlowPlacement);
        Run("real test level and segment scenes", LevelRealTestLevel);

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
            Cards = _baseData.CardsFile.Cards.Where(c => extraCards.All(e => e.Id != c.Id)).Concat(extraCards).ToList(),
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
        foreach (var key in new[] { "event.turn_start", "event.draw", "event.reshuffle", "event.discard_hand", "event.play_card", "event.damage", "event.heal", "event.move", "event.pending_draw", "event.discard_card", "event.enhance", "event.corpse_xp", "event.corpse_destroyed", "event.fire_bonus", "event.shock", "event.retrigger", "event.act", "event.place", "event.death", "event.player_down", "event.enemy_phase", "event.win", "event.lost" })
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
        Eq(p.MaxHp, 40, "Knevelaar high health");
        Eq(p.Slots.Count, 4, "4 active slots");
        Eq(s.Actors.Count(a => a.Kind == ActorKinds.Enemy), 2, "two enemies");
        foreach (var e in s.Actors.Where(a => a.Kind == ActorKinds.Enemy))
        {
            Eq(e.Hand.Count, 7, "enemy draws 7");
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
        Assert(ev1.Any(ev => ev.Key == "event.move" && ev.Args[0] == "Knevelaar" && ev.Args[1] == "2" && ev.Args[2] == "2" && ev.Args.Count > 3 && ev.Args[3] == p1.Id),
            "forward move event carries the player actor id");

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
        Assert(events[drainHeal].Args.Count > 2 && events[drainHeal].Args[2] == p.Id, "heal event carries the healed actor id");
        Assert(events[lastTwinDamage].Args.Count > 4 && events[lastTwinDamage].Args[3] == p.Id && events[lastTwinDamage].Args[4] == e.Id,
            "damage event carries the source and victim actor ids");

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
        Eq(p.Hp, 38, "enemy claw hits for 2");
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
        Eq(p2.Hp, 38, "attack hits");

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
        Eq(p3.Hp, 38, "attack hits without moving");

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
        Eq(p4.Hp, 40, "no attack this turn after detour");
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
        // Shock 3 + Claw 2 = 5.
        Eq(p.Hp, 40 - 5, "enemy slot enhancement triggers");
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
        Assert(events.Any(ev => ev.Key == "event.act" && ev.Args[0] == "Carrion Ghoul"), "other enemy still acts");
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

        // Corpse can be destroyed by damage; Corpse Shatter also draws next turn.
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

    private static void WinAndReward()
    {
        var engine = Engine;
        var s = engine.NewGame(121);
        var p = PlayerOf(s);
        var e1 = s.Actors.First(a => a.Id == "enemy_1");
        var e2 = s.Actors.First(a => a.Id == "enemy_2");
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

        // Next turn: place Cleave? Only e2 remains and is 2 cells away. Move next to it and strike.
        p.X = 2;
        p.Y = 1;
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
        Assert(saved.Contains("\"saveVersion\": 2"), "versioned JSON");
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
            Eq(loaded.SaveVersion, 2, "version 2");
            string v1 = File.ReadAllText(path).Replace("\"saveVersion\": 2", "\"saveVersion\": 1");
            bool threwV1 = false;
            try { SaveSerializer.Deserialize(v1); }
            catch (InvalidDataException ex) { threwV1 = ex.Message.Contains("version 1") && ex.Message.Contains("no longer supported") && ex.Message.Contains("Start a new run"); }
            Assert(threwV1, "version 1 save is rejected with a clear message");
            string bad = File.ReadAllText(path).Replace("\"saveVersion\": 2", "\"saveVersion\": 999");
            bool threw = false;
            try { SaveSerializer.Deserialize(bad); }
            catch (InvalidDataException ex) { threw = ex.Message.Contains("version 999") && ex.Message.Contains("newer than this game supports"); }
            Assert(threw, "unknown save version must fail with a clear message");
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

    // ------------------------------------------------------------------ level builder tests

    private const int LevelBandHeight = 6;
    private const int LevelViewWidth = LevelRules.DefaultViewColumns;

    private static SegmentDef MakeSegment(string id, string roomType, string[] rows, int[] entryRows, int[] exitRows, params string[] markers)
    {
        int band = rows.Length;
        int width = rows[0].Length;
        var columns = new string[width];
        for (int x = 0; x < width; x++)
        {
            var tiles = new Tile[band];
            for (int y = 0; y < band; y++) tiles[y] = TileFromChar(rows[y][x]);
            columns[x] = SegmentGrid.FormatColumn(tiles);
        }
        return new SegmentDef
        {
            Id = id,
            RoomType = roomType,
            Theme = RoomTypes.ThemeFor(roomType),
            EntryRows = entryRows,
            ExitRows = exitRows,
            Columns = columns,
            Markers = markers
        };
    }

    private static Tile TileFromChar(char c) => c switch
    {
        '#' => new Tile(TileKind.Wall, 0),
        '.' => new Tile(TileKind.Floor, 0),
        'E' => Tile.Empty,
        _ when c >= '1' && c <= '9' => new Tile(TileKind.Floor, c - '0'),
        _ => throw new ArgumentException($"Unknown test tile character '{c}'.")
    };

    /// <summary>A one-row floor strip. Other rows are empty.</summary>
    private static SegmentDef Hall(string id, string roomType, int width, int floorRow)
    {
        var rows = new string[LevelBandHeight];
        for (int y = 0; y < LevelBandHeight; y++)
            rows[y] = y == floorRow ? new string('.', width) : new string('E', width);
        return MakeSegment(id, roomType, rows, new[] { floorRow }, new[] { floorRow });
    }

    /// <summary>A room whose tiles fit rows 1..4, so its shift can be -1, 0 or 1.</summary>
    private static SegmentDef ShiftableRoom(string id, string roomType, int width)
    {
        var rows = new string[LevelBandHeight];
        rows[0] = new string('E', width);
        rows[1] = new string('#', width);
        rows[2] = new string('.', width);
        rows[3] = "#" + new string('.', width - 2) + "#";
        rows[4] = new string('#', width);
        rows[5] = new string('E', width);
        return MakeSegment(id, roomType, rows, new[] { 2 }, new[] { 2 });
    }

    private static LevelSlotDef Slot(string roomType, string segmentId, int shift = 0, int padding = 2, bool isFixed = true, long seed = 0) => new()
    {
        Type = roomType,
        Segment = LevelFiles.SegmentPath(segmentId),
        Fixed = isFixed,
        Seed = seed,
        Shift = shift,
        Padding = padding
    };

    private static LevelDef LevelWith(params LevelSlotDef[] slots) => new() { Id = "test_level", Slots = slots.ToList() };

    private static LevelLayout BuildLayout(LevelDef level, params SegmentDef[] segmentDefs)
    {
        var segments = segmentDefs.ToDictionary(s => LevelFiles.SegmentPath(s.Id), s => s);
        return LevelLayoutBuilder.Build(level, segments, LevelBandHeight, LevelViewWidth, _baseData.CardsFile.EnemyTemplates.Keys);
    }

    private static void LevelSegmentFormat()
    {
        Assert(SegmentGrid.TryParseTile("F0", out var floor) && floor.IsFloor && floor.Height == 0, "F0 is plain floor");
        Assert(SegmentGrid.TryParseTile("F2", out var raised) && raised.IsFloor && raised.Height == 2, "F2 is raised floor");
        Assert(SegmentGrid.TryParseTile("F12", out var tall) && tall.Height == 12, "height can be more than one digit");
        Assert(SegmentGrid.TryParseTile("W3", out var wall) && wall.IsWall && wall.Height == 3, "W3 is a raised wall");
        Assert(SegmentGrid.TryParseTile("E0", out var empty) && empty.IsEmpty, "E0 is empty");
        Assert(SegmentGrid.TryParseTile("F20", out var tallest) && tallest.Height == SegmentGrid.MaxTileHeight, "F20 is the highest allowed height");
        foreach (string bad in new[] { "", "X0", "F", "F-1", "F1a", "F 1", "F21", "F99999", "E1", "E5", "W21" })
            Assert(!SegmentGrid.TryParseTile(bad, out _), $"bad tile token '{bad}' must fail");
        Assert(!SegmentGrid.TryParseColumn("E0 E5 F0 F0 F0 F0", LevelBandHeight, out _, out _), "E5 in a column is rejected, not turned into E0");
        Eq(SegmentGrid.FormatTile(raised), "F2", "tile format");
        Eq(SegmentGrid.FormatTile(wall), "W3", "wall format");
        Eq(SegmentGrid.FormatTile(Tile.Empty), "E0", "empty format");

        Assert(SegmentGrid.TryParseColumn("E0 W0 F0 F2 W0 E0", LevelBandHeight, out var column, out _), "parse column");
        Eq(column[2].IsFloor, true, "column row 2");
        Eq(column[3].Height, 2, "column row 3 height");
        Assert(!SegmentGrid.TryParseColumn("F0 F0", LevelBandHeight, out _, out var columnError) && columnError!.Contains("6"), "short column rejected");
        Assert(!SegmentGrid.TryParseColumn("F0 F0 F0 F0 F0 Q0", LevelBandHeight, out _, out _), "bad token in column rejected");

        Assert(SegmentGrid.TryParseMarker("ghoul@3,2", out var marker, out _), "parse marker");
        Eq(marker.Kind, "ghoul", "marker kind");
        Eq(marker.X, 3, "marker x");
        Eq(marker.Y, 2, "marker y");
        Eq(SegmentGrid.FormatMarker(marker), "ghoul@3,2", "marker format roundtrip");
        Assert(SegmentGrid.TryParseMarker("carrion_ghoul@0,5", out var other, out _) && other.Kind == "carrion_ghoul", "enemy marker name accepts any template-style name");
        foreach (string bad in new[] { "ghoul", "@1,2", "Ghoul@1,2", "ghoul@1", "ghoul@-1,2" })
            Assert(!SegmentGrid.TryParseMarker(bad, out _, out _), $"bad marker '{bad}' must fail");

        var room = SegmentDef.CreateRoom("sample_room", RoomTypes.TransitionOutIn, 8, LevelBandHeight);
        Eq(room.Width, 8, "default room width");
        Eq(room.Theme, LevelThemes.Transition, "room type sets theme");
        Eq(string.Join(",", room.EntryRows), "2", "default entry row");
        Eq(string.Join(",", room.ExitRows), "2", "default exit row");
        Assert(room.Columns.All(c => c.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length == LevelBandHeight), "each room column has 6 tokens");
        Assert(SegmentGrid.TryParseColumn(room.Columns[0], LevelBandHeight, out var firstColumn, out _) && firstColumn[2].IsFloor, "entry cell is floor");
        Assert(SegmentGrid.TryParseColumn(room.Columns[^1], LevelBandHeight, out var lastColumn, out _) && lastColumn[2].IsFloor, "exit cell is floor");
        Eq(RoomTypes.ThemeFor(RoomTypes.CombatOutside), LevelThemes.Outside, "outside theme");
        Eq(RoomTypes.ThemeFor(RoomTypes.TransitionInOut), LevelThemes.Transition, "transition theme");
        Assert(RoomTypes.InsideOnLeft(RoomTypes.TransitionInOut) && !RoomTypes.InsideOnLeft(RoomTypes.TransitionOutIn), "transition direction");

        string json = "{\"id\":\"sample\",\"slots\":[" +
            "{\"type\":\"combat_inside\",\"segment\":\"res://segments/a.tscn\",\"fixed\":false,\"seed\":42,\"shift\":1}," +
            "{\"type\":\"treasure\",\"segment\":\"res://segments/t.tscn\",\"fixed\":true,\"seed\":7,\"shift\":-1,\"padding\":0}]}";
        var level = LevelFiles.Parse(json);
        Eq(level.Id, "sample", "level id");
        Eq(level.Slots.Count, 2, "slot count");
        Eq(level.Slots[0].Padding, 2, "padding defaults to 2");
        Eq(level.Slots[0].Fixed, false, "random slot");
        Eq(level.Slots[0].Seed, 42, "seed saved");
        Eq(level.Slots[0].Shift, 1, "shift saved");
        Eq(level.Slots[1].Padding, 0, "explicit padding");
        Eq(level.Slots[1].Fixed, true, "fixed slot");
        Eq(level.Slots[1].Shift, -1, "negative shift saved");
        string saved = LevelFiles.Serialize(level);
        var roundTrip = LevelFiles.Parse(saved);
        Eq(roundTrip.Slots[0].Segment, "res://segments/a.tscn", "segment path roundtrip");
        Eq(roundTrip.Slots[1].Padding, 0, "padding roundtrip");
        Eq(roundTrip.Slots[0].Seed, 42, "seed roundtrip");
        Assert(saved.Contains("\"padding\": 2"), "padding is written");
        Eq(LevelFiles.SegmentPath("abc"), "res://segments/abc.tscn", "segment path helper");
        Eq(LevelFiles.SegmentId("res://segments/abc.tscn"), "abc", "segment id helper");

        var map = new Dictionary<string, SegmentDef>
        {
            [LevelFiles.SegmentPath("inside_a")] = SegmentDef.CreateRoom("inside_a", RoomTypes.CombatInside),
            [LevelFiles.SegmentPath("inside_b")] = SegmentDef.CreateRoom("inside_b", RoomTypes.CombatInside),
            [LevelFiles.SegmentPath("outside_a")] = SegmentDef.CreateRoom("outside_a", RoomTypes.CombatOutside)
        };
        Eq(LevelRules.PickSegment(RoomTypes.CombatInside, 0, map), LevelFiles.SegmentPath("inside_a"), "seed 0 picks first");
        Eq(LevelRules.PickSegment(RoomTypes.CombatInside, 1, map), LevelFiles.SegmentPath("inside_b"), "seed 1 picks second");
        Eq(LevelRules.PickSegment(RoomTypes.CombatInside, 2, map), LevelFiles.SegmentPath("inside_a"), "seed wraps");
        Eq(LevelRules.PickSegment(RoomTypes.CombatInside, -1, map), LevelFiles.SegmentPath("inside_b"), "negative seed wraps");
        Eq(LevelRules.PickSegment(RoomTypes.CombatInside, 1, map), LevelRules.PickSegment(RoomTypes.CombatInside, 1, map), "same seed gives same pick");
        Eq(LevelRules.PickSegment(RoomTypes.Boss, 1, map), null, "no segment of type gives null");
    }

    private static void LevelPlacementRules()
    {
        var fullRoom = SegmentDef.CreateRoom("full_room", RoomTypes.CombatInside, 6);
        var roomBadShift = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "full_room", shift: 1)), fullRoom);
        Assert(!roomBadShift.IsValid, "a full-height room cannot shift");
        Assert(roomBadShift.Errors.Any(e => e.Contains("out of visible rows") && e.Contains("Allowed shift: 0 to 0")), "shift error names the allowed range");

        var shiftable = ShiftableRoom("shiftable", RoomTypes.CombatInside, 6);
        var shifted = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "shiftable", shift: 1)), shiftable);
        Assert(shifted.IsValid, "a room in rows 1..4 can shift down by 1: " + string.Join(" ", shifted.Errors));
        Assert(shifted.TileAt(0, 3).IsFloor, "shifted entry floor is on level row 3");
        Assert(shifted.TileAt(0, 2).IsWall, "local wall row 1 moves to level row 2");
        Assert(shifted.Markers.Count == 0 && shifted.Fillers.Count == 0, "one shifted segment has no filler");
        var tooFar = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "shiftable", shift: 2)), shiftable);
        Assert(!tooFar.IsValid && tooFar.Errors.Any(e => e.Contains("Allowed shift: -1 to 1")), "shift 2 is refused");

        // Direct seam: exit row and shifted entry row meet, so filler is skipped even with padding 5.
        var seamA = Hall("seam_a", RoomTypes.CombatInside, 4, 2);
        var seamB = Hall("seam_b", RoomTypes.CombatInside, 4, 2);
        var direct = BuildLayout(LevelWith(
            Slot(RoomTypes.CombatInside, "seam_a", padding: 5),
            Slot(RoomTypes.CombatInside, "seam_b", padding: 5)), seamA, seamB);
        Assert(direct.IsValid, "direct seam is valid: " + string.Join(" ", direct.Errors));
        Eq(direct.Fillers.Count, 0, "filler skipped when a seam row exists");
        Eq(direct.Segments[1].StartX, 4, "next segment sits beside the exit column");
        Eq(direct.Width, 8, "level width with no filler");

        // L-shaped filler: exit row 2, entry row 4, padding 3.
        var gapA = Hall("gap_a", RoomTypes.CombatInside, 4, 2);
        var gapB = Hall("gap_b", RoomTypes.CombatInside, 4, 4);
        var bridged = BuildLayout(LevelWith(
            Slot(RoomTypes.CombatInside, "gap_a"),
            Slot(RoomTypes.CombatInside, "gap_b", padding: 3)), gapA, gapB);
        Assert(bridged.IsValid, "filler bridge is valid: " + string.Join(" ", bridged.Errors));
        Eq(bridged.Fillers.Count, 1, "one filler strip");
        var filler = bridged.Fillers[0];
        Eq(filler.BeforeSlotIndex, 1, "filler is before slot 2");
        Eq(filler.StartX, 4, "filler starts after the exit column");
        Eq(filler.Width, 3, "filler width is the padding");
        Eq(filler.ExitRow, 2, "filler exit row");
        Eq(filler.EntryRow, 4, "filler entry row");
        Eq(bridged.Segments[1].StartX, 7, "next segment starts after the filler");
        Eq(bridged.Width, 11, "level width includes filler");
        for (int row = 2; row <= 4; row++)
            Assert(bridged.TileAt(4, row).IsFloor, $"first filler column is floor from exit row to entry row (row {row})");
        Assert(!bridged.TileAt(4, 1).IsFloor && !bridged.TileAt(4, 5).IsFloor, "first filler column stops at the two seam rows");
        foreach (int x in new[] { 5, 6 })
        {
            Assert(bridged.TileAt(x, 4).IsFloor, $"filler column {x} is floor on the entry row");
            Assert(!bridged.TileAt(x, 2).IsFloor && !bridged.TileAt(x, 3).IsFloor, $"filler column {x} has no extra floor");
        }
        Assert(bridged.TileAt(7, 4).IsFloor, "next entry cell is floor");

        // The bridged path is connected from exit cell to entry cell.
        var walked = new HashSet<(int x, int y)> { (3, 2) };
        var queue = new Queue<(int x, int y)>();
        queue.Enqueue((3, 2));
        bool reached = false;
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            if (x == 7 && y == 4) { reached = true; break; }
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = x + dx;
                int ny = y + dy;
                if (nx < 4 || nx > 7 || ny < 2 || ny > 4) continue;
                if (!bridged.IsFloor(nx, ny) || !walked.Add((nx, ny))) continue;
                queue.Enqueue((nx, ny));
            }
        }
        Assert(reached, "filler L corridor connects the exit cell to the entry cell");

        var noPadding = BuildLayout(LevelWith(
            Slot(RoomTypes.CombatInside, "gap_a", padding: 0),
            Slot(RoomTypes.CombatInside, "gap_b", padding: 0)), gapA, gapB);
        Assert(!noPadding.IsValid, "no seam row with padding 0 is invalid");
        Assert(noPadding.Errors.Any(e => e.Contains("no seam row") && e.Contains("padding")), "padding 0 error tells the author what to change");
        Eq(noPadding.Fillers.Count, 0, "no filler is added when padding is 0");

        // The core shift range helper matches placement rules.
        Assert(LevelLayoutBuilder.TryGetShiftRange(fullRoom, LevelBandHeight, out int fullMin, out int fullMax), "full room has a shift range");
        Eq(fullMin, 0, "full room minimum shift");
        Eq(fullMax, 0, "full room maximum shift");
        Assert(LevelLayoutBuilder.TryGetShiftRange(shiftable, LevelBandHeight, out int shiftMin, out int shiftMax), "shiftable room has a shift range");
        Eq(shiftMin, -1, "shiftable room minimum shift");
        Eq(shiftMax, 1, "shiftable room maximum shift");

        // A missing middle slot is blamed on itself and does not reset later slots to column 0.
        var gapC = Hall("gap_c", RoomTypes.CombatInside, 4, 2);
        var missingMiddle = BuildLayout(LevelWith(
            Slot(RoomTypes.CombatInside, "gap_a"),
            Slot(RoomTypes.CombatInside, "not_there"),
            Slot(RoomTypes.CombatInside, "gap_c")), gapA, gapC);
        Assert(!missingMiddle.IsValid, "a level with a missing segment is invalid");
        Assert(missingMiddle.Errors.Any(e => e.StartsWith("Slot 2") && e.Contains("not placed")), "the missing slot is blamed on itself");
        Assert(!missingMiddle.Errors.Any(e => e.Contains("previous segment")), "the missing slot does not blame the previous segment");
        Eq(missingMiddle.Segments.Count, 2, "the slots around the missing one are placed");
        Eq(missingMiddle.Segments[1].SlotIndex, 2, "the third slot keeps its own index");
        Eq(missingMiddle.Segments[1].StartX, gapA.Width, "the third slot starts after the first slot, not at column 0");
        Assert(missingMiddle.Segments.Zip(missingMiddle.Segments.Skip(1), (a, b) => b.StartX >= a.EndX).All(ok => ok), "placed slots never overlap after a missing slot");

        // An unreadable segment (bad tile token) is handled the same way.
        var badTokens = gapA.Clone();
        badTokens.Id = "gap_bad";
        badTokens.Columns[1] = "F0 F0 Q0 F0 F0 F0";
        var unreadableMiddle = BuildLayout(LevelWith(
            Slot(RoomTypes.CombatInside, "gap_a"),
            Slot(RoomTypes.CombatInside, "gap_bad"),
            Slot(RoomTypes.CombatInside, "gap_c")), gapA, badTokens, gapC);
        Assert(!unreadableMiddle.IsValid && unreadableMiddle.Errors.Any(e => e.Contains("column 1") && e.Contains("Q0")), "bad tile token names the column and token");
        Assert(unreadableMiddle.Errors.Any(e => e.StartsWith("Slot 2") && e.Contains("not placed")), "the unreadable slot is blamed on itself");
        Eq(unreadableMiddle.Segments.Count, 2, "the slots around the unreadable one are placed");
        Eq(unreadableMiddle.Segments[1].StartX, gapA.Width, "the third slot starts after the first slot when the middle one is unreadable");
    }

    private static void LevelMarkerRules()
    {
        var unknownRoom = SegmentDef.CreateRoom("m_unknown", RoomTypes.CombatInside, 6);
        unknownRoom.Markers = new[] { "archer@3,2" };
        var unknownLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "m_unknown")), unknownRoom);
        Assert(!unknownLayout.IsValid, "unknown enemy marker must fail");
        Assert(unknownLayout.Errors.Any(e => e.Contains("no enemy template") && e.Contains("archer")), "unknown template error names the marker");

        var chestRoom = SegmentDef.CreateRoom("m_chest", RoomTypes.CombatInside, 6);
        chestRoom.Markers = new[] { "chest@3,2" };
        var chestLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "m_chest")), chestRoom);
        Assert(chestLayout.IsValid, "chest marker needs no enemy template: " + string.Join(" ", chestLayout.Errors));
        Eq(chestLayout.Markers.Count, 1, "chest marker is in the layout");
        Eq(chestLayout.Markers[0].Kind, MarkerKinds.Chest, "chest marker kind");
        Eq(chestLayout.Markers[0].X, 3, "chest marker level x");

        var offFloor = SegmentDef.CreateRoom("m_off_floor", RoomTypes.CombatInside, 6);
        offFloor.Markers = new[] { "ghoul@0,0" };
        var offFloorLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "m_off_floor")), offFloor);
        Assert(!offFloorLayout.IsValid && offFloorLayout.Errors.Any(e => e.Contains("not on a floor cell")), "marker on a wall is refused");

        var duplicate = SegmentDef.CreateRoom("m_duplicate", RoomTypes.CombatInside, 6);
        duplicate.Markers = new[] { "ghoul@3,2", "ghoul@3,2" };
        var duplicateLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "m_duplicate")), duplicate);
        Assert(!duplicateLayout.IsValid && duplicateLayout.Errors.Any(e => e.Contains("more than one marker")), "two markers on one cell are refused");

        var startMarker = SegmentDef.CreateRoom("m_start", RoomTypes.CombatInside, 6);
        startMarker.Markers = new[] { "ghoul@0,2" };
        var startLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "m_start")), startMarker);
        Assert(!startLayout.IsValid && startLayout.Errors.Any(e => e.Contains("start cell has a marker")), "marker on the player start is refused");

        var noPath = MakeSegment("m_no_path", RoomTypes.CombatInside, new[]
        {
            "###",
            "###",
            ".#.",
            "###",
            "###",
            "###"
        }, new[] { 2 }, new[] { 2 });
        var noPathLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "m_no_path")), noPath);
        Assert(!noPathLayout.IsValid && noPathLayout.Errors.Any(e => e.Contains("no floor path")), "segment without an entry-to-exit path is refused");

        // Missing and duplicate segment scenes.
        var missingLayout = LevelLayoutBuilder.Build(
            LevelWith(Slot(RoomTypes.CombatInside, "not_there")),
            new Dictionary<string, SegmentDef>(),
            LevelBandHeight,
            LevelViewWidth,
            _baseData.CardsFile.EnemyTemplates.Keys);
        Assert(!missingLayout.IsValid && missingLayout.Errors.Any(e => e.Contains("not_there") && e.Contains("was not found")), "missing segment scene is refused");

        var duplicateHall = Hall("dup_hall", RoomTypes.CombatInside, 4, 2);
        var sameSceneLayout = BuildLayout(LevelWith(
            Slot(RoomTypes.CombatInside, "dup_hall"),
            Slot(RoomTypes.CombatInside, "dup_hall")), duplicateHall);
        Assert(sameSceneLayout.IsValid, "the same segment scene can fill two slots: " + string.Join(" ", sameSceneLayout.Errors));
        Eq(sameSceneLayout.Segments.Count, 2, "both slots with the same scene are placed");
        Eq(sameSceneLayout.Segments[1].StartX, 4, "the second use of the same scene starts after the first");
    }

    private static void LevelGameSetupAndWalking()
    {
        var engine = Engine;
        var hall = Hall("game_hall", RoomTypes.CombatInside, 8, 2);
        hall.Markers = new[] { "ghoul@2,2", "chest@4,2", "ghoul@6,2" };
        var layout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "game_hall")), hall);
        Assert(layout.IsValid, "game hall layout is valid: " + string.Join(" ", layout.Errors));

        var s = engine.NewLevelGame(layout, 777);
        var p = PlayerOf(s);
        Eq(s.LevelId, "test_level", "level id on state");
        Eq(s.GridWidth, 8, "state grid width is the level width");
        Eq(s.GridHeight, 6, "state grid height is the band");
        Eq(p.X, layout.StartX, "player starts at layout start x");
        Eq(p.Y, layout.StartY, "player starts at layout start y");
        var enemies = s.Actors.Where(a => a.Kind == ActorKinds.Enemy).ToList();
        Eq(enemies.Count, 2, "chest marker is not an actor");
        Assert(enemies.All(e => !(e.X == 4 && e.Y == 2)), "no actor is on the chest cell");
        Assert(enemies.Any(e => e.X == 2 && e.Y == 2) && enemies.Any(e => e.X == 6 && e.Y == 2), "enemy markers spawn at their cells");
        Eq(enemies.Select(e => e.Id).Distinct().Count(), enemies.Count, "spawned enemy ids are unique");

        string saved = SaveSerializer.Serialize(s);
        var loaded = SaveSerializer.Deserialize(saved);
        Eq(loaded.LevelId, "test_level", "level id survives save and load");
        var resumeEngine = Engine;
        resumeEngine.SetLayout(layout);
        if (loaded.Phase == Phases.RoundComplete) resumeEngine.StartNextTurn(loaded);
        Eq(PlayerOf(loaded).X, p.X, "resumed player position");
        Eq(loaded.Actors.Count(a => a.Kind == ActorKinds.Enemy), 2, "resumed enemies");

        var badRoom = SegmentDef.CreateRoom("bad_marker", RoomTypes.CombatInside, 6);
        badRoom.Markers = new[] { "archer@3,2" };
        var badLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "bad_marker")), badRoom);
        bool threw = false;
        try { engine.NewLevelGame(badLayout, 1); }
        catch (InvalidDataException ex)
        {
            threw = ex.Message.Contains("archer") && ex.Message.Contains("no enemy template");
        }
        Assert(threw, "NewLevelGame refuses an unknown enemy marker with a clear error");

        // Walkability: empty and wall cells block, floor allows. The enemy stays off-screen for these turns.
        var stepRows = new[]
        {
            "EEEEEEEEEEEEEEEEEEEEEEEEEEEEEE",
            "EEEEEEEEEEEEEEEEEEEEEEEEEEEEEE",
            "..............................",
            "##############################",
            "EEEEEEEEEEEEEEEEEEEEEEEEEEEEEE",
            "EEEEEEEEEEEEEEEEEEEEEEEEEEEEEE"
        };
        var stepRoom = MakeSegment("step_hall", RoomTypes.CombatInside, stepRows, new[] { 2 }, new[] { 2 }, "ghoul@29,2");
        var stepLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "step_hall")), stepRoom);
        Assert(stepLayout.IsValid, "step hall is valid: " + string.Join(" ", stepLayout.Errors));
        var walkEngine = Engine;
        var walk = walkEngine.NewLevelGame(stepLayout, 55);
        var wp = PlayerOf(walk);
        var we = EnemyOf(walk);
        EquipOnly(walk, wp, "move_left", out _);
        walkEngine.EndTurn(walk);
        Eq(wp.X, 0, "empty cell blocks left: x");
        Eq(wp.Y, 2, "empty cell blocks left: y");
        walkEngine.StartNextTurn(walk);
        EquipOnly(walk, wp, "move_right", out _);
        walkEngine.EndTurn(walk);
        Eq(wp.X, 0, "wall blocks right: x");
        Eq(wp.Y, 2, "wall blocks right: y");
        Assert(we.X == 29, "off-screen enemy did not move during the walk checks");
        walkEngine.StartNextTurn(walk);
        EquipOnly(walk, wp, "move_forward", out _);
        walkEngine.EndTurn(walk);
        Eq(wp.X, 1, "floor allows forward");
        Eq(wp.Y, 2, "forward keeps the row");

        // Walk across a seam between two hall segments with Forward.
        var seamOne = Hall("walk_one", RoomTypes.CombatInside, 4, 2);
        var seamTwo = Hall("walk_two", RoomTypes.CombatInside, 20, 2);
        seamTwo.Markers = new[] { "ghoul@19,2" };
        var seamLayout = BuildLayout(LevelWith(
            Slot(RoomTypes.CombatInside, "walk_one"),
            Slot(RoomTypes.CombatInside, "walk_two")), seamOne, seamTwo);
        Assert(seamLayout.IsValid, "seam walk layout is valid: " + string.Join(" ", seamLayout.Errors));
        Eq(seamLayout.Segments[1].StartX, 4, "second segment starts at column 4");
        var seamEngine = Engine;
        var seamState = seamEngine.NewLevelGame(seamLayout, 91);
        var sp = PlayerOf(seamState);
        for (int turn = 0; turn < 4; turn++)
        {
            EquipOnly(seamState, sp, "move_forward", out _);
            seamEngine.EndTurn(seamState);
            Assert(seamState.Phase != Phases.Won, "clearing early rooms does not win the level");
            if (seamState.Phase == Phases.RoundComplete) seamEngine.StartNextTurn(seamState);
        }
        Eq(sp.X, 4, "four forward moves cross the seam into segment 2");
        Eq(sp.Y, 2, "walking forward keeps row 2");
        Assert(seamState.Actors.Any(a => a.Kind == ActorKinds.Enemy && a.Alive), "enemy in the next room stays alive");

        // A chest is only a marker: it spawns no actor and the player walks onto its cell.
        var chestRoom = Hall("chest_hall", RoomTypes.CombatInside, 6, 2);
        chestRoom.Markers = new[] { "chest@2,2" };
        var chestLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "chest_hall")), chestRoom);
        Assert(chestLayout.IsValid, "chest hall is valid: " + string.Join(" ", chestLayout.Errors));
        var chestEngine = Engine;
        var chestState = chestEngine.NewLevelGame(chestLayout, 606);
        var chestPlayer = PlayerOf(chestState);
        Eq(chestState.Actors.Count(a => a.Kind == ActorKinds.Enemy), 0, "chest marker spawns no enemy actor");
        EquipOnly(chestState, chestPlayer, "move_forward", out _);
        chestEngine.EndTurn(chestState);
        chestEngine.StartNextTurn(chestState);
        EquipOnly(chestState, chestPlayer, "move_forward", out _);
        chestEngine.EndTurn(chestState);
        Eq(chestPlayer.X, 2, "chest cell does not block the player");
        Eq(chestPlayer.Y, 2, "player stands on the chest row");
        Eq(chestState.Phase, Phases.RoundComplete, "a chest cell is not the level exit");
    }

    /// <summary>Clears a player's cards and puts one card in slot 0, so a turn does exactly one known action.</summary>
    private static void EquipOnly(GameState state, ActorState player, string cardId, out CardInstance card)
    {
        ClearCards(player);
        card = PutInSlot(state, player, 0, cardId);
    }

    private static void LevelCameraAndEnemyGating()
    {
        // The real perspective view: the play row (row 2 of 6) shows the 18 columns playerX-1..playerX+16.
        const int band = 6;
        const int playerX = 10;
        int visible = 0, left = 0, right = 0;
        for (int x = 0; x < 88; x++)
        {
            if (!LevelCamera.IsCellOnScreen(LevelCamera.CentreX(playerX, 88), x, 2, band)) continue;
            if (visible == 0) left = x;
            right = x;
            visible++;
        }
        Eq(visible, LevelRules.DefaultViewColumns, "the play row shows 18 columns");
        Eq(left, playerX - 1, "the view starts one column behind the player");
        Eq(right, playerX + 16, "the view reaches 16 columns ahead of the player");
        Assert(playerX - left < (right - left) / 2f, "the player sits left of the centre of the view");
        Assert(!LevelCamera.IsCellOnScreen(LevelCamera.CentreX(playerX, 88), 8, 2, band), "column 8 behind the player is hidden at the play row");
        Assert(!LevelCamera.IsCellOnScreen(LevelCamera.CentreX(playerX, 88), 27, 2, band), "column 27 ahead is hidden at the play row");

        // Perspective makes the visible columns differ per row: far rows show more, near rows fewer.
        Assert(LevelCamera.IsCellOnScreen(LevelCamera.CentreX(playerX, 88), 27, 0, band) && !LevelCamera.IsCellOnScreen(LevelCamera.CentreX(playerX, 88), 27, 2, band),
            "a far row shows a column that the play row hides");
        Assert(!LevelCamera.IsCellOnScreen(LevelCamera.CentreX(playerX, 88), 9, 5, band) && LevelCamera.IsCellOnScreen(LevelCamera.CentreX(playerX, 88), 9, 2, band),
            "a near row hides a column that the play row shows");
        foreach (int px in new[] { 0, 10, 40, 87 })
        {
            for (int row = 0; row < band; row++)
            {
                for (int x = 0; x < 88; x++)
                {
                    bool projected = LevelCamera.IsCellOnScreen(LevelCamera.CentreX(px, 88), x, row, band);
                    Eq(projected, new LevelLayout { Width = 88, BandHeight = band }.IsOnScreen(x, row, px),
                        $"layout on-screen rule matches the projection for column {x} row {row} at player column {px}");
                }
            }
        }
        Eq(LevelCamera.CentreX(10, 88), 17.05f, "camera centre follows the player");

        // The camera clamps at both level ends: both view edges stay inside the room slab and the play row still shows 18 columns.
        float halfWidth = LevelCamera.PlayRowHalfWidth();
        float slabLeft = -0.5f - LevelCamera.EndMargin;
        float slabRight = 88 - 0.5f + LevelCamera.EndMargin;
        foreach (int edgeX in new[] { 0, 87 })
        {
            float edgeCentre = LevelCamera.CentreX(edgeX, 88);
            int edgeVisible = 0, edgeLeft = 0, edgeRight = 0;
            for (int x = 0; x < 88; x++)
            {
                if (!LevelCamera.IsCellOnScreen(edgeCentre, x, 2, band)) continue;
                if (edgeVisible == 0) edgeLeft = x;
                edgeRight = x;
                edgeVisible++;
            }
            string endName = edgeX == 0 ? "start" : "end";
            Assert(edgeCentre - halfWidth >= slabLeft - 0.001f, $"the view at the level {endName} shows no background left of the room");
            Assert(edgeCentre + halfWidth <= slabRight + 0.001f, $"the view at the level {endName} shows no background right of the room");
            Eq(edgeVisible, LevelRules.DefaultViewColumns, $"the play row shows 18 columns at the level {endName}");
            Eq(edgeLeft, edgeX == 0 ? 0 : edgeX - 17, $"the view at the level {endName} starts on a level column");
            Eq(edgeRight, edgeX == 0 ? 17 : edgeX, $"the view at the level {endName} ends on a level column");
        }
        Assert(LevelCamera.CentreX(0, 88) > LevelCamera.CentreAhead, "the camera stops at the level start");
        Assert(LevelCamera.CentreX(87, 88) < 87 + LevelCamera.CentreAhead, "the camera stops at the level end");
        Assert(LevelCamera.IsCellOnScreen(LevelCamera.CentreX(0, 88), 0, 2, band), "the start column stays in view at the level start");
        Assert(LevelCamera.IsCellOnScreen(LevelCamera.CentreX(87, 88), 87, 2, band), "the exit column stays in view at the level end");

        // A narrow level (17 columns or fewer) centres the view on the room: all play-row columns stay in view
        // and the background shows on both sides, as docs/levels.md says.
        foreach (int narrowWidth in new[] { 5, 17 })
        {
            float narrowCentre = LevelCamera.CentreX(0, narrowWidth);
            float roomCentre = (narrowWidth - 1) * 0.5f;
            float narrowRightSlab = narrowWidth - 0.5f + LevelCamera.EndMargin;
            Assert(MathF.Abs(narrowCentre - roomCentre) < 0.0001f, $"narrow level {narrowWidth} centres the view on the room");
            for (int px = 0; px < narrowWidth; px++)
                Assert(MathF.Abs(LevelCamera.CentreX(px, narrowWidth) - narrowCentre) < 0.0001f,
                    $"narrow level {narrowWidth} keeps the same centre at player column {px}");
            Assert(narrowCentre - halfWidth < slabLeft - 0.001f, $"narrow level {narrowWidth} shows background left of the room");
            Assert(narrowCentre + halfWidth > narrowRightSlab + 0.001f, $"narrow level {narrowWidth} shows background right of the room");
            for (int x = 0; x < narrowWidth; x++)
                Assert(LevelCamera.IsCellOnScreen(narrowCentre, x, 2, band), $"narrow level {narrowWidth} keeps play-row column {x} visible");
        }

        // A short level wider than 18 columns still clamps at both ends and shows 18 play-row columns there.
        foreach (int shortWidth in new[] { 18, 20, 24 })
        {
            float shortMin = -0.5f - LevelCamera.EndMargin + halfWidth;
            float shortMax = shortWidth - 0.5f + LevelCamera.EndMargin - halfWidth;
            float shortLeftSlab = -0.5f - LevelCamera.EndMargin;
            float shortRightSlab = shortWidth - 0.5f + LevelCamera.EndMargin;
            Assert(shortMax > shortMin, $"short level {shortWidth} has a normal clamp range");
            foreach (int edgeX in new[] { 0, shortWidth - 1 })
            {
                float edgeCentre = LevelCamera.CentreX(edgeX, shortWidth);
                Assert(MathF.Abs(edgeCentre - (edgeX == 0 ? shortMin : shortMax)) < 0.0001f,
                    $"short level {shortWidth} clamps at player column {edgeX}");
                Assert(edgeCentre - halfWidth >= shortLeftSlab - 0.001f && edgeCentre + halfWidth <= shortRightSlab + 0.001f,
                    $"short level {shortWidth} keeps the view inside the room slab at player column {edgeX}");
                int shortVisible = 0;
                for (int x = 0; x < shortWidth; x++)
                    if (LevelCamera.IsCellOnScreen(edgeCentre, x, 2, band)) shortVisible++;
                Eq(shortVisible, LevelRules.DefaultViewColumns, $"short level {shortWidth} shows 18 play-row columns at player column {edgeX}");
            }
        }

        var hall = Hall("gate_hall", RoomTypes.CombatInside, 30, 2);
        hall.Markers = new[] { "ghoul@2,2", "carrion_ghoul@25,2" };
        var layout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "gate_hall")), hall);
        Assert(layout.IsValid, "gate hall is valid: " + string.Join(" ", layout.Errors));

        var engine = Engine;
        var s = engine.NewLevelGame(layout, 2026);
        var p = PlayerOf(s);
        var near = s.Actors.Single(a => a.Kind == ActorKinds.Enemy && a.X == 2);
        var far = s.Actors.Single(a => a.Kind == ActorKinds.Enemy && a.X == 25);
        ClearCards(p);
        ClearCards(near);
        ClearCards(far);
        PutInSlot(s, near, 0, "claw");
        PutInSlot(s, far, 0, "claw");
        int hpBefore = p.Hp;
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);

        Assert(events.Any(ev => ev.Key == "event.act" && ev.Args[0] == _loc.T("actor.ghoul.name")), "on-screen enemy acts");
        Assert(events.Any(ev => ev.Key == "event.act" && ev.Args.Count > 1 && ev.Args[1] == near.Id), "act event carries the acting enemy id");
        Assert(!events.Any(ev => ev.Key == "event.act" && ev.Args[0] == _loc.T("actor.carrion_ghoul.name")), "off-screen enemy emits no act event");
        Eq(near.X, 1, "on-screen ghoul moves toward the player");
        Eq(p.Hp, hpBefore - 2, "only the on-screen ghoul deals damage");
        Eq(far.X, 25, "off-screen enemy does not move");
        Assert(!events.Any(ev => ev.Key == "event.move" && ev.Args[0] == _loc.T("actor.carrion_ghoul.name")), "off-screen enemy has no move event");

        // Move the player forward so now only the far enemy is on-screen.
        engine.StartNextTurn(s);
        p.X = 23;
        p.Y = 2;
        near.X = 1;
        far.X = 25;
        ClearCards(p);
        ClearCards(near);
        ClearCards(far);
        PutInSlot(s, far, 0, "claw");
        string before = SaveSerializer.Serialize(s);
        int hpSecond = p.Hp;
        var preview = engine.PreviewTurn(s);
        Eq(SaveSerializer.Serialize(s), before, "preview does not change the real state");
        Assert(preview.Any(ev => ev.Key == "event.act" && ev.Args[0] == _loc.T("actor.carrion_ghoul.name")), "preview shows the newly visible enemy acting");
        Assert(!preview.Any(ev => ev.Key == "event.act" && ev.Args[0] == _loc.T("actor.ghoul.name")), "preview skips the now off-screen enemy");

        var secondEvents = new List<GameEvent>();
        engine.EndTurn(s, secondEvents);
        Assert(secondEvents.Any(ev => ev.Key == "event.act" && ev.Args[0] == _loc.T("actor.carrion_ghoul.name")), "far enemy acts when the camera reaches it");
        Assert(!secondEvents.Any(ev => ev.Key == "event.act" && ev.Args[0] == _loc.T("actor.ghoul.name")), "near enemy is skipped after it leaves the view");
        Assert(secondEvents.Any(ev => ev.Key == "event.act" && ev.Args.Count > 1 && ev.Args[1] == far.Id), "act event carries the far enemy id");
        Eq(far.X, 24, "newly visible enemy moves toward the player");
        Eq(near.X, 1, "off-screen ghoul does not move");
        Eq(p.Hp, hpSecond - 2, "only the visible enemy deals damage");

        // Several enemies can share one display name. Each act event still names its own actor id.
        // Two floor rows so both ghouls can step toward the player without blocking each other.
        var sameNameRows = new string[LevelBandHeight];
        sameNameRows[0] = new string('E', 30);
        sameNameRows[1] = new string('.', 30);
        sameNameRows[2] = new string('.', 30);
        for (int y = 3; y < LevelBandHeight; y++) sameNameRows[y] = new string('E', 30);
        var sameNameHall = MakeSegment("same_name_hall", RoomTypes.CombatInside, sameNameRows, new[] { 1, 2 }, new[] { 1, 2 });
        sameNameHall.Markers = new[] { "ghoul@10,1", "ghoul@11,2" };
        var sameNameLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "same_name_hall")), sameNameHall);
        Assert(sameNameLayout.IsValid, "same-name hall is valid: " + string.Join(" ", sameNameLayout.Errors));
        var sameNameState = engine.NewLevelGame(sameNameLayout, 77);
        var sameNamePlayer = PlayerOf(sameNameState);
        sameNamePlayer.X = 0;
        sameNamePlayer.Y = 2;
        ClearCards(sameNamePlayer);
        var sameNameEvents = new List<GameEvent>();
        engine.EndTurn(sameNameState, sameNameEvents);
        var ghoulName = _loc.T("actor.ghoul.name");
        var actIds = sameNameEvents.Where(ev => ev.Key == "event.act" && ev.Args[0] == ghoulName)
            .Select(ev => ev.Args.Count > 1 ? ev.Args[1] : "").ToList();
        Eq(actIds.Count, 2, "both same-name ghouls act");
        Eq(actIds.Distinct().Count(), 2, "same-name ghouls get different actor ids on their act events");
        Assert(actIds.All(id => sameNameState.Actors.Any(a => a.Id == id && a.Kind == ActorKinds.Enemy)), "act ids name real enemy actors");
        var moveIds = sameNameEvents.Where(ev => ev.Key == "event.move" && ev.Args.Count > 3 &&
                sameNameState.Actors.Any(a => a.Id == ev.Args[3] && a.Kind == ActorKinds.Enemy))
            .Select(ev => ev.Args[3]).Distinct().OrderBy(id => id).ToList();
        Eq(moveIds.Count, 2, "both same-name ghouls emit moves with their own actor id");
        Assert(actIds.OrderBy(id => id).SequenceEqual(moveIds), "move event actor ids match the acting ghouls");

        // The player's attack names the ghoul it hits by actor id, even when two ghouls share the name.
        var attackState = engine.NewLevelGame(sameNameLayout, 78);
        var attackPlayer = PlayerOf(attackState);
        var ghoulA = attackState.Actors.Single(a => a.Kind == ActorKinds.Enemy && a.X == 10);
        var ghoulB = attackState.Actors.Single(a => a.Kind == ActorKinds.Enemy && a.X == 11);
        attackPlayer.X = 12;
        attackPlayer.Y = 2;
        ClearCards(attackPlayer);
        ClearCards(ghoulA);
        ClearCards(ghoulB);
        PutInSlot(attackState, attackPlayer, 0, "strike");
        int ghoulAHp = ghoulA.Hp;
        int ghoulBHp = ghoulB.Hp;
        var attackEvents = new List<GameEvent>();
        engine.EndTurn(attackState, attackEvents);
        Assert(attackEvents.Any(ev => ev.Key == "event.damage" && ev.Args.Count > 4 && ev.Args[3] == attackPlayer.Id && ev.Args[4] == ghoulB.Id),
            "player damage event names the hit ghoul by id");
        Assert(ghoulB.Hp == ghoulBHp - 6, "the targeted same-name ghoul takes the damage");
        Eq(ghoulA.Hp, ghoulAHp, "the other same-name ghoul is untouched");
    }

    private static void HiddenActorsTakeNoPart()
    {
        // wide_cleave hits the on-screen primary but not a hidden enemy next to it.
        var cleaveHall = Hall("cleave_hall", RoomTypes.CombatInside, 30, 2);
        cleaveHall.Markers = new[] { "ghoul@9,2", "ghoul@8,2" };
        var cleaveLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "cleave_hall")), cleaveHall);
        Assert(cleaveLayout.IsValid, "cleave hall is valid: " + string.Join(" ", cleaveLayout.Errors));
        var engine = Engine;
        var cleaveState = engine.NewLevelGame(cleaveLayout, 101);
        var cleavePlayer = PlayerOf(cleaveState);
        var primary = cleaveState.Actors.Single(a => a.Kind == ActorKinds.Enemy && a.X == 9);
        var hidden = cleaveState.Actors.Single(a => a.Kind == ActorKinds.Enemy && a.X == 8);
        ClearCards(cleavePlayer);
        ClearCards(primary);
        ClearCards(hidden);
        cleavePlayer.X = 10;
        cleavePlayer.Y = 2;
        Assert(!cleaveLayout.IsOnScreen(hidden.X, hidden.Y, cleavePlayer.X), "secondary ghoul is outside the window");
        int primaryHp = primary.Hp;
        int hiddenHp = hidden.Hp;
        PutInSlot(cleaveState, cleavePlayer, 0, "wide_cleave");
        engine.EndTurn(cleaveState);
        Eq(primary.Hp, primaryHp - 6, "wide_cleave hits the visible primary");
        Eq(hidden.Hp, hiddenHp, "wide_cleave does not hit the hidden enemy");

        // quick_step and advance have no target when the only enemy is hidden.
        var targetHall = Hall("hidden_target_hall", RoomTypes.CombatInside, 30, 2);
        targetHall.Markers = new[] { "ghoul@8,2" };
        var targetLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "hidden_target_hall")), targetHall);
        Assert(targetLayout.IsValid, "hidden target hall is valid: " + string.Join(" ", targetLayout.Errors));
        foreach (string cardId in new[] { "quick_step", "advance" })
        {
            var state = engine.NewLevelGame(targetLayout, 102);
            var player = PlayerOf(state);
            var enemy = EnemyOf(state);
            ClearCards(player);
            ClearCards(enemy);
            player.X = 10;
            player.Y = 2;
            Assert(!targetLayout.IsOnScreen(enemy.X, enemy.Y, player.X), $"target ghoul is hidden for {cardId}");
            PutInSlot(state, player, 0, cardId);
            engine.EndTurn(state);
            Eq(player.X, 10, $"{cardId} does not move toward a hidden enemy: x");
            Eq(player.Y, 2, $"{cardId} does not move toward a hidden enemy: y");
        }

        // A detour path to a visible target goes through the hidden column behind the player.
        var detourRows = new[]
        {
            "EEEEEEE..EEEEEEEEEEEEEEEEEEEEE",
            "EEEEEEE.##EEEEEEEEEEEEEEEEEEEE",
            "..............................",
            "EEEEEEEEEEEEEEEEEEEEEEEEEEEEEE",
            "EEEEEEEEEEEEEEEEEEEEEEEEEEEEEE",
            "EEEEEEEEEEEEEEEEEEEEEEEEEEEEEE"
        };
        var enemyDetour = MakeSegment("enemy_detour_hall", RoomTypes.CombatInside, detourRows, new[] { 2 }, new[] { 2 }, "ghoul@8,0", "ghoul@7,1");
        var enemyDetourLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "enemy_detour_hall")), enemyDetour);
        Assert(enemyDetourLayout.IsValid, "enemy detour hall is valid: " + string.Join(" ", enemyDetourLayout.Errors));
        var blockedState = engine.NewLevelGame(enemyDetourLayout, 103);
        var blockedPlayer = PlayerOf(blockedState);
        var targetEnemy = blockedState.Actors.Single(a => a.Kind == ActorKinds.Enemy && a.X == 8);
        var blockingEnemy = blockedState.Actors.Single(a => a.Kind == ActorKinds.Enemy && a.X == 7);
        ClearCards(blockedPlayer);
        ClearCards(targetEnemy);
        ClearCards(blockingEnemy);
        blockedPlayer.X = 10;
        blockedPlayer.Y = 2;
        Assert(!enemyDetourLayout.IsOnScreen(blockingEnemy.X, blockingEnemy.Y, blockedPlayer.X), "detour ghoul is outside the window");
        PutInSlot(blockedState, blockedPlayer, 0, "quick_step");
        engine.EndTurn(blockedState);
        Eq(blockedPlayer.X, 8, "hidden enemy does not block the path through column 7: x");
        Eq(blockedPlayer.Y, 2, "hidden enemy does not block the path through column 7: y");

        var corpseDetour = MakeSegment("corpse_detour_hall", RoomTypes.CombatInside, detourRows, new[] { 2 }, new[] { 2 }, "ghoul@8,0");
        var corpseDetourLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "corpse_detour_hall")), corpseDetour);
        Assert(corpseDetourLayout.IsValid, "corpse detour hall is valid: " + string.Join(" ", corpseDetourLayout.Errors));
        var walkState = engine.NewLevelGame(corpseDetourLayout, 104);
        var walkPlayer = PlayerOf(walkState);
        var walkTarget = EnemyOf(walkState);
        ClearCards(walkPlayer);
        ClearCards(walkTarget);
        walkPlayer.X = 10;
        walkPlayer.Y = 2;
        walkState.Corpses.Add(new CorpseState { Id = walkState.NextCorpseId++, X = 7, Y = 1, Hp = 1, MaxHp = 1 });
        Assert(!corpseDetourLayout.IsOnScreen(7, 1, walkPlayer.X), "detour corpse is outside the window");
        PutInSlot(walkState, walkPlayer, 0, "quick_step");
        engine.EndTurn(walkState);
        Eq(walkPlayer.X, 8, "hidden corpse does not block the path through column 7: x");
        Eq(walkPlayer.Y, 2, "hidden corpse does not block the path through column 7: y");

        // grave_knowledge skips a hidden corpse in range and takes a visible one.
        var knowledgeEngine = EngineWith(CardDef("grave_knowledge", TargetRule.NearestCorpse, 2, Step(StepType.CorpseXp, 4)));
        var corpseHall = Hall("knowledge_hall", RoomTypes.CombatInside, 30, 2);
        var corpseLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "knowledge_hall")), corpseHall);
        Assert(corpseLayout.IsValid, "knowledge hall is valid: " + string.Join(" ", corpseLayout.Errors));
        var hiddenCorpseState = knowledgeEngine.NewLevelGame(corpseLayout, 105);
        var hiddenCorpsePlayer = PlayerOf(hiddenCorpseState);
        ClearCards(hiddenCorpsePlayer);
        hiddenCorpsePlayer.X = 10;
        hiddenCorpsePlayer.Y = 2;
        hiddenCorpseState.Corpses.Add(new CorpseState { Id = hiddenCorpseState.NextCorpseId++, X = 8, Y = 2, Hp = 1, MaxHp = 1 });
        PutInSlot(hiddenCorpseState, hiddenCorpsePlayer, 0, "grave_knowledge");
        var hiddenEvents = new List<GameEvent>();
        knowledgeEngine.EndTurn(hiddenCorpseState, hiddenEvents);
        Eq(hiddenCorpseState.Corpses.Count, 1, "grave_knowledge leaves the hidden corpse");
        Eq(hiddenCorpsePlayer.Xp, 0, "grave_knowledge gives no XP for a hidden corpse");
        Assert(!hiddenEvents.Any(ev => ev.Key == "event.corpse_xp"), "hidden corpse has no XP event");

        var visibleCorpseState = knowledgeEngine.NewLevelGame(corpseLayout, 106);
        var visibleCorpsePlayer = PlayerOf(visibleCorpseState);
        ClearCards(visibleCorpsePlayer);
        visibleCorpsePlayer.X = 10;
        visibleCorpsePlayer.Y = 2;
        visibleCorpseState.Corpses.Add(new CorpseState { Id = visibleCorpseState.NextCorpseId++, X = 9, Y = 2, Hp = 1, MaxHp = 1 });
        PutInSlot(visibleCorpseState, visibleCorpsePlayer, 0, "grave_knowledge");
        knowledgeEngine.EndTurn(visibleCorpseState);
        Eq(visibleCorpseState.Corpses.Count, 0, "grave_knowledge takes the visible corpse");
        Eq(visibleCorpsePlayer.Xp, 4, "grave_knowledge gives XP for the visible corpse");
    }

    private static void LevelCorpseWindow()
    {
        var room = Hall("corpse_hall", RoomTypes.CombatInside, 40, 2);
        room.Markers = new[] { "ghoul@39,2" };
        var layout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "corpse_hall")), room);
        Assert(layout.IsValid, "corpse hall is valid: " + string.Join(" ", layout.Errors));

        var engine = Engine;
        var s = engine.NewLevelGame(layout, 321);
        var p = PlayerOf(s);
        var e = EnemyOf(s);
        ClearCards(p);
        ClearCards(e);
        p.X = 10;
        p.Y = 2;
        Assert(!layout.IsOnScreen(8, 2, p.X), "column 8 is behind the window at player column 10");
        Assert(layout.IsOnScreen(11, 2, p.X), "column 11 is inside the window at player column 10");
        s.Corpses.Add(new CorpseState { Id = s.NextCorpseId++, X = 8, Y = 2, Hp = 1, MaxHp = 1 });
        PutInSlot(s, p, 0, "corpse_shatter");
        var events = new List<GameEvent>();
        engine.EndTurn(s, events);
        Eq(s.Corpses.Count, 1, "off-window corpse is not targeted by corpse_shatter");
        Assert(!events.Any(ev => ev.Key == "event.corpse_destroyed"), "off-window corpse has no destroy event");
        Assert(!events.Any(ev => ev.Key == "event.damage"), "off-window corpse takes no damage");

        engine.StartNextTurn(s);
        ClearCards(p);
        p.X = 10;
        p.Y = 2;
        var visibleCorpse = new CorpseState { Id = s.NextCorpseId++, X = 11, Y = 2, Hp = 1, MaxHp = 1 };
        s.Corpses.Add(visibleCorpse);
        PutInSlot(s, p, 0, "corpse_shatter");
        var events2 = new List<GameEvent>();
        engine.EndTurn(s, events2);
        Eq(s.Corpses.Count, 1, "on-window corpse is destroyed and the off-window one stays");
        Assert(events2.Any(ev => ev.Key == "event.corpse_destroyed"), "on-window corpse has a destroy event");
        Assert(events2.Any(ev => ev.Key == "event.damage" && ev.Args.Count > 4 && ev.Args[3] == p.Id && ev.Args[4] == visibleCorpse.Id.ToString()),
            "corpse damage event names the source actor id and the corpse id");
        Eq(e.X, 39, "the off-window enemy still does not move");

        // Two same-name corpses on screen: the damage event names the nearer corpse, which is second in the list.
        engine.StartNextTurn(s);
        ClearCards(p);
        p.X = 10;
        p.Y = 2;
        var fartherCorpse = new CorpseState { Id = s.NextCorpseId++, X = 12, Y = 2, Hp = 1, MaxHp = 1 };
        var nearerCorpse = new CorpseState { Id = s.NextCorpseId++, X = 11, Y = 2, Hp = 1, MaxHp = 1 };
        s.Corpses.Add(fartherCorpse);
        s.Corpses.Add(nearerCorpse);
        PutInSlot(s, p, 0, "corpse_shatter");
        var events3 = new List<GameEvent>();
        engine.EndTurn(s, events3);
        Assert(events3.Any(ev => ev.Key == "event.damage" && ev.Args.Count > 4 && ev.Args[4] == nearerCorpse.Id.ToString()),
            "damage event names the nearer same-name corpse by id");
        Eq(nearerCorpse.Hp, 0, "the nearer same-name corpse takes the damage");
        Eq(fartherCorpse.Hp, 1, "the farther same-name corpse takes no damage");
    }

    private static void LevelEndCondition()
    {
        // A level without any enemy markers is walked to its exit column and won there.
        var emptyHall = Hall("empty_hall", RoomTypes.CombatInside, 6, 2);
        var emptyLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "empty_hall")), emptyHall);
        Assert(emptyLayout.IsValid, "empty hall is valid: " + string.Join(" ", emptyLayout.Errors));
        Eq(emptyLayout.ExitX, 5, "exit column is the last column");
        Assert(emptyLayout.Markers.Count == 0, "empty hall has no markers");

        var engine = Engine;
        var s = engine.NewLevelGame(emptyLayout, 404);
        var p = PlayerOf(s);
        Eq(p.X, 0, "player starts at the first column");
        for (int step = 1; step < emptyLayout.ExitX; step++)
        {
            EquipOnly(s, p, "move_forward", out _);
            var events = new List<GameEvent>();
            engine.EndTurn(s, events);
            Eq(p.X, step, $"forward step {step}");
            Assert(s.Phase == Phases.RoundComplete, $"level without enemies does not end before the exit column (step {step})");
            Assert(!events.Any(ev => ev.Key == "event.win"), $"no win event before the exit column (step {step})");
            engine.StartNextTurn(s);
        }
        var lastEvents = new List<GameEvent>();
        EquipOnly(s, p, "move_forward", out _);
        engine.EndTurn(s, lastEvents);
        Eq(p.X, emptyLayout.ExitX, "player stands on the exit column");
        Eq(s.Phase, Phases.Won, "level is won on the exit column with no enemies");
        Assert(lastEvents.Any(ev => ev.Key == "event.win"), "win event on the exit column");

        // A living enemy does not stop the level from ending at the exit column.
        var twoRowRows = new[]
        {
            "EEEEEE",
            "EEEEEE",
            "......",
            "......",
            "EEEEEE",
            "EEEEEE"
        };
        var twoRow = MakeSegment("two_row_hall", RoomTypes.CombatInside, twoRowRows, new[] { 2 }, new[] { 2 }, "ghoul@1,3");
        var twoRowLayout = BuildLayout(LevelWith(Slot(RoomTypes.CombatInside, "two_row_hall")), twoRow);
        Assert(twoRowLayout.IsValid, "two-row hall is valid: " + string.Join(" ", twoRowLayout.Errors));
        var walkEngine = Engine;
        var walk = walkEngine.NewLevelGame(twoRowLayout, 505);
        var wp = PlayerOf(walk);
        for (int step = 1; step <= twoRowLayout.ExitX; step++)
        {
            EquipOnly(walk, wp, "move_forward", out _);
            walkEngine.EndTurn(walk);
            if (step < twoRowLayout.ExitX) walkEngine.StartNextTurn(walk);
        }
        Eq(wp.X, twoRowLayout.ExitX, "player reaches the exit column past the ghoul");
        Eq(walk.Phase, Phases.Won, "level is won on the exit column even with a living enemy");
        Assert(walk.Actors.Any(a => a.Kind == ActorKinds.Enemy && a.Alive), "enemy is still alive when the level ends");
    }

    private static void LevelTestFlowPlacement()
    {
        var insideA = SegmentDef.CreateRoom("combat_inside_a", RoomTypes.CombatInside, 6);
        var insideB = SegmentDef.CreateRoom("combat_inside_b", RoomTypes.CombatInside, 7);
        var insideC = ShiftableRoom("combat_inside_c", RoomTypes.CombatInside, 6);
        var treasure = SegmentDef.CreateRoom("treasure_a", RoomTypes.Treasure, 6);
        treasure.Markers = new[] { "chest@3,2" };
        var intoOutside = SegmentDef.CreateRoom("transition_in_out", RoomTypes.TransitionInOut, 6);
        var outsideA = SegmentDef.CreateRoom("combat_outside_a", RoomTypes.CombatOutside, 6);
        var outsideB = SegmentDef.CreateRoom("combat_outside_b", RoomTypes.CombatOutside, 7);
        var intoInside = SegmentDef.CreateRoom("transition_out_in", RoomTypes.TransitionOutIn, 6);
        var boss = SegmentDef.CreateRoom("boss_a", RoomTypes.Boss, 8);
        boss.Markers = new[] { "ghoul@5,2" };
        var segments = new[] { insideA, insideB, insideC, treasure, intoOutside, outsideA, outsideB, intoInside, boss };
        var map = segments.ToDictionary(s => LevelFiles.SegmentPath(s.Id), s => s);

        var level = LevelWith(
            Slot(RoomTypes.CombatInside, LevelFiles.SegmentId(LevelRules.PickSegment(RoomTypes.CombatInside, 0, map)!), padding: 2, isFixed: false, seed: 0),
            Slot(RoomTypes.CombatInside, LevelFiles.SegmentId(LevelRules.PickSegment(RoomTypes.CombatInside, 1, map)!), padding: 2, isFixed: false, seed: 1),
            Slot(RoomTypes.CombatInside, LevelFiles.SegmentId(LevelRules.PickSegment(RoomTypes.CombatInside, 2, map)!), shift: 1, padding: 2, isFixed: false, seed: 2),
            Slot(RoomTypes.Treasure, "treasure_a", padding: 2),
            Slot(RoomTypes.TransitionInOut, "transition_in_out", padding: 2),
            Slot(RoomTypes.CombatOutside, LevelFiles.SegmentId(LevelRules.PickSegment(RoomTypes.CombatOutside, 0, map)!), padding: 2, isFixed: false, seed: 0),
            Slot(RoomTypes.CombatOutside, LevelFiles.SegmentId(LevelRules.PickSegment(RoomTypes.CombatOutside, 1, map)!), padding: 2, isFixed: false, seed: 1),
            Slot(RoomTypes.TransitionOutIn, "transition_out_in", padding: 2),
            Slot(RoomTypes.Boss, "boss_a", padding: 2));

        Eq(level.Slots.Count, 9, "test flow has 9 slots");
        Eq(level.Slots[2].Segment, LevelFiles.SegmentPath("combat_inside_c"), "seed 2 picks the shiftable combat segment");
        var layout = BuildLayout(level, segments);
        Assert(layout.IsValid, "test flow layout is valid: " + string.Join(" ", layout.Errors));
        Eq(layout.Segments.Count, 9, "all 9 slots are placed");
        Eq(layout.Segments.Select(x => x.Def.RoomType).Aggregate((a, b) => a + "," + b),
            string.Join(",", RoomTypes.CombatInside, RoomTypes.CombatInside, RoomTypes.CombatInside, RoomTypes.Treasure, RoomTypes.TransitionInOut, RoomTypes.CombatOutside, RoomTypes.CombatOutside, RoomTypes.TransitionOutIn, RoomTypes.Boss),
            "room type order matches the agreed flow");
        Eq(layout.Fillers.Count, 2, "two filler gaps in the test flow around the shifted room");
        var intoTreasure = layout.Fillers.Single(f => f.BeforeSlotIndex == 3);
        Eq(intoTreasure.StartX, 21, "filler into the treasure room starts after slot 3");
        Eq(intoTreasure.Width, 2, "filler width is the default 2");
        Eq(intoTreasure.ExitRow, 3, "filler into the treasure room starts at the shifted exit row 3");
        Eq(intoTreasure.EntryRow, 2, "filler into the treasure room ends at the treasure entry row 2");
        var intoShifted = layout.Fillers.Single(f => f.BeforeSlotIndex == 2);
        Eq(intoShifted.StartX, 13, "filler into the shifted room starts after slot 2");
        Eq(intoShifted.ExitRow, 2, "filler into the shifted room starts at exit row 2");
        Eq(intoShifted.EntryRow, 3, "filler into the shifted room ends at shifted entry row 3");
        Eq(layout.Width, 62, "test flow width includes both 2-column filler gaps");
        Assert(layout.Markers.Any(m => m.Kind == "chest" && m.X == 26 && m.Y == 2), "treasure chest marker is placed in the level");
        Assert(layout.Markers.Any(m => m.Kind == "ghoul" && m.X == 59 && m.Y == 2), "boss ghoul marker is placed in the level");
        Eq(layout.Segments[3].StartX, 23, "treasure room starts after the filler");
        Assert(layout.Segments.Zip(layout.Segments.Skip(1), (a, b) => b.StartX >= a.EndX).All(ok => ok), "placed segments follow the order and never overlap");
    }

    /// <summary>Reads the exported root fields of a segment scene file with a small test-only reader.</summary>
    private static SegmentDef ReadSegmentScene(string path)
    {
        var def = new SegmentDef { Id = "", RoomType = "", Theme = "" };
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if (line.StartsWith("SegmentId = ")) def.Id = Unquote(line["SegmentId = ".Length..]);
            else if (line.StartsWith("RoomType = ")) def.RoomType = Unquote(line["RoomType = ".Length..]);
            else if (line.StartsWith("Theme = ")) def.Theme = Unquote(line["Theme = ".Length..]);
            else if (line.StartsWith("EntryRows = ")) def.EntryRows = ParseIntArray(line);
            else if (line.StartsWith("ExitRows = ")) def.ExitRows = ParseIntArray(line);
            else if (line.StartsWith("Columns = ")) def.Columns = ParseStringArray(line);
            else if (line.StartsWith("Markers = ")) def.Markers = ParseStringArray(line);
        }
        return def;
    }

    private static string Unquote(string text) => text.Trim().Trim('"');

    private static string ArrayBody(string line)
    {
        int open = line.IndexOf('(');
        int close = line.LastIndexOf(')');
        return open >= 0 && close > open ? line[(open + 1)..close] : "";
    }

    private static int[] ParseIntArray(string line)
    {
        return ArrayBody(line)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(int.Parse)
            .ToArray();
    }

    private static string[] ParseStringArray(string line)
    {
        string body = ArrayBody(line);
        var values = new List<string>();
        int from = 0;
        while (from < body.Length)
        {
            int start = body.IndexOf('"', from);
            if (start < 0) break;
            int end = body.IndexOf('"', start + 1);
            if (end < 0) break;
            values.Add(body[(start + 1)..end]);
            from = end + 1;
        }
        return values.ToArray();
    }

    private static void LevelRealTestLevel()
    {
        string levelPath = Path.Combine(_root, "levels", "test_level.json");
        var level = LevelFiles.Parse(File.ReadAllText(levelPath));
        Eq(level.Id, "test_level", "test level id");
        Eq(LevelFiles.LevelIdError(level.Id, levelPath), null, "level id matches its file name");
        Eq(LevelFiles.LevelIdOf("res://levels/test_level.json"), "test_level", "level id comes from the file name");
        Assert(LevelFiles.LevelIdError("other_level", "res://levels/test_level.json")?.Contains("does not match") == true, "mismatched level id is refused");
        Assert(LevelFiles.LevelIdError("", "res://levels/test_level.json")?.Contains("no id") == true, "missing level id is refused");
        Eq(level.Slots.Count, 9, "test level has 9 slots");

        var segments = new Dictionary<string, SegmentDef>(StringComparer.Ordinal);
        foreach (string file in Directory.GetFiles(Path.Combine(_root, "segments"), "*.tscn").OrderBy(f => f, StringComparer.Ordinal))
        {
            var def = ReadSegmentScene(file);
            string path = "res://segments/" + Path.GetFileName(file);
            Eq(def.Id, LevelFiles.SegmentId(path), $"segment id matches the file name of {Path.GetFileName(file)}");
            segments[path] = def;
        }
        Eq(segments.Count, 8, "8 sample segment scenes");
        foreach (var slot in level.Slots)
            Assert(segments.ContainsKey(slot.Segment), $"test level slot segment '{slot.Segment}' exists in segments/");
        foreach (string segmentPath in segments.Keys)
            Assert(level.Slots.Any(slot => slot.Segment == segmentPath), $"segment scene '{segmentPath}' is used by the test level");

        var layout = LevelLayoutBuilder.Build(
            level,
            segments,
            _baseData.Balance.GridHeight,
            LevelRules.DefaultViewColumns,
            _baseData.CardsFile.EnemyTemplates.Keys);
        Assert(layout.IsValid, "real test level layout is valid: " + string.Join(" ", layout.Errors));
        Eq(layout.Segments.Count, 9, "all 9 real test level slots are placed");
        Eq(layout.Width, 88, "real test level is 88 columns wide");
        Assert(layout.Markers.Any(m => m.Kind == MarkerKinds.Chest), "real test level has a chest marker");
        Assert(layout.Markers.Any(m => m.Kind == "ghoul"), "real test level has ghoul markers");
        Assert(layout.Markers.All(m => m.Kind == MarkerKinds.Chest || _baseData.CardsFile.EnemyTemplates.ContainsKey(m.Kind)), "every real test level marker has an enemy template");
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
            Assert(def.Deck.Any(cardId =>
            {
                var d = _baseData.Card(cardId);
                return d.TargetRule == TargetRule.NearestEnemy && d.Range == 10 &&
                       d.Steps.Count == 1 && d.Steps[0].Type == StepType.Move && d.Steps[0].Amount == 1;
            }), $"enemy {id} has a chase move card");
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
}
