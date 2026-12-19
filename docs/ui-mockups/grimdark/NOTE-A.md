# Grimdark UI mockups, variants 1 to 5 (A)

Static 1280x720 PNG mockups after Laurens' review of the Kerk pass: no church backdrop, gritty and heavy chrome, clear thick borders with texture inside every UI element, cards kept readable. Looks only. No game code, scenes, data, assets or tests were changed. The `docs/ui-mockups/kerk*` folders are untouched. Variants 6 to 10 live on the other chat's branch.

## Shared across the 5 variants

- **Backdrop and board are placeholders.** A plain dark stone or soot texture, and a flat 6x6 slab grid in the same trapezoid as the game board. Actor tokens are round medallions with bold icons, small name plates and HP bars. No scenery.
- **Every UI element has a thick dark border and a textured inside**: HUD plaque, tray, slot frames, buttons, Draw/Discard plaques, reward panel, tooltips and reminder panel.
- **Cards keep the Kerk v2 structure**: card silhouette, rarity mark at the top, big title, type colour bar, one big flat icon, large effect line. Same data values: Strike Deal 6, Cleave Deal 4, Move Forward/Left/Right Move 1, Flame Sigil +1 Fire, Shock Sigil +1 Shock, Healing Potion Heal 8, Grave Knowledge Corpse: +4 XP, Quick Step Move 2, Wide Cleave Deal 6, Heavy Strike Deal 9.
- **Type colours** (muted, never bright): damage blood red, move steel blue-grey, heal moss green, fire ember orange, shock dull gold, corpse/XP ashen violet. `loop-ash` uses a tighter ember/ash set.
- **Wording** comes from `translations/en.json` and `core/src/CardText.cs`: "Add 1 charge of Shock to this slot.", "This card's own slot.", "Common", "Sigil: adds charges to its own slot...", "Shock: deals extra damage...", "Empty slot", "No enhancement", "Active Slots", "Draw 6", "Discard 0", "End Turn", "Preview Turn", "Victory - Choose a Reward Card".
- HUD shows `TURN 1  HP 40/40  XP 0` (turn number is an example value).

## The 5 variants

1. **`iron-vault`** - Diablo 2 iron. Blackened riveted iron frames with brass rivets and bevels, hammered soot-charcoal panels, dull brass details, blood red End Turn button. Cards: dark slate body, heavy iron frame with rivets, bone-white Pirata One title and effect, red-toned type panel and type bar.
2. **`stone-reliquary`** - carved dark stone. Chipped granite frames with chiselled bevels and grime, granite buttons, dark iron slot frames, tomb-grey panels, bone-dust text in Cinzel / EB Garamond. Cards: pale weathered stone, deep carved dark icon in a type-coloured painted panel, dark ink text.
3. **`grim-ledger`** - Het Register pushed grimdark. Stained tea-brown paper tooltips, tray, slots, HUD and reward sheet with burnt blurred edges, ink stains and creases; blackened leather frames with tarnished iron corners and wax seals, blood-red wax buttons. Cards: dirty parchment, thick black frame, black woodcut icons, blackletter titles, wax-seal rarity mark.
4. **`loop-ash`** - Loop Hero. Very limited palette (purple-black, ash grey, bone white, ember orange), flat fills, dithered grain, no gradients, chunky black outlines and blocky cut-corner carved frames, Alfa Slab One titles. Cards: black tarot frame, flat purple-black interior, flat bright type-colour icon panel, bone text, square rarity mark.
5. **`bone-soot`** - bone and soot. Bleached cracked bone frames with ivory bevels, small crimson wax seals, soot-black pitted panels, charcoal grain. Cards: bone border with cracks, black interior, pale glowing icon tinted by card type, bone-white Cinzel title, effect line in a pale tint of the type colour.

## Files per variant

- `01_combat.png` - placeholder board with Knevelaar, Ghoul and Carrion Ghoul, HUD, 4 slots (3 move cards + 1 empty), hand of 7, Draw 6 / Discard 0, End Turn and Preview Turn.
- `02_tooltip.png` - hover on Shock Sigil: raised card, main tooltip centred above it (title, step banner, target line, Common tag), reminder panel beside it with keyword icon tiles.
- `03_reward.png` - dimmed combat behind the reward panel with Quick Step, Wide Cleave and Heavy Strike at 2x.
- `04_cards_real_size.png` - dark neutral sheet: four cards at 2x on top, all 12 cards at 100x170 in a row below, type colour and rarity legends.

## How they were made

SVG drawn by a small node script (not committed; `@resvg/resvg-js` renderer, same tool as the Kerk v2 pass). Textures are shaded noise filters (feTurbulence + feDiffuseLighting) used as fills; borders, bevels, rivets, chips, cracks, wax and burn edges are drawn per variant. Fonts: the game's Pirata One, Cinzel and EB Garamond, plus Alfa Slab One and IM Fell English SC (SIL OFL) for the Loop and Ledger looks.

## Readability check

At 100x170 every card shows a type-colour panel with a large flat icon, a bold title and a large effect line; the type reads from colour and icon alone. Long effects (`Corpse: +4 XP`) wrap to two lines at a slightly smaller size; two-word titles wrap to two lines.

## Rough spots

- Pixel-built fixed content, 1280x720 only: no animation, no resize, no other states (preview, draw pile, start screen, status log).
- HP/turn values and the status line are made-up examples; the 4 example cards at real size on the sheet are Strike, Shock Sigil, Move Forward, Healing Potion, not a full 12 at 2x.
- Text width is estimated, not measured, so a few titles and tooltip lines wrap a little tighter or looser than the real game would.
- Cleave/Wide Cleave icons read as a sweeping arc; at small slot size they are close to each other.
- On the ledger variant the dark ink on stained paper is lower contrast than the bone-on-dark text of the other variants, by design; the slot captions are the weakest spot.
- The reminder panel is an overlay and covers the two rightmost hand cards in `02_tooltip.png`.
- Stone and iron panel textures are strong noise; at 2x on a large panel (reward, tooltip) they look more like rock than hammered metal in places.
