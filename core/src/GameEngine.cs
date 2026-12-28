namespace Cardomancer.Core;

/// <summary>
/// All game rules. No Godot types are used here so the rules can be tested headless.
/// </summary>
public sealed class GameEngine
{
    private static readonly (int dx, int dy)[] Dirs = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    public GameData Data { get; }
    public Loc Loc { get; }

    /// <summary>Placed level for a level run. Null keeps the old 6x6 test room rules.</summary>
    public LevelLayout? Layout { get; private set; }

    public GameEngine(GameData data, Loc loc)
    {
        Data = data;
        Loc = loc;
    }

    /// <summary>Optional listener for the UI to record frames for animation. Rules do not depend on it.</summary>
    public Action<GameEvent, GameState>? EventObserver { get; set; }

    private void Emit(GameState s, List<GameEvent>? events, GameEvent ev)
    {
        if (events == null) return;
        events.Add(ev);
        EventObserver?.Invoke(ev, s);
    }

    private readonly record struct Target(ActorState? Actor, CorpseState? Corpse);

    // ---------------------------------------------------------------- setup

    /// <summary>Sets the placed level used for movement and enemy visibility. Null selects the old test room.</summary>
    public void SetLayout(LevelLayout? layout)
    {
        Layout = layout;
    }

    public GameState NewGame(ulong seed)
    {
        Layout = null;
        var s = new GameState
        {
            GridWidth = Data.Balance.GridWidth,
            GridHeight = Data.Balance.GridHeight,
            RngState = Rng.NormalizeSeed(seed)
        };

        var ps = Data.Balance.Player;
        var player = new ActorState
        {
            Id = ps.Id,
            Kind = ActorKinds.Player,
            NameKey = ps.NameKey,
            Art = ps.Art,
            X = ps.X,
            Y = ps.Y,
            Hp = ps.Hp,
            MaxHp = ps.Hp
        };
        for (int i = 0; i < Data.Balance.Slots; i++) player.Slots.Add(new SlotState());
        BuildDeck(s, player, Data.CardsFile.StartingDeck);
        PlaceStartingSlots(player, Data.CardsFile.StartingSlots);
        s.Actors.Add(player);

        foreach (var setup in Data.Balance.Enemies)
        {
            var template = Data.CardsFile.EnemyTemplates[setup.Template];
            var enemy = new ActorState
            {
                Id = setup.Id,
                Kind = ActorKinds.Enemy,
                NameKey = template.NameKey,
                Art = template.Art,
                X = setup.X,
                Y = setup.Y,
                Hp = template.Hp,
                MaxHp = template.Hp
            };
            for (int i = 0; i < Data.Balance.Slots; i++) enemy.Slots.Add(new SlotState());
            BuildDeck(s, enemy, template.Deck);
            s.Actors.Add(enemy);
        }

        StartNextTurn(s);
        return s;
    }

    /// <summary>Starts a run on a placed level. Enemy markers become actors; chest markers are drawn only.</summary>
    public GameState NewLevelGame(LevelLayout layout, ulong seed)
    {
        if (!layout.IsValid)
            throw new InvalidDataException("Level layout is invalid: " + string.Join(" ", layout.Errors));
        SetLayout(layout);

        var s = new GameState
        {
            LevelId = layout.LevelId,
            GridWidth = layout.Width,
            GridHeight = layout.BandHeight,
            RngState = Rng.NormalizeSeed(seed)
        };

        var ps = Data.Balance.Player;
        var player = new ActorState
        {
            Id = ps.Id,
            Kind = ActorKinds.Player,
            NameKey = ps.NameKey,
            Art = ps.Art,
            X = layout.StartX,
            Y = layout.StartY,
            Hp = ps.Hp,
            MaxHp = ps.Hp
        };
        for (int i = 0; i < Data.Balance.Slots; i++) player.Slots.Add(new SlotState());
        BuildDeck(s, player, Data.CardsFile.StartingDeck);
        PlaceStartingSlots(player, Data.CardsFile.StartingSlots);
        s.Actors.Add(player);

        int enemyNumber = 0;
        foreach (var marker in layout.Markers)
        {
            if (marker.Kind == MarkerKinds.Chest) continue;
            if (!Data.CardsFile.EnemyTemplates.TryGetValue(marker.Kind, out var template))
                throw new InvalidDataException($"Marker '{marker.Kind}' at ({marker.X}, {marker.Y}) has no enemy template in data/cards.json.");
            var enemy = new ActorState
            {
                Id = $"enemy_{++enemyNumber}",
                Kind = ActorKinds.Enemy,
                NameKey = template.NameKey,
                Art = template.Art,
                X = marker.X,
                Y = marker.Y,
                Hp = template.Hp,
                MaxHp = template.Hp
            };
            for (int i = 0; i < Data.Balance.Slots; i++) enemy.Slots.Add(new SlotState());
            BuildDeck(s, enemy, template.Deck);
            s.Actors.Add(enemy);
        }

        StartNextTurn(s);
        return s;
    }

