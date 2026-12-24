# Slot enhancements v3: Gilded Seal with a boxed sigil tile

Third mockup pass after Laurens' review of v2. Same branch, same direction: the current `main` combat screen, flat panels, plain text HUD, Cinzel only on card names, tooltip titles and bold keywords, body text in the sans.

Mockups only: no game code, scenes, data, assets or tests were changed. The v1 and v2 folders are unchanged.

## Files

- [`01_combat.png`](01_combat.png) - full combat screen on the current `main` layout. Slot 1 is a plain `Move Forward`, slot 2 is `Strike` with a Shock tile and `2 charges`, slot 3 is an unarmed `Flame Sigil` card, slot 4 is a plain `Cleave`. Five-card hand, plain text HUD, status line and buttons show the screen in context.
- [`02_slot_states.png`](02_slot_states.png) - six slot states in a row: empty, plain card, sigil card, then 1 Shock charge, 3 Fire charges and 9 Retrigger charges. A blurred 76% row is the squint check, and a four-column legend explains border, icon tile, charges and plain slots.
- [`03_tooltip.png`](03_tooltip.png) - hover state on a hand card (`Flame Sigil`) with the main tooltip and the side reminder panel: display serif for the title and keywords, sans for the body.
- [`04_reward.png`](04_reward.png) - reward pick overlay with three cards, names in the display serif, one card hovered.

## What changed from v2

- **The round wax seal is now a boxed sigil tile.** A 36px square tile with 6px corners, the same boxy shape as the tooltip icon tiles. It uses the sign's own icon file and colour from the game: Shock `shock.svg` on `#e8c22a`, Fire `fire.svg` on `#f07a1f`, Retrigger `retrigger.svg` on `#9a7ee0`, with the dark `#11151b` glyph. No new icon art. The brass frame and one thin sigil-coloured inner band stay as the main enhanced-slot cue, so the slot still reads through the squint check.
- **The gem pips are gone.** The 1-3 diamonds are removed from every slot, from the close-up row and from the legend. The unarmed sigil card no longer shows a hollow diamond; it keeps only the small `Sigil card` note.
- **The count now says what it means.** The bare `xN` is replaced by the game's white number pill (BadgeFill `#f5f7fa`, digit `#101318`, no outline) on the top-right corner of the tile, and a small plain word `charges` under the tile. It reads as charges left, not a multiplier.
- **9 is the maximum.** `data/balance.json` sets `maxEnhanceCharges: 9`. The states row shows 1, 3 and 9 charges, the 9 caption says `(MAX)`, and the legend states that 9 is the maximum. No count above 9 is shown.
- **The tooltip frame is fixed, not redesigned.** v2 drew the tooltip edges with CSS borders that did not meet cleanly at the chamfer corners. v3 draws `TooltipPanel` the way `TooltipStyle.cs` does: one closed octagon with chamfer 14, inset 2.5, a soft 8px glow at 0.24 alpha behind the fill, the `#eef2f7` 3px rarity outline, and the footer pill 4px above the bottom edge. The side reminder panel uses the same frame with no footer. Colours, sizes and content are unchanged from the game.

## Fonts used

Rendered from Google Fonts files (SIL Open Font License 1.1). The font files are not added to the repo; only the rendered PNGs are committed.

- **Cinzel** - `Cinzel[wght].ttf` (variable, weights 400-900), used at 700. Display text only: card names, tooltip title, bold tooltip keywords, sheet and reward headings.
- **Open Sans** - `OpenSans[wdth,wght].ttf` (variable), used as the readable body sans, standing in for Godot's default fallback font. Body text, descriptions, HUD, buttons, labels, number pills and the word `charges`.

## Reading the states

- An **empty** or **plain** slot keeps cold iron: no glow, no sigil colour, a quiet `No enhancement` note.
- A **sigil card** in a slot is still unarmed until it resolves; it gets no brass frame and no tile.
- An **enhanced** slot changes four things together: the brass frame, the thin sigil-coloured band, the boxed sigil tile and the white charges pill.
- One, three and nine charges use Shock, Fire and Retrigger in the close-up so all three sigil tiles are visible. This is a showcase row; charge count does not map to a sigil type in the game.

## Rough spots

- These are redrawn HTML mockups, not screenshots from the running game. Layout values, colours, text and tooltip structure follow `GameRoot.cs`, `SlotView.cs`, `CardView.cs`, `TooltipStyle.cs`, `translations/en.json`, `data/cards.json` and `data/balance.json`. The room area (top 412px) is reused from the v2 mockup, which follows the `RoomView.cs` camera numbers, but it is still a 2D redraw.
- The side reminder panel keeps the game's existing grey sigil icon tile (`enhance.svg`). That diamond is the sigil glossary icon, not a charge marker.
- Tooltip line breaks are close to, but not pixel-identical to, the Godot fallback font, so the side panel wraps a little differently from the running game.
- Cinzel is wide. `Move Forward` fits a hand card, but `Healing Potion` and `Greater Heal` need the fit loop to shrink to about 9px, and slot cards render at about 7px on screen. Long names on small slot cards should be checked in the real game before this is adopted.
- Cinzel lowercase reads as small caps. Tooltip keywords therefore look like uppercase display words, which is heavier than the current bold sans. That contrast is the point of the test, but it is a taste call.
- The tooltip in `03_tooltip.png` sits above the hovered hand card, as in the game, so it covers part of the status line and the top of the bottom panel.
- Static PNGs only: no drag glow, pulse, spent-charge transition, tooltip on a reward card, or charge 0 on an enhanced slot is shown.
- Branch `agent/ui-mockups-slot-enhancements` also holds the first pass under `docs/ui-mockups/slot-enhancements/` and the second pass under `docs/ui-mockups/slot-enhancements-v2/`. No PR was opened: the current token cannot create pull requests (see `docs/agents/workflow.md`).
