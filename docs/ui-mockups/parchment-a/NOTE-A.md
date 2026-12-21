# Parchment A: UI mockups from the "Choose a building" reference

Static mockups only. 1920 x 1080 PNG, looks only. No game code, scenes, data, balance or assets were changed.
Branch `agent/ui-mockups-parchment-a` (Cardomancer only), folder `docs/ui-mockups/parchment-a/`.
Earlier batches (`agent/ui-mockups-grimdark-a`, `agent/ui-mockups-grimdark-b`, Kerk) are untouched.

## What was taken from Laurens' reference

| Reference detail | How it is used here |
| --- | --- |
| Flat parchment fill, no grain or noise | Every card, tooltip and reminder slip is one flat solid colour. No texture, noise or pattern. Cards differ only by a small flat tonal step (highlight state = lighter flat paper). |
| Layered framing | Outer torn paper edge, one thin inset frame with tiny diamond corner ornaments, a square icon frame with a simple double edge (light outer line, dark inner line), and a rounded title panel with small corner ticks. |
| Soft highlight and shadow, not outlines | No dark outline around paper. Cards get a soft drop shadow, a light top edge, a darker lower edge, a weak inner top-light / bottom-shade gradient and (when highlighted) a soft light rim + glow. |
| Section dividers | Thin rules with small diamond ends. The section label sits on the line in a paper-coloured gap: `EFFECT` and `TARGET` on cards, matching "Production" / "Build cost". |
| Card shape and damage | Hand-cut edges: slightly irregular sides, small V notches and chips, a larger ragged tear on one corner. A darker ragged under-sheet peeks out behind the torn corner. Cards are rotated 1 to 2 degrees in the hand and reward row. |
| Faint line-art watermark | Bottom area of each card has a low-contrast line drawing in a darker shade of the paper hue (helm + crossed blades, axe, boot, chalice, brazier, lantern, skull + bones, scroll), plus the round X seal at the lower right. |
| Flat pixel icons, one or two bright accents | Icons are chunky pixel grids inside the dark slate icon frame: bone + one accent colour (rust red, slate blue, dull green, candle orange, ochre yellow, ash violet). No gradients on icons. |
| Highlight treatment | The selected or hovered card uses the lighter flat paper, bright rim, soft glow and a slightly larger scale. On the reward screen this is the middle card (Wide Cleave, Rare). |

## Card structure (reads as a playing card)

Cards are built in a 100 x 170 design box, so the real hand size is exactly 100 x 170 px.

- Top-left and bottom-right (rotated 180 degrees) corner index: **rank** + **suit pip**, like a playing card.
  - Rank = the card's main number (`6` Strike, `4` Cleave, `8` Healing Potion, `1` Move, `2` Quick Step, `9` Heavy Strike), or `A` for sigils.
  - Suit pip = card type: damage (rust blade), move (blue arrow), heal (green plus), fire (orange flame), shock (ochre bolt), corpse (violet skull).
- Icon frame (top-left) + title panel (top-right), as in the reference.
- `EFFECT` divider + big effect line (`Deal 6`, `Heal 8`, `+1 Shock`, `Corpse: +4 XP`).
- `TARGET` divider + short target line.
- Watermark illustration and seal in the lower half.
- Card list, names, numbers, effect text and target rules come from `data/cards.json`, `translations/en.json` and `core/src/CardText.cs` (12 cards, same set as the earlier batches).

## Files (same 4 in every variant folder)

| File | Shows |
| --- | --- |
| `01_combat.png` | Full combat screen. HUD (TURN 1, HP 40/40, XP 0 bar at top, TEST ROOM plaque), side-view scene (Knevelaar left with a card in hand, Ghoul and Carrion Ghoul right, dead banners, candles, bones, broken low walls, no church), ACTIVE SLOTS panel (2x2, three cards + one empty slot), hand of 4 cards (Strike, Move Forward, Healing Potion, Shock Sigil), Draw 6 and Discard 0 piles, END TURN / PREVIEW TURN. |
| `02_tooltip.png` | Healing Potion hovered and raised. Main tooltip centered above it: title, heal icon tile, `Heal [8] HP.` with the number in a light pill (no outline), `Restores health.`, divider with diamond ends, `Common` footer pill. Side reminder panel to the right: `SPECIAL WORDS` + heal icon + `Heal: restores health.` (from `ReminderEntries` / `glossary.heal`). |
| `03_reward.png` | "Victory - Choose a Reward Card" in the reference's three-card framing: Quick Step (Uncommon), Wide Cleave (Rare, highlighted), Heavy Strike (Uncommon) over the dimmed scene, with the hint line and rarity tags. |
| `04_cards_real_size.png` | Dark sheet: 4 cards enlarged 2.35x on top; all 12 cards at real 100 x 170 px upright in one row with a 100 px / 170 px ruler; accent colour legend and the rank/suit rule. |