    private void BuildDeck(GameState s, ActorState actor, IEnumerable<string> cardIds)
    {
        foreach (var id in cardIds)
        {
            // Validate early.
            _ = Data.Card(id);
            actor.DrawPile.Add(new CardInstance { Uid = s.NextUid++, DefId = id });
        }
        Rng.Shuffle(s, actor.DrawPile);
    }

    /// <summary>Takes the listed cards out of the draw pile and places them in the first slots.</summary>
    private void PlaceStartingSlots(ActorState player, IEnumerable<string> cardIds)
    {
        int slotIndex = 0;
        foreach (var id in cardIds)
        {
            if (slotIndex >= player.Slots.Count) break;
            int index = player.DrawPile.FindIndex(c => c.DefId == id);
            if (index < 0) throw new InvalidDataException($"Starting slot card '{id}' is not in the starting deck.");
            var card = player.DrawPile[index];
            player.DrawPile.RemoveAt(index);
            player.Slots[slotIndex].Card = card;
            slotIndex++;
        }
    }

    public ActorState? Player(GameState s) => s.Actors.FirstOrDefault(a => a.Kind == ActorKinds.Player);
    public IEnumerable<ActorState> LivingEnemies(GameState s) => s.Actors.Where(a => a.Kind == ActorKinds.Enemy && a.Alive);
    public bool AnyLivingEnemies(GameState s) => LivingEnemies(s).Any();

    public ActorState? ActorAt(GameState s, int x, int y) => s.Actors.FirstOrDefault(a => a.Alive && a.X == x && a.Y == y);
    public CorpseState? CorpseAt(GameState s, int x, int y) => s.Corpses.FirstOrDefault(c => c.Hp > 0 && c.X == x && c.Y == y);

    /// <summary>Only cells the camera really draws take part. The camera follows the player; without a level every cell counts.</summary>
    private bool IsOnScreen(GameState s, int x, int y)
    {
        if (Layout == null) return true;
        var player = Player(s);
        return player == null || Layout.IsOnScreen(x, y, player.X);
    }

    // ---------------------------------------------------------------- turn flow

    /// <summary>Starts a new turn: draws BaseDraw + pending effect draws for each living actor.</summary>
    public void StartNextTurn(GameState s, List<GameEvent>? events = null)
    {
        s.Turn++;
        s.Phase = Phases.Player;
        Emit(s, events, new GameEvent("event.turn_start", s.Turn.ToString()));
        foreach (var actor in s.Actors)
        {
            if (!actor.Alive) continue;
            int count = Data.Balance.BaseDraw + actor.PendingDraw;
            actor.PendingDraw = 0;
            DrawCards(s, actor, count, events);
        }
    }

    private void DrawCards(GameState s, ActorState actor, int count, List<GameEvent>? events)
    {
        int drawn = 0;
        for (int i = 0; i < count; i++)
        {
            if (actor.DrawPile.Count == 0)
            {
                if (actor.Discard.Count == 0) break;
                actor.DrawPile.AddRange(actor.Discard);
                actor.Discard.Clear();
                Rng.Shuffle(s, actor.DrawPile);
                Emit(s, events, new GameEvent("event.reshuffle", Name(actor)));
            }
            var card = actor.DrawPile[^1];
            actor.DrawPile.RemoveAt(actor.DrawPile.Count - 1);
            actor.Hand.Add(card);
            drawn++;
        }
        if (drawn > 0) Emit(s, events, new GameEvent("event.draw", Name(actor), drawn.ToString()));
    }

