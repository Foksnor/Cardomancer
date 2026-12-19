# Kerk in Kaarslicht — UI mockups v2

Second static mockup pass, after Laurens' review. 1280x720 PNG, looks only.
No game code, scenes, data or balance were changed. Branch `agent/ui-mockup-kerk`, folder `docs/ui-mockups/kerk-v2/` (the earlier `docs/ui-mockups/kerk/` folder stays for comparison).

## What changed from v1

- **Background and board**: untouched. Every frame uses the plain original Kerk in Kaarslicht frame (dark church with pillars and candles, plain gold-framed tile board) as a neutral placeholder. No new scenery, no cracks, pipes, statues or inlays.
- **Tooltip style is now the chrome signature**: the Kerk tooltip look is kept, and its golden layered chamfered border (warm glow, gold outer line, thin inner line, corner brackets, keystone diamond) is reused with restraint on the HUD plaque, slot frames, hand tray hairline, reward panel and reminder panel.
- **Buttons**: kept the embossed plaque look from v1 (bevel, top highlight, rivets, gilt frame, embossed label). End Turn is ruby, Preview Turn is violet, Draw and Discard are oak plaques with a small icon.
- **HUD**: brass plaque with raised gilt frame, rivets, chamfered top, recessed dark cartouche and Cinzel text for TURN, HP and XP.
- **Cards (main fix)**: clean cream playing-card body, thick gold border, flat bold colour band and art panel with one large white icon, big bold title (one or two lines), big effect line at the bottom, small rarity diamond at the top centre. One accent colour per card type: red for damage, blue for move, green for heal, orange for fire, amber for shock, slate-violet for corpse/XP. No damask, no mosaics, no tiny lines.
- **Slots**: simple chamfered gold niche frames. Clear slot number in the right column with a small SLOT caption and the enhancement line ("No enhancement", "Fire ×1", "Shock ×1"). Empty slots show a dashed card outline with "Empty slot".
- **Reward overlay**: plain dark chamfered gold panel over the dimmed board, title in Pirata One, gold ornament rule, three cards at 2x.

## Files

| File | Shows |
| --- | --- |
| `01_new_run.png` | Original Kerk board and backdrop, new HUD, four slots (three move cards, one empty), hand of seven redesigned cards, Draw and Discard plaques, End Turn and Preview Turn. |
| `02_hover_card_tooltip.png` | Hand hover on Strike: raised card with warm glow and the Kerk main tooltip only (title, crimson damage banner, gold 6 medallion, target line, Common pill). |
| `03_hover_sigil_reminder.png` | Hand hover on Shock Sigil: main tooltip plus the side reminder panel on the right. |
| `04_card_readability.png` | Neutral dark sheet. Top: four cards at 2x zoom. Middle: all 12 redesigned cards at real hand size (100 x 170) in one row. Bottom: accent colour legend and rarity gem legend. |
| `05_reward_choice.png` | Victory reward page with Quick Step, Wide Cleave and Heavy Strike at 2x, rarity gems visible. |
| `06_mid_combat.png` | Turn 2: Strike, Cleave (Fire ×1) and Move Left in slots, one empty slot, six cards in hand, gold status line, Draw 4 and Discard 2. |

## How these were made

All six frames are drawn as SVG (node script, `@resvg/resvg-js`) with the game's own fonts (Pirata One, Cinzel, EB Garamond), icons (`assets/icons/*.svg`), palette and measured tooltip geometry, then rendered to PNG. The original Kerk frame from the first concept commit is embedded as the board and background image, with everything from the console line down redrawn.

## Readability check

`04_card_readability.png` shows the real hand size. At 100 x 170 px each card shows: a colour block, a large icon, the title in bold serif, the effect in large bold serif. The card type is readable from the colour and icon alone (red sword = Strike, blue arrow = move, green cross = heal, orange flame = fire, amber bolt = shock, slate skull = corpse).

## Rough spots

- Pixel-built, fixed content: not a live UI, no animation, no resize.
- Long two-line titles ("Grave Knowledge", "Healing Potion") use a smaller type size (about 12-14.5 px at real size) than single-line titles (16 px).
- The tooltip and reminder panel are redrawn in SVG to match the Kerk tooltip; small type differences from the in-game Godot rendering are possible.
- Card counts, HP and status values are made-up examples. Only the wording of card names, steps, targets, tooltip and reminder text comes from the game data.
- The slot cards are drawn at 0.655 scale so they fit the niche; their title text is small at full screen size.
- The board, actors, candles and nameplates in the top area are the original Kerk capture, so they do not react to the mockup state (for example, the Ghoul is still shown in `06_mid_combat.png` although the status says it takes damage).
- The reward overlay dims a rendered scene that includes the new console, so faint slot and button shapes show through behind the dark veil.