## The 4 variants

### 1. `warm-tan`
Clean warm tan parchment, the closest match to the reference paper (#d8a377, highlighted #efc98f, ink brown #38221a). Rust red, slate blue and candle orange accents. Bone handles on the axe icon, bone chip highlight (#fff0cf). Grim subject matter (dead banners, ghouls, candles) stays in the dark scene and panels, never in paper texture.

### 2. `ash-rust`
Colder ash-grey parchment (#b8b2a7, highlighted #dcd5c5) with rust accents (#a8502a UI accent, rust-red damage). Panels and scene are cooler charcoal; banners are mud-brown with rust sigils instead of oxblood. The same framing, slightly harder contrast between grey paper and rust ink.

### 3. `sepia-vellum`
Dark sepia vellum cards (#453324, highlighted #5e4832) with bone-white frames and dividers (#d9c8a3), bone text (#efe2c6) and dark icon tiles rimmed in bone. The watermark is a darker sepia line (as in the reference rule) and the highlight state is a lighter vellum with a bone rim + glow. Tooltip and reminder panels are dark sepia slips with bone frames so the paper language stays consistent, at the cost of less contrast than the light variants.

### 4. `smoked-ochre`
Smoked ochre parchment (#b48a4e) with candlelit highlight cards (#e6bd70 + warm rim and a stronger amber glow). Fire and shock accents are the brightest in the set. The scene uses warmer candle pools; panels are near-black brown.

## How these were made

A throwaway Node script (not committed) builds SVG and renders it with `@resvg/resvg-js` at exactly 1920 x 1080. Torn paper is a seeded polygon with small notches and one larger torn corner; shadows and glows are SVG blur filters; icons are 16 x 16 pixel grids drawn as rects; corners pips are 7 x 7 grids. Text uses open-licence fonts: Crimson Text (card titles, effect, tooltips), Marcellus SC (section labels, HUD, buttons), IM FELL English SC (reward title and sheet titles). Layout numbers (HUD, slots, tray, buttons, piles, tooltip) follow the existing game text and the arrangement used in earlier mockup batches.

## Readability check (100 x 170 px)

At real size the corner rank, suit pip, pixel icon, two-line title and big effect line all read. Two-line effects (`Corpse: +4 XP`) move the TARGET divider down so nothing overlaps. Long titles wrap to two lines in the title panel. The bottom-right index sits inside the card on the 04 sheet (upright, exact 100 x 170 px); in the hand and reward rows the cards are rotated slightly, as in the reference.

## Known rough spots

- Placeholder scene: flat silhouettes for Knevelaar and the ghouls, HP bars and TEST ROOM plaque are made-up example state, not game rendering.
- Tooltip content is only shown for Healing Potion (heal note + Heal reminder). The "Deal 6 damage." no-reminder case is visible in the card text and in Strike's tooltip style would simply have no side panel; it is not shown as a separate screenshot.
- Highlighted hovered card can cover part of the Ghoul nameplate; the tooltip and reminder overlay the scene, as an overlay does in game.
- Cleave icon is a double axe and Wide Cleave reuses it; the two read the same at 100 px (they differ by rank 4 vs 6 and title).
- Watermark art is my own line drawings (helm, axe, boot, chalice, brazier, lantern, skull, scroll), not the reference's animal watermarks.
- No animation, no other states (draw/discard overlays, preview, start screen), no font-size auto-fit measurement beyond estimated text widths.
- Fonts in the mockups are open-licence substitutes; the game currently uses its own fonts.