    /// <summary>
    /// Places a hand card into a slot. An occupied slot swaps: the old card returns to hand.
    /// The slot enhancement stays on the slot.
    /// </summary>
    public bool PlaceCardFromHand(GameState s, int handIndex, int slotIndex)
    {
        if (s.Phase != Phases.Player) return false;
        var player = Player(s);
        if (player == null || !player.Alive) return false;
        if (handIndex < 0 || handIndex >= player.Hand.Count) return false;
        if (slotIndex < 0 || slotIndex >= player.Slots.Count) return false;

        var card = player.Hand[handIndex];
        player.Hand.RemoveAt(handIndex);
        var slot = player.Slots[slotIndex];
        var old = slot.Card;
        slot.Card = card;
        if (old != null) player.Hand.Add(old);
        return true;
    }

    /// <summary>
    /// Swaps a slotted card with a hand card: the slotted card takes the hand card's place
    /// and the hand card goes into the slot. Slot enhancements stay on the slot.
    /// </summary>
    public bool SwapSlotWithHand(GameState s, int slotIndex, int handIndex)
    {
        if (s.Phase != Phases.Player) return false;
        var player = Player(s);
        if (player == null || !player.Alive) return false;
        if (slotIndex < 0 || slotIndex >= player.Slots.Count) return false;
        if (handIndex < 0 || handIndex >= player.Hand.Count) return false;
        var slot = player.Slots[slotIndex];
        if (slot.Card == null) return false;

        var handCard = player.Hand[handIndex];
        player.Hand[handIndex] = slot.Card;
        slot.Card = handCard;
        return true;
    }

    /// <summary>Moves a slotted card into an empty slot. Enhancements stay on their slots.</summary>
    public bool MoveSlotCard(GameState s, int fromSlot, int toSlot)
    {
        if (s.Phase != Phases.Player) return false;
        var player = Player(s);
        if (player == null || !player.Alive) return false;
        if (fromSlot < 0 || fromSlot >= player.Slots.Count) return false;
        if (toSlot < 0 || toSlot >= player.Slots.Count) return false;
        if (fromSlot == toSlot) return false;
        var from = player.Slots[fromSlot];
        var to = player.Slots[toSlot];
        if (from.Card == null || to.Card != null) return false;
        to.Card = from.Card;
        from.Card = null;
        return true;
    }

    /// <summary>Swaps the cards in two occupied slots. Enhancements stay on their slots.</summary>
    public bool SwapSlots(GameState s, int firstSlot, int secondSlot)
    {
        if (s.Phase != Phases.Player) return false;
        var player = Player(s);
        if (player == null || !player.Alive) return false;
        if (firstSlot < 0 || firstSlot >= player.Slots.Count) return false;
        if (secondSlot < 0 || secondSlot >= player.Slots.Count) return false;
        if (firstSlot == secondSlot) return false;
        var first = player.Slots[firstSlot];
        var second = player.Slots[secondSlot];
        if (first.Card == null || second.Card == null) return false;
        (first.Card, second.Card) = (second.Card, first.Card);
        return true;
    }

    /// <summary>
    /// Sends a slotted card to the end of the hand, leaving the slot empty.
    /// The slot enhancement stays on the slot.
    /// </summary>
    public bool SendSlotCardToHand(GameState s, int slotIndex)
    {
        if (s.Phase != Phases.Player) return false;
        var player = Player(s);
        if (player == null || !player.Alive) return false;
        if (slotIndex < 0 || slotIndex >= player.Slots.Count) return false;
        var slot = player.Slots[slotIndex];
        if (slot.Card == null) return false;
        player.Hand.Add(slot.Card);
        slot.Card = null;
        return true;
    }

    /// <summary>
    /// End Turn: discard unplayed hand, resolve player slots left to right, then enemy phase.
    /// Leaves Phase as RoundComplete, Won, or Lost. The caller saves after a complete round,
    /// then calls StartNextTurn.
    /// </summary>
    public bool EndTurn(GameState s, List<GameEvent>? events = null)
    {
        if (s.Phase != Phases.Player) return false;
        EndTurnInternal(s, events ?? new List<GameEvent>());
        return true;
    }

