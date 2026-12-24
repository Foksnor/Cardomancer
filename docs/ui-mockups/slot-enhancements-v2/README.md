# Slot enhancements v2: Gilded Seal on the current combat screen

Second mockup pass after Laurens' review. Gilded Seal is the chosen direction. The first pass drew a busier, embossed screen; this pass rebuilds the mockups on top of the current `main` combat screen.

Mockups only: no game code, scenes, data, assets or tests were changed.

## Files

- [`01_combat.png`](01_combat.png) - full combat screen on the current `main` layout. Slot 1 is a plain `Move Forward`, slot 2 is `Strike` with Shock x2 (one enhanced slot), slot 3 is an unarmed `Flame Sigil` card, slot 4 is a plain `Cleave`. Hand, plain text HUD, status line and buttons show the screen in context.
- [`02_slot_states.png`](02_slot_states.png) - six slot states in a row: empty, plain card, sigil card, then 1 Shock charge, 2 Fire charges and 3 Retrigger charges. A blurred 76% row is the squint check, and a short legend explains border, seal, count and plain slots.
- [`03_tooltip.png`](03_tooltip.png) - hover state on a hand card (`Flame Sigil`) with the main tooltip and the side reminder panel: display serif for the title and keywords, sans for the body.
- [`04_reward.png`](04_reward.png) - reward pick overlay with three cards, names in the display serif, one card hovered.

## What changed from the first pass

- **Base layout is `main`.** The bottom panel is the flat `#121926` block, the four slots keep the 2x2 layout and the same slot rectangles (`SlotView` 154x126), the hand sits at the same height, and the buttons use the current colours and sizes. The HUD is plain text at top left: no box, no stage label, no embossed plaque.
- **Less noise.** The room label plaques, the slot hint plaque, the extra frames and the doubled panels are gone. The board is the real 6x6 room projection from `RoomView` (camera FOV 40), so it is calmer and smaller than the first pass.
- **Gilded Seal cue kept, layers cut.** An enhanced slot has a brass frame, one thin sigil-coloured inner band, a round wax seal stamped with the sigil icon, a bold `xN` and 1-3 gem pips. The glow is soft and short. Plain slots keep the cold iron bay and no glow. An unarmed sigil card shows only a hollow diamond and the small `Sigil card` note.
- **Squint check.** Only the brass frame and wax seal stay loud at 76% and blurred; plain slots fall back to the dark panel.
- **Type idea shown in context.** Card names are in Cinzel on hand cards, slot cards and reward cards. The tooltip title and tooltip keywords are in Cinzel; tooltip body, secondary text and reminders are in the sans body font. Number badges keep the current white-circle style.

## Fonts used

Rendered from Google Fonts files (SIL Open Font License 1.1). The font files are not added to the repo; only the rendered PNGs are committed.

- **Cinzel** - `Cinzel[wght].ttf` (variable, weights 400-900), used at 700. Display text only: card names, tooltip title, bold tooltip keywords, sheet and reward headings.
- **Open Sans** - `OpenSans[wdth,wght].ttf` (variable), used as the readable body sans, standing in for Godot's default fallback font. Body text, descriptions, HUD, buttons, labels and number badges.

## Reading the states

- An **empty** or **plain** slot keeps cold iron: no glow, no sigil colour, a quiet `No enhancement` note.
- A **sigil card** in a slot is still unarmed until it resolves; it gets no brass frame and no seal.
- An **enhanced** slot changes border, seal, count and gem pips together. The exact count is a large `xN`, so it does not depend on tiny pips.
- One, two and three charges use Shock, Fire and Retrigger in the close-up so all three sigil colours are visible. This is a showcase row; charge count does not map to a sigil type in the game.

## Rough spots

- These are redrawn HTML mockups, not screenshots from the running game. Layout values, colours, text and tooltip structure follow `GameRoot.cs`, `SlotView.cs`, `CardView.cs`, `TooltipStyle.cs`, `translations/en.json` and `data/cards.json`. The room is projected with the same camera numbers as `RoomView.cs`, but it is still a 2D redraw.
- Cinzel is wide. `Move Forward` fits a hand card, but `Healing Potion` and `Greater Heal` need the fit loop to shrink to about 9px, and slot cards render at about 8.8px. Long names on small slot cards should be checked in the real game before this is adopted. In this mockup the fit loop shrinks to 8.5px.
- Cinzel lowercase reads as small caps. Tooltip keywords therefore look like uppercase display words, which is heavier than the current bold sans. That contrast is the point of the test, but it is a taste call.
- The tooltip in `03_tooltip.png` sits above the hovered hand card, as in the game, so it covers part of the status line and the top of the bottom panel. The `xN` count and gem pips do not name the sigil in text; the wax seal icon carries that.
- Static PNGs only: no drag glow, pulse, spent-charge transition, tooltip on a reward card, or charge 0 on an enhanced slot is shown.
- Branch `agent/ui-mockups-slot-enhancements` also holds the first pass under `docs/ui-mockups/slot-enhancements/`. No PR was opened: the current token cannot create pull requests (see `docs/agents/workflow.md`).
