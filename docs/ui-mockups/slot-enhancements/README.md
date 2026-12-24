# Slot enhancement mockups

Static 1280x720 PNG directions for showing enhanced slots at a glance, after Laurens' feedback that the current text cue is not clear enough. Mockups only: no game code, scenes, data, assets or tests were changed.

Every variant uses the same grimdark iron-and-stone base: heavy dark borders, textured panels, bone white and Cinzel / Pirata One / EB Garamond type, and card faces based on the Kerk v2 structure. Only the slot enhancement language changes.

## The four directions

1. **`gilded-seal`** - A brass reliquary frame with bright corner studs and a sigil-coloured inner band, a round wax seal stamped with the sigil, a big xN beside it, and 1-3 gem diamonds on a dark bottom plate.
2. **`iron-bands`** - The frame becomes a heavy sigil-coloured forged band that thickens with charges, with 1-3 diamond studs on a studded top rail, a square iron escutcheon for the icon and a riveted xN plate.
3. **`paper-edict`** - A coloured double ink border, an inked circular stamp with the sigil, and a nailed parchment strip across the bottom with a large ink xN and 1-3 tally cuts (spent marks stay as dashed outlines).
4. **`ember-rune`** - A heated rim with a bright inner edge and a strong inner/outer glow, a diamond rune plate with the sigil, a large xN and 1-3 lit ember diamonds in a vertical ladder on the right.

## Files per variant

- `01_combat.png` - full combat screen with the four active slots in a horizontal row at the bottom: plain `Move Forward`, a `Flame Sigil` card in the slot, `Strike` with Shock x2, and `Cleave` with Retrigger x3. The hand, HUD, board, buttons and slot hint plaque give context.
- `02_slot_states.png` - close-up of six slots in a row: empty, plain card, sigil card, then 1 Shock charge, 2 Fire charges and 3 Retrigger charges. Each state has a caption, and a legend under the row explains border, glow, badge and charge markers. A blurred 60% row at the bottom is the squint check.

Close-up files:

- [`gilded-seal/02_slot_states.png`](gilded-seal/02_slot_states.png)
- [`iron-bands/02_slot_states.png`](iron-bands/02_slot_states.png)
- [`paper-edict/02_slot_states.png`](paper-edict/02_slot_states.png)
- [`ember-rune/02_slot_states.png`](ember-rune/02_slot_states.png)

## Reading the states

- An **empty** or **plain** slot keeps cold iron: no glow, no sigil colour, a quiet "NO SIGIL" mark. A **sigil card** in a slot is still unenhanced until it resolves; the card itself carries the sigil name and icon.
- An **enhanced** slot always changes four things at once: the border, the glow, the badge shape and the charge markers. The count also appears as a large `xN`, so the exact number does not depend on tiny pips.
- One, two and three charges use Shock, Fire and Retrigger in the close-up so all three sigil colours are visible. This is a showcase row; charge count does not map to a sigil type in the game.

## Rough spots

- The combat screens are redrawn HTML mockups with a placeholder board, not screenshots from the running game. Wording and values follow `translations/en.json` and `data/balance.json`.
- The brief describes a row of four slots; the current `GameRoot.cs` still lays them out as a 2x2 block. These mockups place the slots in one row so the row reads in context. That layout change is not proposed here; the subject is the enhancement cues.
- The `paper-edict` strip covers the bottom effect line of the card in the slot. That is the cost of the paper strip; card title and icon stay readable.
- The mockups are static: no hover, drag, pulse, spent-charge transition or resize states are shown. Charge 0 on an enhanced slot is not shown.
- Gold-on-paper tally marks in `paper-edict` are the lowest-contrast markers of the four when small; the large ink `xN` carries the count there.