    private void EndTurnInternal(GameState s, List<GameEvent> events)
    {
        var player = Player(s);
        if (player == null || !player.Alive)
        {
            s.Phase = Phases.Lost;
            return;
        }

        DiscardHand(s, player, events);
        ResolveSlots(s, player, events);

        if (!player.Alive)
        {
            s.Phase = Phases.Lost;
            Emit(s, events, new GameEvent("event.lost"));
            return;
        }
        if (HasWon(s, player))
        {
            Win(s, events);
            return;
        }

        Emit(s, events, new GameEvent("event.enemy_phase"));
        foreach (var enemy in s.Actors.Where(a => a.Kind == ActorKinds.Enemy && a.Alive).ToList())
        {
            if (!enemy.Alive || !player.Alive) continue;
            if (!IsOnScreen(s, enemy.X, enemy.Y)) continue;
            EnemyActivate(s, enemy, events);
        }

        if (!player.Alive)
        {
            s.Phase = Phases.Lost;
            Emit(s, events, new GameEvent("event.lost"));
            return;
        }
        s.Phase = Phases.RoundComplete;
    }

    /// <summary>A level is won on its exit column. The old test room is won when no enemy is left.</summary>
    private bool HasWon(GameState s, ActorState player)
    {
        if (Layout != null) return Layout.AtExit(player.X);
        return !AnyLivingEnemies(s);
    }

    /// <summary>Runs End Turn and the next turn draw on a deep copy (including random state).</summary>
    public List<GameEvent> PreviewTurn(GameState s)
    {
        var events = new List<GameEvent>();
        if (s.Phase != Phases.Player) return events;
        var copy = SaveSerializer.Clone(s);
        EndTurnInternal(copy, events);
        if (copy.Phase == Phases.RoundComplete) StartNextTurn(copy, events);
        return events;
    }

    /// <summary>Chooses one reward card after a win and adds it to the run deck (discard pile).</summary>
    public bool ChooseReward(GameState s, int index)
    {
        if (s.Phase != Phases.Won || s.RewardChosen) return false;
        if (index < 0 || index >= s.RewardChoices.Count) return false;
        var player = Player(s);
        if (player == null) return false;
        string defId = s.RewardChoices[index];
        if (!Data.Cards.ContainsKey(defId)) return false;
        player.Discard.Add(new CardInstance { Uid = s.NextUid++, DefId = defId });
        s.RewardChosen = true;
        s.RewardChosenId = defId;
        return true;
    }

    /// <summary>Resume helper: draws for the next turn when the loaded save is at a round boundary.</summary>
    public void StartNextTurnIfNeeded(GameState s)
    {
        if (s.Phase == Phases.RoundComplete) StartNextTurn(s);
    }

    private void Win(GameState s, List<GameEvent> events)
    {
        s.Phase = Phases.Won;
        s.RewardChoices = PickRewardChoices(s);
        Emit(s, events, new GameEvent("event.win"));
    }

    private List<string> PickRewardChoices(GameState s)
    {
        var pool = Data.CardsFile.RewardPool.ToList();
        Rng.Shuffle(s, pool);
        int count = Math.Min(Data.Balance.RewardChoices, pool.Count);
        return pool.Take(count).ToList();
    }

    // ---------------------------------------------------------------- slot resolution

    private void ResolveSlots(GameState s, ActorState actor, List<GameEvent> events)
    {
        for (int i = 0; i < actor.Slots.Count; i++)
        {
            if (!actor.Alive) break;
            var slot = actor.Slots[i];
            if (slot.Card == null) continue;
            ResolveCard(s, actor, slot, i, events);
        }
    }

    private void ResolveCard(GameState s, ActorState actor, SlotState slot, int slotIndex, List<GameEvent> events)
    {
        if (slot.Card == null) return;
        var def = Data.Card(slot.Card);

        // Retrigger spends its charges for extra full plays. Charges gained during this
        // resolution (for example from an Echo Sigil) stay for the next turn.
        int extraPlays = 0;
        if (slot.Enhancement == EnhancementType.Retrigger && slot.Charges > 0)
        {
            extraPlays = slot.Charges;
            slot.Charges = 0;
            Emit(s, events, new GameEvent("event.retrigger", Name(actor), Loc.T(def.NameKey), extraPlays.ToString(), (slotIndex + 1).ToString()));
        }

        int plays = 1 + extraPlays;
        for (int p = 0; p < plays; p++)
        {
            if (!actor.Alive) break;
            if (slot.Card == null) break;
            ResolvePlay(s, actor, slot, slotIndex, Data.Card(slot.Card), events);
        }
    }

    private void ResolvePlay(GameState s, ActorState actor, SlotState slot, int slotIndex, CardDef def, List<GameEvent> events)
    {
        Emit(s, events, new GameEvent("event.play_card", Name(actor), Loc.T(def.NameKey), (slotIndex + 1).ToString()));

        // Fire: bonus damage on each damage step of this play.
        int fireBonus = 0;
        if (slot.Enhancement == EnhancementType.Fire && slot.Charges > 0 &&
            def.Steps.Any(st => st.Type == StepType.Damage))
        {
            slot.Charges--;
            fireBonus = Data.Balance.Enhancements.FireBonusDamage;
            Emit(s, events, new GameEvent("event.fire_bonus", Name(actor), Loc.T(def.NameKey), fireBonus.ToString(), (slotIndex + 1).ToString()));
        }

        // Shock: extra damage to the card's target before its steps resolve.
        if (slot.Enhancement == EnhancementType.Shock && slot.Charges > 0 &&
            (def.TargetRule == TargetRule.NearestEnemy || def.TargetRule == TargetRule.Cleave))
        {
            var shockTargets = ResolveTargets(s, actor, def, slotIndex);
            var primary = shockTargets.FirstOrDefault(t => t.Actor != null);
            if (primary.Actor != null)
            {
                slot.Charges--;
                Emit(s, events, new GameEvent("event.shock", Name(actor), TargetName(primary), Data.Balance.Enhancements.ShockDamage.ToString(), (slotIndex + 1).ToString()));
                DealDamage(s, actor, primary, Data.Balance.Enhancements.ShockDamage, events);
            }
        }

        foreach (var step in def.Steps)
        {
            if (!actor.Alive) break;
            ExecuteStep(s, actor, slot, slotIndex, def, step, fireBonus, events);
        }
    }

    private void ExecuteStep(GameState s, ActorState actor, SlotState slot, int slotIndex, CardDef def, EffectStep step, int fireBonus, List<GameEvent> events)
    {
        switch (step.Type)
        {
            case StepType.Damage:
            {
                var targets = ResolveTargets(s, actor, def, slotIndex);
                if (targets.Count == 0) return; // No valid target: skip this step.
                int amount = step.Amount + fireBonus;
                foreach (var target in targets)
                {
                    if (!actor.Alive) break;
                    DealDamage(s, actor, target, amount, events);
                }
                return;
            }
            case StepType.Heal:
            {
                if (!actor.Alive) return;
                int before = actor.Hp;
                actor.Hp = Math.Min(actor.MaxHp, actor.Hp + step.Amount);
                Emit(s, events, new GameEvent("event.heal", Name(actor), (actor.Hp - before).ToString(), actor.Id));
                return;
            }
            case StepType.Move:
            {
                if (!actor.Alive) return;
                if (step.Direction != MoveDirection.None)
                {
                    MoveInDirection(s, actor, step.Direction, step.Amount, events);
                    return;
                }
                var targets = ResolveTargets(s, actor, def, slotIndex);
                ActorState? moveTarget = targets.Select(t => t.Actor).FirstOrDefault(a => a != null)
                                         ?? NearestOpposingActor(s, actor, def.Range);
                if (moveTarget == null) return; // No valid target: skip.
                MoveAlongPath(s, actor, moveTarget, step.Amount, -1, events);
                return;
            }
            case StepType.Draw:
            {
                if (!actor.Alive) return;
                actor.PendingDraw += step.Amount;
                Emit(s, events, new GameEvent("event.pending_draw", Name(actor), step.Amount.ToString()));
                return;
            }
            case StepType.Discard:
            {
                if (!actor.Alive || actor.Hand.Count == 0) return;
                int count = Math.Min(step.Amount, actor.Hand.Count);
                for (int i = 0; i < count; i++)
                {
                    int idx = Rng.Range(s, actor.Hand.Count);
                    var card = actor.Hand[idx];
                    actor.Hand.RemoveAt(idx);
                    actor.Discard.Add(card);
                    Emit(s, events, new GameEvent("event.discard_card", Name(actor), Loc.T(Data.Card(card).NameKey)));
                }
                return;
            }
            case StepType.EnhanceSlot:
            {
                if (step.Enhancement == null) return;
                var type = step.Enhancement.Value;
                int add = step.Amount <= 0 ? 1 : step.Amount;
                ApplyEnhancement(slot, type, add);
                Emit(s, events, new GameEvent("event.enhance", Name(actor), (slotIndex + 1).ToString(),
                    Loc.T("enhancement." + type.ToString().ToLowerInvariant()), slot.Charges.ToString()));
                return;
            }
            case StepType.CorpseXp:
            {
                var targets = ResolveTargets(s, actor, def, slotIndex);
                var corpse = targets.Select(t => t.Corpse).FirstOrDefault(c => c != null);
                if (corpse == null) return; // No valid target: skip.
                s.Corpses.Remove(corpse);
                actor.Xp += step.Amount;
                Emit(s, events, new GameEvent("event.corpse_xp", Name(actor), step.Amount.ToString()));
                return;
            }
        }
    }

    public static void ApplyEnhancement(SlotState slot, EnhancementType type, int add, int maxCharges = int.MaxValue)
    {
        if (slot.Enhancement == type)
        {
            slot.Charges = Math.Min(maxCharges, slot.Charges + add);
        }
        else
        {
            slot.Enhancement = type;
            slot.Charges = Math.Min(maxCharges, add);
        }
    }

    private void ApplyEnhancement(SlotState slot, EnhancementType type, int add)
    {
        ApplyEnhancement(slot, type, add, Data.Balance.MaxEnhanceCharges);
    }

    // ---------------------------------------------------------------- enemy phase

    private void EnemyActivate(GameState s, ActorState enemy, List<GameEvent> events)
    {
        if (!enemy.Alive) return;
        Emit(s, events, new GameEvent("event.act", Name(enemy), enemy.Id));

        // Fill empty slots from hand, left to right.
        for (int i = 0; i < enemy.Slots.Count; i++)
        {
            if (enemy.Slots[i].Card != null) continue;
            if (enemy.Hand.Count == 0) break;
            var card = enemy.Hand[0];
            enemy.Hand.RemoveAt(0);
            enemy.Slots[i].Card = card;
            Emit(s, events, new GameEvent("event.place", Name(enemy), Loc.T(Data.Card(card).NameKey), (i + 1).ToString()));
        }

        // Base rule: nearest opposing target, move up to 2 cells toward it,
        // stop on the first cell where its attack can hit, then play its cards.
        var target = NearestOpposingActor(s, enemy, int.MaxValue);
        if (target != null)
        {
            int attackRange = FindEnemyAttackRange(enemy);
            int remaining = Data.Balance.EnemyMoveToward;
            if (attackRange >= 0 && Distance(enemy.X, enemy.Y, target.X, target.Y) <= attackRange)
                remaining = 0;
            if (remaining > 0)
                MoveAlongPath(s, enemy, target, remaining, attackRange, events);
        }

        ResolveSlots(s, enemy, events);
        DiscardHand(s, enemy, events);
    }

    private int FindEnemyAttackRange(ActorState enemy)
    {
        foreach (var slot in enemy.Slots)
        {
            if (slot.Card == null) continue;
            var def = Data.Card(slot.Card);
            bool attacks = (def.TargetRule == TargetRule.NearestEnemy || def.TargetRule == TargetRule.Cleave)
                           && def.Steps.Any(st => st.Type == StepType.Damage);
            if (attacks) return def.Range;
        }
        return -1;
    }

    // ---------------------------------------------------------------- effects

    private List<Target> ResolveTargets(GameState s, ActorState actor, CardDef def, int slotIndex)
    {
        var list = new List<Target>();
        switch (def.TargetRule)
        {
            case TargetRule.Self:
                if (actor.Alive) list.Add(new Target(actor, null));
                break;
            case TargetRule.NearestEnemy:
            {
                var enemy = NearestOpposingActor(s, actor, def.Range);
                if (enemy != null) list.Add(new Target(enemy, null));
                break;
            }
            case TargetRule.Cleave:
            {
                var primary = NearestOpposingActor(s, actor, def.Range);
                if (primary != null)
                {
                    list.Add(new Target(primary, null));
                    foreach (var other in OpposingActors(s, actor)
                                 .Where(o => !ReferenceEquals(o, primary) && Distance(o.X, o.Y, primary.X, primary.Y) == 1)
                                 .OrderBy(o => o.Id, StringComparer.Ordinal))
                    {
                        list.Add(new Target(other, null));
                    }
                }
                break;
            }
            case TargetRule.NearestCorpse:
            {
                var corpse = s.Corpses
                    .Where(c => c.Hp > 0 && IsOnScreen(s, c.X, c.Y) && Distance(actor.X, actor.Y, c.X, c.Y) <= def.Range)
                    .OrderBy(c => Distance(actor.X, actor.Y, c.X, c.Y))
                    .ThenBy(c => c.Id)
                    .FirstOrDefault();
                if (corpse != null) list.Add(new Target(null, corpse));
                break;
            }
            case TargetRule.OwnSlot:
                break;
        }
        return list;
    }

    private IEnumerable<ActorState> OpposingActors(GameState s, ActorState actor)
    {
        string opposingKind = actor.Kind == ActorKinds.Player ? ActorKinds.Enemy : ActorKinds.Player;
        return s.Actors.Where(a => a.Alive && a.Kind == opposingKind && IsOnScreen(s, a.X, a.Y));
    }

    private ActorState? NearestOpposingActor(GameState s, ActorState actor, int maxRange)
    {
        return OpposingActors(s, actor)
            .Select(a => new { Actor = a, Dist = Distance(actor.X, actor.Y, a.X, a.Y) })
            .Where(x => x.Dist <= maxRange)
            .OrderBy(x => x.Dist)
            .ThenBy(x => x.Actor.Id, StringComparer.Ordinal)
            .Select(x => x.Actor)
            .FirstOrDefault();
    }

    private void DealDamage(GameState s, ActorState source, Target target, int amount, List<GameEvent> events)
    {
        if (amount <= 0) return;

        if (target.Actor != null)
        {
            var victim = target.Actor;
            if (!victim.Alive) return;
            victim.Hp = Math.Max(0, victim.Hp - amount);
            Emit(s, events, new GameEvent("event.damage", Name(source), amount.ToString(), Name(victim), source.Id, victim.Id));
            if (victim.Hp == 0)
            {
                if (victim.Kind == ActorKinds.Enemy)
                {
                    KillEnemy(s, victim, events);
                }
                else
                {
                    victim.Alive = false;
                    Emit(s, events, new GameEvent("event.player_down", Name(victim)));
                }
            }
            return;
        }

        if (target.Corpse != null)
        {
            var corpse = target.Corpse;
            if (corpse.Hp <= 0) return;
            corpse.Hp = Math.Max(0, corpse.Hp - amount);
            Emit(s, events, new GameEvent("event.damage", Name(source), amount.ToString(), Loc.T(corpse.NameKey), source.Id, corpse.Id.ToString()));
            if (corpse.Hp == 0)
            {
                s.Corpses.Remove(corpse);
                Emit(s, events, new GameEvent("event.corpse_destroyed"));
            }
        }
    }

    /// <summary>
    /// Enemy death: remove it from turn order, cancel pending actions, remove its cards,
    /// and leave a 1 HP corpse on its last cell.
    /// </summary>
    private void KillEnemy(GameState s, ActorState enemy, List<GameEvent> events)
    {
        enemy.Alive = false;
        enemy.PendingDraw = 0;
        enemy.Hand.Clear();
        enemy.DrawPile.Clear();
        enemy.Discard.Clear();
        foreach (var slot in enemy.Slots)
        {
            slot.Card = null;
            slot.Enhancement = null;
            slot.Charges = 0;
        }
        s.Corpses.Add(new CorpseState
        {
            Id = s.NextCorpseId++,
            X = enemy.X,
            Y = enemy.Y,
            Hp = 1,
            MaxHp = 1
        });
        Emit(s, events, new GameEvent("event.death", Name(enemy)));
    }

    private void DiscardHand(GameState s, ActorState actor, List<GameEvent> events)
    {
        if (actor.Hand.Count == 0) return;
        int count = actor.Hand.Count;
        actor.Discard.AddRange(actor.Hand);
        actor.Hand.Clear();
        Emit(s, events, new GameEvent("event.discard_hand", Name(actor), count.ToString()));
    }

    /// <summary>Moves in a fixed screen direction. Edge, actor, or corpse blocks the move, like a blocked Move step.</summary>
    private void MoveInDirection(GameState s, ActorState mover, MoveDirection direction, int maxSteps, List<GameEvent> events)
    {
        if (maxSteps <= 0) return;
        var (dx, dy) = direction switch
        {
            MoveDirection.Forward => (1, 0),
            MoveDirection.Left => (0, -1),
            MoveDirection.Right => (0, 1),
            _ => (0, 0)
        };
        if (dx == 0 && dy == 0) return;
        for (int i = 0; i < maxSteps; i++)
        {
            int nx = mover.X + dx;
            int ny = mover.Y + dy;
            if (!IsWalkable(s, nx, ny)) break;
            if (!IsCellFree(s, nx, ny, mover)) break;
            mover.X = nx;
            mover.Y = ny;
            Emit(s, events, new GameEvent("event.move", Name(mover), nx.ToString(), ny.ToString(), mover.Id));
        }
    }

    private void MoveAlongPath(GameState s, ActorState mover, ActorState target, int maxSteps, int stopRange, List<GameEvent> events)
    {
        if (maxSteps <= 0) return;
        var path = PathToward(s, mover, target);
        int moved = 0;
        foreach (var cell in path)
        {
            if (moved >= maxSteps) break;
            if (!IsCellFree(s, cell.x, cell.y, mover)) break;
            mover.X = cell.x;
            mover.Y = cell.y;
            moved++;
            Emit(s, events, new GameEvent("event.move", Name(mover), cell.x.ToString(), cell.y.ToString(), mover.Id));
            if (stopRange >= 0 && Distance(mover.X, mover.Y, target.X, target.Y) <= stopRange) break;
        }
    }

    /// <summary>A cell can be entered: inside the board and floor when a level is active. Height is ignored.</summary>
    private bool IsWalkable(GameState s, int x, int y)
    {
        if (x < 0 || x >= s.GridWidth || y < 0 || y >= s.GridHeight) return false;
        return Layout == null || Layout.IsFloor(x, y);
    }

    private bool IsCellFree(GameState s, int x, int y, ActorState? ignore)
    {
        foreach (var a in s.Actors)
            if (a.Alive && !ReferenceEquals(a, ignore) && IsOnScreen(s, a.X, a.Y) && a.X == x && a.Y == y) return false;
        foreach (var c in s.Corpses)
            if (c.Hp > 0 && IsOnScreen(s, c.X, c.Y) && c.X == x && c.Y == y) return false;
        return true;
    }

    /// <summary>Shortest path cells toward the target, excluding the target's own cell.</summary>
    private List<(int x, int y)> PathToward(GameState s, ActorState mover, ActorState target)
    {
        var start = (x: mover.X, y: mover.Y);
        var goal = (x: target.X, y: target.Y);
        var result = new List<(int x, int y)>();
        if (start == goal) return result;

        var blocked = new HashSet<(int x, int y)>();
        foreach (var a in s.Actors)
            if (a.Alive && !ReferenceEquals(a, mover) && IsOnScreen(s, a.X, a.Y)) blocked.Add((a.X, a.Y));
        foreach (var c in s.Corpses)
            if (c.Hp > 0 && IsOnScreen(s, c.X, c.Y)) blocked.Add((c.X, c.Y));

        var parent = new Dictionary<(int x, int y), (int x, int y)>();
        var queue = new Queue<(int x, int y)>();
        parent[start] = start;
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var cur = queue.Dequeue();
            if (cur == goal) break;
            foreach (var d in Dirs)
            {
                var next = (x: cur.x + d.dx, y: cur.y + d.dy);
                if (!IsWalkable(s, next.x, next.y)) continue;
                if (parent.ContainsKey(next)) continue;
                if (blocked.Contains(next) && next != goal) continue;
                parent[next] = cur;
                queue.Enqueue(next);
            }
        }

        if (!parent.ContainsKey(goal)) return result;
        var cur2 = goal;
        while (cur2 != start)
        {
            result.Add(cur2);
            cur2 = parent[cur2];
        }
        result.Reverse();
        result.RemoveAt(result.Count - 1); // cannot stand on the target's cell
        return result;
    }

    public static int Distance(int x1, int y1, int x2, int y2) => Math.Abs(x1 - x2) + Math.Abs(y1 - y2);

    private string Name(ActorState actor) => Loc.T(actor.NameKey);
    private string TargetName(Target t) => t.Actor != null ? Name(t.Actor) : Loc.T(t.Corpse!.NameKey);
}
